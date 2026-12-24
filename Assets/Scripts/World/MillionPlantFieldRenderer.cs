using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class MillionPlantFieldRenderer : MonoBehaviour
    {
        public const int TotalPlants = GameData.Goal;
        private const int Columns = FarmWorld.PlantsPerRow;
        private const int MaxVisiblePlants = 32768;
        public const int GoldenVibes = 100000;
        private const float DetailedDrawDistance = 53f;
        internal const float TransitionWidth = 25f;

        // Give each plant a stable switch distance, independent of camera direction.
        // 28..53m keeps mean squared reach close to the previous 38..44m band.
        internal static float MeshReach(int index)
        {
            unchecked
            {
                uint phase=(uint)index*2654435761u;
                phase=(phase^(phase>>16))*2246822519u;
                return DetailedDrawDistance-(phase>>24)*(TransitionWidth/255f);
            }
        }
        public const float SpacingX = .88f;
        public const float SpacingZ = 1.02f;

        private ComputeBuffer _visiblePlantBuffer;
        private ComputeBuffer _visibleGoldenBuffer;
        private readonly ComputeBuffer[] _argsBuffers = new ComputeBuffer[3];
        private readonly ComputeBuffer[] _goldArgsBuffers = new ComputeBuffer[3];
        private readonly Material[] _materials = new Material[3];
        private readonly Material[] _goldMaterials = new Material[3];
        private readonly Vector4[] _visiblePlants = new Vector4[MaxVisiblePlants];
        private readonly Vector4[] _visibleGoldenPlants = new Vector4[5];
        // Store only the harvest bits. A Vector4 per plot would take 672 MB.
        public sealed class PlantGrid
        {
            readonly FarmWorld world;
            public PlantGrid(FarmWorld world) => this.world=world;
            public int Length => TotalPlants;
            public Vector4 this[int index] => new(
                (index%Columns-(Columns-1)*.5f)*SpacingX,.11f,
                FarmWorld.RowStart+index/Columns*SpacingZ,world.IsHarvested(index)?0f:1f);
        }
        private PlantGrid _plantData;
        private CanopyLight _canopy;
        private DistantRows _distance;
        internal DistantRows Survey => _distance;
        private Mesh _mesh;
        // Near roots occupy a prefix of each existing instance buffer. Stems
        // and leaves draw the full buffer, flower passes draw disjoint ranges.
        readonly ComputeBuffer[] _headArgs=new ComputeBuffer[2];
        readonly Material[] _heads=new Material[2];
        readonly int[] _headCount=new int[2];
        static readonly int StartRoot=Shader.PropertyToID("_StartRoot");
        static void InsertRoot(Vector4[] roots,ref int count,ref int close,Vector4 plant,bool detailed)
        {
            if(detailed)
            {
                if(count>close)roots[count]=roots[close];
                roots[close++]=plant;
            }
            else roots[count]=plant;
            count++;
        }
        private Bounds _bounds;
        private FarmWorld _world;
        SunsetAtmosphere atmosphere;
        private float _startZ;
        private int _rows;
        private readonly Plane[] _planes = new Plane[6];
        private Matrix4x4 _lastViewProjection;
        private bool _visibleSetDirty = true;

        public static MillionPlantFieldRenderer Create(Transform parent, FarmWorld world)
        {
            if (!SystemInfo.supportsInstancing) return null;
            GameObject renderer = new($"{TotalPlants:N0} harvestable plants");
            renderer.transform.SetParent(parent, false);
            MillionPlantFieldRenderer field = renderer.AddComponent<MillionPlantFieldRenderer>();
            field._world = world;
            field.Build();
            return field;
        }

        private void Build()
        {
            Shader shader = Resources.Load<Shader>("Shaders/OriginalPlantIndirect");
            if (shader == null) { enabled = false; return; }

            _mesh = ProceduralArt.PlantMesh;
            _canopy = new CanopyLight();
            Material[] originals = { _world.StemMaterial, _world.LeafMaterial, _world.BudMaterial };
            string[] labels = { "Stem", "Leaf", "Bud" };
            for (int subMesh = 0; subMesh < _materials.Length; subMesh++)
            {
                _materials[subMesh] = new Material(shader)
                {
                    name = $"Original Plant {labels[subMesh]} Indirect Material",
                    enableInstancing = true
                };
                _materials[subMesh].CopyPropertiesFromMaterial(originals[subMesh]);
                _materials[subMesh].SetFloat("_PlantPart", subMesh);
                _goldMaterials[subMesh] = new Material(shader)
                {
                    name = $"Golden Plant {labels[subMesh]} Indirect Material",
                    enableInstancing = true
                };
                _goldMaterials[subMesh].CopyPropertiesFromMaterial(originals[subMesh]);
                _goldMaterials[subMesh].SetFloat("_PlantPart", subMesh);
                _goldMaterials[subMesh].SetFloat("_GoldMode", subMesh==2?1f:0f);
            }

            _plantData = new PlantGrid(_world);
            _rows = FarmWorld.CropRows;
            _startZ = FarmWorld.RowStart;
            _distance = new DistantRows(_world,DetailedDrawDistance);
            _visiblePlantBuffer = new ComputeBuffer(MaxVisiblePlants, sizeof(float) * 4, ComputeBufferType.Structured);
            _visibleGoldenBuffer = new ComputeBuffer(5, sizeof(float) * 4, ComputeBufferType.Structured);
            for (int subMesh = 0; subMesh < _materials.Length; subMesh++)
            {
                _materials[subMesh].SetBuffer("_VisiblePlantData", _visiblePlantBuffer);
                _goldMaterials[subMesh].SetBuffer("_VisiblePlantData", _visibleGoldenBuffer);
                _argsBuffers[subMesh] = new ComputeBuffer(1, sizeof(uint) * 5, ComputeBufferType.IndirectArguments);
                _goldArgsBuffers[subMesh] = new ComputeBuffer(1, sizeof(uint) * 5, ComputeBufferType.IndirectArguments);
                SetArgs(_argsBuffers, subMesh, 0);
                SetArgs(_goldArgsBuffers, subMesh, 0);
            }

            for(int i=0;i<2;i++)
            {
                _headArgs[i]=new ComputeBuffer(1,sizeof(uint)*5,ComputeBufferType.IndirectArguments);
                _heads[i]=new Material(i==0?_materials[2]:_goldMaterials[2]);
                _heads[i].SetBuffer("_VisiblePlantData",i==0?_visiblePlantBuffer:_visibleGoldenBuffer);
                _heads[i].SetFloat("_PlantPart",2);
                _heads[i].SetFloat("_GoldMode",i);
                _heads[i].SetFloat("_CloseFlower",1);
                _heads[i].SetTexture("_Bract",Resources.Load<Texture2D>("Textures/Generated/Calyx"));
            }

            float depth = _rows * SpacingZ;
            _bounds = new Bounds(
                new Vector3(0f, 1.1f, _startZ + depth * .5f),
                new Vector3(Columns * SpacingX + 8f, 8f, depth + 8f));
        }

        readonly System.Collections.Generic.List<(float distance, int index)> _nearby = new(320);

        // A cut removes its root immediately. Only the departing mesh gets a
        // short-lived extra instance, without touching occupancy or save bits.
        const float FoldDuration = .32f;
        readonly (Vector3 root, float start, bool gold)[] _folds = new (Vector3,float,bool)[1536];
        int _nextFold, _activeFolds, _standingNormal, _standingGold;

        int AimPlant(Vector3 eye,Vector3 direction,float range) =>
            CenteredPlant(eye,direction,range,0);

        // Just under half the row spacing, so adjacent stalks stay distinct.
        const float CloseCanopyRadius=.41f;
        const float FarCanopyRadius=.18f;

        // Keep a full cell diagonal at the handle end of the sweep, so both
        // plants bordering a narrow gap are eligible even at arm's length.
        static bool InSweep(float along,float distance,float cosine,float halfWidth)
        {
            if(along<=0)return false;
            float lateral=distance-along*along;
            const float gapRadiusSquared=(SpacingX*SpacingX+SpacingZ*SpacingZ)*.25f+.01f;
            return lateral<=halfWidth*halfWidth &&
                (lateral<=gapRadiusSquared || along*along>=distance*cosine*cosine);
        }

        int CenteredPlant(Vector3 eye,Vector3 direction,float range,int tool)
        {
            direction.Normalize();
            Vector3 axis=new Vector3(direction.x,0,direction.z).normalized;
            if(direction==Vector3.zero || direction.y>.65f)return -1;
            float halfAngle=GameManager.SweepDegrees(tool)*.5f*Mathf.Deg2Rad;
            float cosine=Mathf.Cos(halfAngle);
            float halfWidth=GameManager.SweepRadius(tool)*Mathf.Sin(halfAngle);
            float offset=(Columns-1)*.5f;
            int x0=Mathf.Max(0,Mathf.FloorToInt((eye.x-range)/SpacingX+offset));
            int x1=Mathf.Min(Columns-1,Mathf.CeilToInt((eye.x+range)/SpacingX+offset));
            int z0=Mathf.Max(0,Mathf.FloorToInt((eye.z-range-_startZ)/SpacingZ));
            int z1=Mathf.Min(_rows-1,Mathf.CeilToInt((eye.z+range-_startZ)/SpacingZ));
            // As in the original picker, work on the ground plane. Looking
            // across the tops or down at the stems must not drop the target.
            int target=-1;
            float best=float.PositiveInfinity;
            float frontBand=range*range+1;
            for(int row=z0;row<=z1;row++)
            for(int col=x0;col<=x1;col++)
            {
                int id=row*Columns+col;
                var plant=_plantData[id];
                if(plant.w<=0)continue;
                Vector3 delta=(Vector3)plant-eye;
                delta.y=0;
                float distance=delta.sqrMagnitude;
                if(distance>range*range)continue;
                float along=Vector3.Dot(delta,axis);
                bool underfoot=along==0 && direction.y<-.72f && distance<CloseCanopyRadius*CloseCanopyRadius;
                if(along<=0 && !underfoot)continue;

                float lateral=Mathf.Max(0,distance-along*along);
                float metres=Mathf.Sqrt(distance);
                float shoulder=Mathf.Lerp(FarCanopyRadius,CloseCanopyRadius,2.15f-metres);
                bool centered=underfoot || lateral<=shoulder*shoulder;
                float alignment=along/Mathf.Max(.001f,metres);
                // Give the closest plant straight ahead first refusal. If the
                // row is patchy, still catch a nearby plant in front of us.
                if(!centered && (tool==0 ? alignment<.55f :
                    !InSweep(along,distance,cosine,halfWidth)))continue;
                float score=centered?distance:frontBand+distance+4.5f*(1-alignment)+2*lateral;
                if(score>=best)continue;
                if(Physics.Linecast(eye,(Vector3)plant+Vector3.up*.86f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                target=id;
                best=score;
            }
            return target;
        }

        internal StrainLot batchLot;
        internal int HarvestBonus {get;private set;}
        // Each patch is one five-by-five cell on the field map.
        static readonly Vector4 StrainRows=new(FarmWorld.CropRows*15/100,FarmWorld.CropRows*40/100,
            FarmWorld.CropRows*70/100,DistantRows.Scale);
        public static int StrainSeason(int smoked)=>smoked>=TotalPlants*85/100?4:
            smoked>=TotalPlants*60/100?3:smoked>=TotalPlants*30/100?2:smoked>=TotalPlants/20?1:0;
        internal static int PatchGrade(int x,int z,int season)
        {
            if(season<=0)return 0;
            // Stagger the edges, then thicken the premium patches late in the game.
            int delay=(x*7+z*13+x*z*3)%17;
            int row=(z-delay*(season>=4?1:2))*DistantRows.Scale;
            int grade=row>=StrainRows.z?3:row>=StrainRows.y?2:row>=StrainRows.x?1:0;
            return Mathf.Min(season,grade);
        }
        // Paid once on cutting. Grade never multiplies physical inventory or goal credit.
        public static int StrainBonus(int grade)=>grade switch {1=>2,2=>4,3=>6,_=>0};
        public static int Strain(int index,int season)
        {
            if(index<0 || season==0 || IsGoldenIndex(index))return 0;
            return PatchGrade(index%Columns/DistantRows.Scale,index/Columns/DistantRows.Scale,season);
        }

        // Preview and harvest use the same ranked roots. Never consume inventory
        // or change the harvest bits until a swing is actually requested.
        internal bool HasTarget(Transform eye,float range,int tool)=>
            SelectBatch(eye.position,range,1,eye.forward,tool,0)>0;

        int SelectBatch(Vector3 position,float range,int limit,Vector3 forward,int tool,int sector)
        {
            if (_plantData == null || _world == null || limit <= 0) return 0;
            _nearby.Clear();
            bool manual=forward!=Vector3.zero;
            bool sweep=manual && tool>0;
            if(manual)limit=Mathf.Min(limit,GameManager.SweepLimit(tool));
            int target=manual?CenteredPlant(position,forward,range,tool):-1;
            if(manual && !sweep)
            {
                if(target<0)return 0;
                limit=1;
                _nearby.Add((-1,target));
            }
            // Project the swing onto the rows. Looking down does not narrow
            // the arc or make a gap under the crosshair cancel the swing.
            var axis=new Vector3(forward.x,0,forward.z).normalized;
            float halfAngle=GameManager.SweepDegrees(tool)*.5f*Mathf.Deg2Rad;
            float cosine=Mathf.Cos(halfAngle);
            float halfWidth=GameManager.SweepRadius(tool)*Mathf.Sin(halfAngle);
            if(sweep)
            {
                if(forward.y>.65f)return 0;
                // An off-axis stalk can have its leaves directly in front of
                // the tool. Count it against the same swing and capacity cap.
                if(target>=0)_nearby.Add((-1,target));
                if(axis==Vector3.zero)sweep=false;
            }
            int centerRow = Mathf.RoundToInt((position.z - _startZ) / SpacingZ);
            int centerColumn = Mathf.RoundToInt(position.x / SpacingX + (Columns - 1) * .5f);
            int rowRadius = Mathf.CeilToInt(range / SpacingZ) + 1;
            int columnRadius = Mathf.CeilToInt(range / SpacingX) + 1;
            float radiusSquared = range * range;

            int firstRow=Mathf.Max(0,centerRow-rowRadius);
            int endRow=Mathf.Min(_rows,centerRow+rowRadius+1);
            for (int row = firstRow; (!manual || sweep) && row < endRow; row++)
            for (int column = Mathf.Max(sector>0?Columns/2:0, centerColumn - columnRadius); column <= Mathf.Min((sector<0?Columns/2:Columns) - 1, centerColumn + columnRadius); column++)
            {
                int localIndex = row * Columns + column;
                if (localIndex==target || localIndex >= TotalPlants || _plantData[localIndex].w <= 0f) continue;
                Vector3 plantPosition = _plantData[localIndex];

                var delta=plantPosition-position;
                float distance=delta.sqrMagnitude;
                if(manual)
                {
                    delta.y=0;
                    distance=delta.sqrMagnitude;
                    float along=Vector3.Dot(delta,axis);
                    if(distance>radiusSquared || !InSweep(along,distance,cosine,halfWidth))continue;
                    // With limited storage take the aimed plant, then favor
                    // nearer plants along the center of the swing.
                    distance+=2*(distance-along*along);
                }
                else if(distance>=radiusSquared)continue;
                _nearby.Add((distance, localIndex));
            }

            int count = Mathf.Min(limit, _nearby.Count);
            if (count == 0) return 0;
            _nearby.Sort();
            if(!sweep)return count;
            // Test sight lines in rank order, stopping at the storage limit.
            // CenteredPlant already checked the leading plant.
            int kept=0;
            for(int i=0;i<_nearby.Count && kept<count;i++)
            {
                var candidate=_nearby[i];
                if(candidate.index!=target && Physics.Linecast(position,(Vector3)_plantData[candidate.index]+Vector3.up*.86f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                _nearby[kept++]=candidate;
            }
            return kept;
        }

        internal int HarvestBatch(Vector3 position, float range, int limit, out Vector3 first, out int gold, Vector3 forward,int tool=0,int sector=0)
        {
            first=default;
            gold=0;
            batchLot=default;HarvestBonus=0;
            int count=SelectBatch(position,range,limit,forward,tool,sector);
            if(count==0)return 0;
            int season=StrainSeason(GameManager.Instance.Data.smoked);
            for (int i = 0; i < count; i++)
            {
                int index = _nearby[i].index;
                Vector4 plant = _plantData[index];
                if (i == 0) first = plant;
                bool golden = IsGoldenIndex(index);
                if (golden) gold++;
                else
                {
                    int grade=Strain(index,season);
                    HarvestBonus+=StrainBonus(grade);
                    if(grade==3)batchLot.violet++;
                    if(grade==2)batchLot.red++;
                    if(grade==1)batchLot.orange++;
                }
                _folds[_nextFold] = ((Vector3)plant,Time.time,golden);
                _nextFold = (_nextFold+1)%_folds.Length;
                _activeFolds = Mathf.Min(_activeFolds+1,_folds.Length);
                _distance.Cut(index);
                _canopy.Remove(plant);
                _world.MarkHarvested(index);
                var coop=GameManager.Instance.Coop;
                if(coop)coop.TrackCut(index);
                if ((i < 4 || golden) && JuiceSystem.Instance != null)
                    JuiceSystem.Instance.LeafBurst((Vector3)plant + Vector3.up * .86f, 18 / Mathf.Min(4, count), golden);
            }
            if(!atmosphere)atmosphere=_world.GetComponent<SunsetAtmosphere>();
            if(atmosphere)atmosphere.Scatter(first);
            _visibleSetDirty = true;
            return count;
        }

        internal void RemoteCut(int index)
        {
            var plant=_plantData[index];
            if(plant.w<=0)return;
            _distance.Cut(index);
            _canopy.Remove(plant);
            _visibleSetDirty=true;
        }
        static readonly int FocusRoot=Shader.PropertyToID("_CutFocus");
        readonly System.Collections.Generic.HashSet<int> sweepPreview=new(32);
        void PreviewCut()
        {
            var g=GameManager.Instance;
            int count=0;
            if(g && g.Started && !g.Paused && !g.RaidActive && !g.World.Pickup.Driving &&
                g.Data.bud+g.Data.goldenBud<g.HarvestCapacity && !g.AtPress && g.DisplaySide!=8)
            {
                var view=g.Player.View;
                if(view.position.z+g.HandReach>FarmWorld.RowStart-1)
                    count=SelectBatch(view.position,g.HandReach,g.HarvestCapacity-g.Data.bud-g.Data.goldenBud,
                        view.forward,g.Data.harvesting,0);
            }
            int id=count>0?_nearby[0].index:-1;
            bool changed=sweepPreview.Count!=Mathf.Max(0,count-1);
            for(int i=1;!changed && i<count;i++)changed=!sweepPreview.Contains(_nearby[i].index);
            if(changed)
            {
                sweepPreview.Clear();
                for(int i=1;i<count;i++)sweepPreview.Add(_nearby[i].index);
                _visibleSetDirty=true;
            }
            Shader.SetGlobalVector(FocusRoot,id<0?Vector4.zero:_plantData[id]);
            if(g && g.HUD)g.HUD.ShowCutFocus(count,Strain(id,StrainSeason(g.Data.smoked)));
        }

        private void LateUpdate()
        {
            if (_mesh == null || _visiblePlantBuffer == null) return;
            Camera camera = Camera.main;
            if (!camera) return;
            Shader.SetGlobalVector("_StrainPatch",new Vector4(SpacingX,SpacingZ,(Columns-1)*.5f,FarmWorld.RowStart));
            Shader.SetGlobalVector("_StrainRows",StrainRows);
            Shader.SetGlobalFloat("_StrainSeason",StrainSeason(GameManager.Instance.Data.smoked));
            PreviewCut();
            _canopy.Refresh(camera.transform.position,_mesh,_plantData,Columns,_startZ);
            Matrix4x4 viewProjection = camera.projectionMatrix * camera.worldToCameraMatrix;
            if (_visibleSetDirty || viewProjection != _lastViewProjection)
            {
                _lastViewProjection = viewProjection;
                GeometryUtility.CalculateFrustumPlanes(viewProjection, _planes);
                RebuildVisibleSet(camera.transform.position);
                _distance.Cull(_planes,_plantData,camera);
            }
            else if (_activeFolds>0 && Time.deltaTime>0f)
            {
                UploadPlants(camera.transform.position, false);
            }
            _distance.Draw(camera,_mesh,_materials);
            for(int i=0;i<2;i++)
                if(_headCount[i]>0)
                    Graphics.DrawMeshInstancedIndirect(ProceduralArt.CloseFlowers,0,_heads[i],_bounds,_headArgs[i],0,null,
                        ShadowCastingMode.Off,true,gameObject.layer);

            for (int subMesh = 0; subMesh < _materials.Length; subMesh++)
            {
                Graphics.DrawMeshInstancedIndirect(_mesh, subMesh, _materials[subMesh], _bounds, _argsBuffers[subMesh], 0, null,
                    ShadowCastingMode.Off, true, gameObject.layer);
                Graphics.DrawMeshInstancedIndirect(_mesh, subMesh, _goldMaterials[subMesh], _bounds, _goldArgsBuffers[subMesh], 0, null,
                    ShadowCastingMode.Off, true, gameObject.layer);
            }
        }

        private void RebuildVisibleSet(Vector3 focus)
        {
            Bounds plantBounds = _mesh.bounds;
            plantBounds.Expand(.24f);
            Vector3 offset = plantBounds.center;
            _visibleSetDirty = false;
            int centerRow = Mathf.RoundToInt((focus.z - _startZ) / SpacingZ);
            int centerColumn = Mathf.RoundToInt(focus.x / SpacingX + (Columns - 1) * .5f);
            int rowRadius = Mathf.CeilToInt(DetailedDrawDistance / SpacingZ);
            int columnRadius = Mathf.CeilToInt(DetailedDrawDistance / SpacingX);
            int visibleCount = 0;
            int goldenCount = 0;
            _headCount[0]=_headCount[1]=0;

            for (int row = Mathf.Max(0, centerRow - rowRadius); row <= Mathf.Min(_rows - 1, centerRow + rowRadius); row++)
            for (int column = Mathf.Max(0, centerColumn - columnRadius); column <= Mathf.Min(Columns - 1, centerColumn + columnRadius); column++)
            {
                int index = row * Columns + column;
                if (index >= TotalPlants) continue;
                Vector4 plant = _plantData[index];
                if (plant.w <= 0f) continue;
                float dx = plant.x - focus.x;
                float dz = plant.z - focus.z;
                // Shared per-root transition rule in DistantRows.shader.
                float reach = MeshReach(index);
                if (dx*dx+dz*dz > reach*reach) continue;
                plantBounds.center = offset + new Vector3(plant.x, plant.y, plant.z);
                if (!GeometryUtility.TestPlanesAABB(_planes, plantBounds)) continue;
                if (visibleCount >= MaxVisiblePlants) break;
                float dy=focus.y-1.55f;
                bool close=dx*dx+dz*dz+dy*dy<25f;
                // Positive W is a standing instance, negative W animates a cut.
                // Only mark this camera's copy, never the save or distant rows.
                if(sweepPreview.Count>0 && dx*dx+dz*dz<144f && sweepPreview.Contains(index))plant.w=2;
                if(IsGoldenIndex(index))InsertRoot(_visibleGoldenPlants,ref goldenCount,ref _headCount[1],plant,close);
                else InsertRoot(_visiblePlants,ref visibleCount,ref _headCount[0],plant,close);
            }

            _standingNormal = visibleCount;
            _standingGold = goldenCount;
            UploadPlants(focus, true);
        }

        // With a stationary camera only update the small tail of falling stems.
        private void UploadPlants(Vector3 focus, bool full)
        {
            int visibleCount=_standingNormal, goldenCount=_standingGold;
            int start=full ? 0 : _standingNormal, goldStart=full ? 0 : _standingGold;
            AppendFolds(focus, Time.time, ref visibleCount, ref goldenCount);
            if (visibleCount > start) _visiblePlantBuffer.SetData(_visiblePlants, start, start, visibleCount-start);
            if (goldenCount > goldStart) _visibleGoldenBuffer.SetData(_visibleGoldenPlants, goldStart, goldStart, goldenCount-goldStart);
            for (int subMesh = 0; subMesh < _materials.Length; subMesh++)
            {
                SetArgs(_argsBuffers, subMesh, visibleCount-(subMesh==2?_headCount[0]:0));
                SetArgs(_goldArgsBuffers, subMesh, goldenCount-(subMesh==2?_headCount[1]:0));
            }
            if(!full)return;
            var mesh=ProceduralArt.CloseFlowers;
            for(int i=0;i<2;i++)
            {
                (i==0?_materials[2]:_goldMaterials[2]).SetInt(StartRoot,_headCount[i]);
                _args[0]=mesh.GetIndexCount(0);
                _args[1]=(uint)_headCount[i];
                _args[2]=mesh.GetIndexStart(0);
                _args[3]=mesh.GetBaseVertex(0);
                _headArgs[i].SetData(_args);
            }
        }

        void AppendFolds(Vector3 focus, float now, ref int normal, ref int gold)
        {
            for (int i=0; i<_activeFolds; i++)
            {
                var cut = _folds[(_nextFold-1-i+_folds.Length)%_folds.Length];
                float phase = (now-cut.start)/FoldDuration;
                if (phase>=1f) { _activeFolds=i; break; }
                if ((cut.root-focus).sqrMagnitude>DetailedDrawDistance*DetailedDrawDistance) continue;
                Vector4 instance = cut.root;
                instance.w = -1f-Mathf.Max(0,phase);
                if (cut.gold) _visibleGoldenPlants[gold++]=instance;
                else if (normal<MaxVisiblePlants) _visiblePlants[normal++]=instance;
            }
        }

        private readonly uint[] _args = new uint[5];
        private void SetArgs(ComputeBuffer[] buffers, int subMesh, int instanceCount)
        {
            _args[0] = _mesh.GetIndexCount(subMesh);
            _args[1] = (uint)instanceCount;
            _args[2] = _mesh.GetIndexStart(subMesh);
            _args[3] = _mesh.GetBaseVertex(subMesh);
            buffers[subMesh].SetData(_args);
        }

        public static bool IsGoldenIndex(int index) => index == FarmWorld.OriginalPlot(87341) || index == FarmWorld.OriginalPlot(263197) || index == FarmWorld.OriginalPlot(499499) || index == FarmWorld.OriginalPlot(731006) || index == FarmWorld.OriginalPlot(946812);

        private void OnDestroy()
        {
            for(int i=0;i<2;i++)
            {
                _headArgs[i]?.Release();
                if(_heads[i])Destroy(_heads[i]);
            }
            _distance?.Dispose();
            _canopy?.Dispose();
            _visiblePlantBuffer?.Release();
            _visiblePlantBuffer = null;
            _visibleGoldenBuffer?.Release();
            _visibleGoldenBuffer = null;
            for (int i = 0; i < _argsBuffers.Length; i++)
            {
                _argsBuffers[i]?.Release();
                _argsBuffers[i] = null;
                _goldArgsBuffers[i]?.Release();
                _goldArgsBuffers[i] = null;
                if (_materials[i] != null) Destroy(_materials[i]);
                if (_goldMaterials[i] != null) Destroy(_goldMaterials[i]);
            }
            _mesh = null;
        }
    }
}
