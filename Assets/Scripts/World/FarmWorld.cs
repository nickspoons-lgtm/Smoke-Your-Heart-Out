using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class FarmWorld : MonoBehaviour
    {
        public const int CropRows = 2100;
        public const int PlantsPerRow = 2000;
        public const float FieldWidth = PlantsPerRow * MillionPlantFieldRenderer.SpacingX;
        public const float FieldDepth = CropRows * MillionPlantFieldRenderer.SpacingZ;
        // Pre-expansion farms were centred on the same lane, 1000 plants wide.
        public static int OriginalPlot(int index) =>
            index / 1000 * PlantsPerRow + (PlantsPerRow - 1000) / 2 + index % 1000;
        public const float RowSpacing = 1.1f;
        public const float PlantSpacing = .88f;
        public const float RowStart = -.35f;
        public readonly List<PlantController> Plants = new();
        private Material _leaf, _stem, _bud, _soil, _furrow, _path, _wood, _barn, _barnDark, _metal, _cream, _glass, _rubber, _tractorPaint, _equipmentEnamel;
        private TractorController _tractor, _combine;
        internal TractorController Combine => _combine;
        internal TractorController Tractor => _tractor;
        internal DistantRows Survey => _millionField?.Survey;
        private MillionPlantFieldRenderer _millionField;
        private byte[] _harvestBits;

        internal Material StemMaterial => _stem;
        internal Material LeafMaterial => _leaf;
        internal Material BudMaterial => _bud;

        public RouletteTable Roulette {get;private set;}
        public void Build(int alreadyHarvested)
        {
            name = "Green Horizon Farm";
            LoadHarvestState(alreadyHarvested);
            BuildMaterials();
            BuildTerrain();
            _millionField = MillionPlantFieldRenderer.Create(transform, this);
            BuildBarnyard();
            PressTable = new GameObject("Barn press bench").AddComponent<BarnPress>();
            PressTable.Build(transform, SupplyDoor + new Vector3(-3.18f,0,1.64f));
            gameObject.AddComponent<RollingBench>().Build(RollerPosition);
            Roulette=gameObject.AddComponent<RouletteTable>();
            Roulette.Build();
            BuildFieldInfrastructure();
            BuildBoundary();
            BuildHorizon();
            gameObject.AddComponent<YardShade>().Bake(_path,_soil);
            BuildLighting();
            gameObject.AddComponent<SunsetAtmosphere>();
            if (GameManager.Instance.Data.tractor > 0 || GameManager.Instance.Data.combine>0) EnsureTractor();
        }

        internal Material FlowerFinish=>_bud;
        internal void MountScroll(GameHUD hud)=>hud.HangScroll(transform,_wood,_metal);

        private void BuildMaterials()
        {
            Shader plantShader = Resources.Load<Shader>("PlantLit");
            _stem = PlantMat(plantShader, new Color(.52f,.82f,.36f), ProceduralArt.LoadTexture("Textures/Generated/plant_leaf/plant_leaf_basecolor"), .018f);
            const string surface = "Textures/Generated/leaf_surface/leaf_surface_";
            _leaf = PlantMat(plantShader, new Color(.86f,.92f,.88f), ProceduralArt.LoadTexture(surface+"basecolor"), .042f,
                ProceduralArt.LoadTexture(surface+"normal"), ProceduralArt.LoadTexture(surface+"roughness"), ProceduralArt.LoadTexture(surface+"ao"));
            _bud = PlantMat(plantShader, new Color(.99f,1f,.91f), ProceduralArt.LoadTexture("Textures/Generated/FlowerFrost"), .028f,
                ProceduralArt.LoadTexture("Textures/Generated/plant_bud/plant_bud_normal"), ProceduralArt.LoadTexture("Textures/Generated/plant_bud/plant_bud_roughness"), ProceduralArt.LoadTexture("Textures/Generated/plant_bud/plant_bud_ao"));

            _soil = PbrMat(new Color(.58f,.48f,.42f), "farm_soil", 0f, .014f, Vector2.one);
            _furrow = PbrMat(new Color(.84f,.69f,.62f), "farm_soil", 0f, .018f, Vector2.one);
            _furrow.SetFloat("_Earth", 2);
            _path = PbrMat(new Color(1f,.89f,.73f), "farm_soil", 0f, .012f, Vector2.one);
            _path.SetFloat("_Earth", 3);
            _wood = PbrMat(Color.Lerp(Palette.Cream, Palette.Wood, .88f), "farm_wood", 0f, .015f, new Vector2(1.7f, 1.7f));
            _barn = PbrMat(Color.white, "barn_paint", 0f, .012f, new Vector2(2.2f, 1.5f));
            _barnDark = Mat(Palette.BarnDark);
            _metal = PbrMat(Color.Lerp(Color.white, Palette.Metal, .28f), "corrugated_metal", .68f, .008f, new Vector2(1.7f, 2.6f));
            _cream = Mat(Palette.Cream);
            _glass = Mat(Color.Lerp(Palette.Sky, Palette.Cream, .28f), .72f);
            _rubber = Mat(Color.Lerp(Palette.Ink, Palette.SkyNight, .14f), .05f);
            _equipmentEnamel = PbrMat(Color.white, "equipment_enamel", .28f, .005f, new Vector2(2.2f, 2.2f));
            _tractorPaint = PbrMat(Color.white, "tractor_paint", .24f, .002f, Vector2.one);
        }

        private void BuildTerrain()
        {
            var soil=Block(transform, "Farm Soil", new Vector3(0, -.4f, FieldDepth*.5f-14f), new Vector3(FieldWidth+40f, .7f, FieldDepth+47f), _soil);
            soil.isStatic=true;
            var pasture = Mat(new Color(.41f,.58f,.19f), 0, _soil.mainTexture as Texture2D, null, new Vector2(530,530));
            var grass=Block(transform,"Pasture beyond the fences",new Vector3(0,-.59f,FieldDepth*.5f),new Vector3(FieldWidth+1200,.92f,FieldDepth+1200),pasture);
            // Continuous yard apron. WorkedSoil blends in the worn vehicle lane.
            var lane=Block(transform,"Front Lane",new Vector3(0,-.04f,-19.25f),new Vector3(160,.08f,36.5f),_path);
            gameObject.AddComponent<LaneWater>().Setup(_path,soil,grass,lane);
            BuildDistantFurrows();
        }

        private void BuildDistantFurrows()
        {
            gameObject.AddComponent<WorkedEarth>().Initialize(_furrow);
        }

        private void BuildCropRows(int alreadyHarvested)
        {
            Transform cropRoot = new GameObject($"{GameData.Goal:N0} Plant Horizon ({CropRows * PlantsPerRow:N0} interactive clusters)").transform;
            cropRoot.SetParent(transform);
            int index = 0;
            for (int row = 0; row < CropRows; row++)
            for (int column = 0; column < PlantsPerRow; column++)
            {
                float x = (column - (PlantsPerRow - 1) * .5f) * PlantSpacing;
                float z = RowStart + row * RowSpacing + Mathf.Sin(column * 1.3f + row) * .055f;
                PlantController plant = PlantController.Create(cropRoot, new Vector3(x, .13f, z), _stem, _leaf, _bud, index);
                if (IsHarvested(index)) plant.SetAlreadyHarvested();
                Plants.Add(plant);
                index++;
            }
        }

        private void LoadHarvestState(int alreadyHarvested)
        {
            _harvestBits = new byte[(GameData.Goal + 7) / 8];
            string encoded = GameManager.Instance != null ? GameManager.Instance.Data.harvestedField : null;
            if (!string.IsNullOrEmpty(encoded))
            {
                try
                {
                    byte[] loaded = System.Convert.FromBase64String(encoded);
                    if (loaded.Length == _harvestBits.Length)
                    {
                        System.Array.Copy(loaded, _harvestBits, loaded.Length);
                        return;
                    }
                    if (loaded.Length == 125000)
                    {
                        // The original 1,000-wide field starts halfway through a byte.
                        for(int i=0;i<loaded.Length*8;i++)
                            if((loaded[i>>3]&(1<<(i&7)))!=0)MarkHarvested(OriginalPlot(i));
                        return;
                    }
                }
                catch (System.FormatException) { }
            }
            for (int index = 0; index < Mathf.Min(alreadyHarvested, GameData.Goal); index++) MarkHarvested(alreadyHarvested<=1000000 ? OriginalPlot(index) : index);
        }

        public bool IsHarvested(int index) => index >= 0 && index < GameData.Goal && (_harvestBits[index >> 3] & (1 << (index & 7))) != 0;

        internal void RemoteCut(int index)
        {
            if(index<0 || index>=GameData.Goal || IsHarvested(index))return;
            _millionField.RemoteCut(index);
            MarkHarvested(index);
        }
        public void MarkHarvested(int index)
        {
            if (index < 0 || index >= GameData.Goal) return;
            _harvestBits[index >> 3] |= (byte)(1 << (index & 7));
        }

        public string ExportHarvestState() => _harvestBits == null ? string.Empty : System.Convert.ToBase64String(_harvestBits);

        internal StrainLot CutLot=>_millionField?_millionField.batchLot:default;
        internal int HarvestBonus=>_millionField ? _millionField.HarvestBonus : 0;
        internal bool HasTarget(Transform eye,float range,int tool)=>_millionField && _millionField.HasTarget(eye,range,tool);

        internal int HarvestBatch(Vector3 position, float range, int limit, out Vector3 first, out int gold, Vector3 forward,int tool=0,int sector=0)
        {
            if (_millionField != null) return _millionField.HarvestBatch(position, range, limit, out first, out gold, forward,tool,sector);
            first = default;
            gold = 0;
            return 0;
        }

        private void BuildBarnyard()
        {
            if (BuildProductionBarnyard()) return;
            Transform barn = new GameObject("Rounded Gambrel Sunset Barn").transform;
            barn.SetParent(transform); barn.position = new Vector3(-34f, 0, -8f);
            RoundedBlock(barn, "Stone Foundation", new Vector3(0, .32f, 0), new Vector3(12.5f, .64f, 9.4f), _path);
            RoundedBlock(barn, "Beveled Barn Body", new Vector3(0, 3.25f, 0), new Vector3(12f, 5.9f, 9f), _barn);
            for (int stone = -5; stone <= 5; stone++)
            {
                float width = stone % 2 == 0 ? .82f : .94f;
                RoundedBlock(barn, "Individual Foundation Stone", new Vector3(stone * 1.08f, .34f, -4.76f), new Vector3(width, .42f, .16f), stone % 3 == 0 ? _metal : _path);
            }

            GameObject upperLeft = RoundedBlock(barn, "Upper Gambrel Roof Left", new Vector3(-1.53f, 7.66f, 0), new Vector3(3.45f, .34f, 9.8f), _barnDark); upperLeft.transform.localRotation = Quaternion.Euler(0, 0, 19f);
            GameObject upperRight = RoundedBlock(barn, "Upper Gambrel Roof Right", new Vector3(1.53f, 7.66f, 0), new Vector3(3.45f, .34f, 9.8f), _barnDark); upperRight.transform.localRotation = Quaternion.Euler(0, 0, -19f);
            GameObject lowerLeft = RoundedBlock(barn, "Lower Gambrel Roof Left", new Vector3(-4.58f, 6.23f, 0), new Vector3(3.85f, .38f, 10f), _barnDark); lowerLeft.transform.localRotation = Quaternion.Euler(0, 0, 29f);
            GameObject lowerRight = RoundedBlock(barn, "Lower Gambrel Roof Right", new Vector3(4.58f, 6.23f, 0), new Vector3(3.85f, .38f, 10f), _barnDark); lowerRight.transform.localRotation = Quaternion.Euler(0, 0, -29f);
            RoundedBlock(barn, "Roof Ridge Cap", new Vector3(0, 8.22f, 0), new Vector3(.42f, .42f, 10.1f), _metal);
            for (int seam = -4; seam <= 4; seam++)
            {
                float z = seam * 1.08f;
                GameObject ribA = RoundedBlock(barn, "Raised Roof Seam", new Vector3(-1.53f, 7.86f, z), new Vector3(3.35f, .07f, .06f), _metal); ribA.transform.localRotation = Quaternion.Euler(0, 0, 19f);
                GameObject ribB = RoundedBlock(barn, "Raised Roof Seam", new Vector3(1.53f, 7.86f, z), new Vector3(3.35f, .07f, .06f), _metal); ribB.transform.localRotation = Quaternion.Euler(0, 0, -19f);
                GameObject ribC = RoundedBlock(barn, "Raised Roof Seam", new Vector3(-4.58f, 6.45f, z), new Vector3(3.74f, .07f, .06f), _metal); ribC.transform.localRotation = Quaternion.Euler(0, 0, 29f);
                GameObject ribD = RoundedBlock(barn, "Raised Roof Seam", new Vector3(4.58f, 6.45f, z), new Vector3(3.74f, .07f, .06f), _metal); ribD.transform.localRotation = Quaternion.Euler(0, 0, -29f);
            }
            GameObject frontFasciaA = RoundedBlock(barn, "Front Roof Fascia", new Vector3(-1.53f, 7.65f, -5.05f), new Vector3(3.52f, .22f, .16f), _cream); frontFasciaA.transform.localRotation = Quaternion.Euler(0, 0, 19f);
            GameObject frontFasciaB = RoundedBlock(barn, "Front Roof Fascia", new Vector3(1.53f, 7.65f, -5.05f), new Vector3(3.52f, .22f, .16f), _cream); frontFasciaB.transform.localRotation = Quaternion.Euler(0, 0, -19f);
            GameObject frontFasciaC = RoundedBlock(barn, "Front Roof Fascia", new Vector3(-4.58f, 6.23f, -5.05f), new Vector3(3.94f, .22f, .16f), _cream); frontFasciaC.transform.localRotation = Quaternion.Euler(0, 0, 29f);
            GameObject frontFasciaD = RoundedBlock(barn, "Front Roof Fascia", new Vector3(4.58f, 6.23f, -5.05f), new Vector3(3.94f, .22f, .16f), _cream); frontFasciaD.transform.localRotation = Quaternion.Euler(0, 0, -29f);

            RoundedBlock(barn, "Inset Barn Door", new Vector3(0, 2.35f, -4.58f), new Vector3(4.35f, 4.65f, .24f), _wood);
            for (int plank = -2; plank <= 2; plank++)
                RoundedBlock(barn, "Recessed Door Plank Seam", new Vector3(plank * .82f, 2.35f, -4.825f), new Vector3(.045f, 4.35f, .035f), _barnDark);
            RoundedBlock(barn, "Cross Trim A", new Vector3(0, 2.35f, -4.76f), new Vector3(4.8f, .2f, .11f), _cream).transform.localRotation = Quaternion.Euler(0, 0, 45f);
            RoundedBlock(barn, "Cross Trim B", new Vector3(0, 2.35f, -4.77f), new Vector3(4.8f, .2f, .11f), _cream).transform.localRotation = Quaternion.Euler(0, 0, -45f);
            RoundedBlock(barn, "Door Header", new Vector3(0, 4.78f, -4.76f), new Vector3(5.15f, .25f, .13f), _cream);
            RoundedBlock(barn, "Sliding Door Rail", new Vector3(0, 4.98f, -4.9f), new Vector3(5.72f, .11f, .11f), _metal);
            for (int roller = -1; roller <= 1; roller += 2)
                DecorativePrimitive(barn, PrimitiveType.Cylinder, "Sliding Door Roller", new Vector3(roller * 1.65f, 4.91f, -5f), new Vector3(.13f, .07f, .13f), _metal).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            RoundedBlock(barn, "Door Handle", new Vector3(1.65f, 2.28f, -4.94f), new Vector3(.12f, .72f, .1f), _metal);
            RoundedBlock(barn, "Loft Window Frame", new Vector3(0, 5.58f, -4.67f), new Vector3(2.38f, 1.45f, .18f), _cream);
            RoundedBlock(barn, "Loft Window Glass", new Vector3(0, 5.58f, -4.79f), new Vector3(2.04f, 1.13f, .09f), _glass);
            RoundedBlock(barn, "Loft Window Sill", new Vector3(0, 4.91f, -4.91f), new Vector3(2.62f, .16f, .22f), _cream);
            RoundedBlock(barn, "Window Mullion H", new Vector3(0, 5.58f, -4.87f), new Vector3(2.15f, .1f, .06f), _cream);
            RoundedBlock(barn, "Window Mullion V", new Vector3(0, 5.58f, -4.88f), new Vector3(.1f, 1.25f, .06f), _cream);

            for (int batten = -5; batten <= 5; batten++)
            {
                float x = batten * 1.03f;
                if (Mathf.Abs(x) < 2.45f) continue;
                RoundedBlock(barn, "Front Board-and-Batten", new Vector3(x, 3.15f, -4.62f), new Vector3(.085f, 5.55f, .08f), _barnDark);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                RoundedBlock(barn, "Corner Post", new Vector3(side * 5.82f, 3.2f, -4.68f), new Vector3(.3f, 5.85f, .3f), _cream);
                RoundedBlock(barn, "Side Window Frame", new Vector3(side * 6.04f, 3.3f, .9f), new Vector3(.16f, 1.65f, 2.15f), _cream);
                RoundedBlock(barn, "Side Window Glass", new Vector3(side * 6.14f, 3.3f, .9f), new Vector3(.08f, 1.35f, 1.84f), _glass);
                Transform gutter = DecorativePrimitive(barn, PrimitiveType.Cylinder, "Rounded Eave Gutter", new Vector3(side * 6.05f, 5.48f, 0), new Vector3(.11f, 4.92f, .11f), _metal).transform; gutter.localRotation = Quaternion.Euler(90f, 0, 0);
                Transform downspout = DecorativePrimitive(barn, PrimitiveType.Cylinder, "Barn Downspout", new Vector3(side * 6.02f, 2.72f, -4.55f), new Vector3(.09f, 2.7f, .09f), _metal).transform;
                downspout.localRotation = Quaternion.Euler(0, 0, side * 1.5f);
            }

            Transform cupola = new GameObject("Barn Cupola").transform; cupola.SetParent(barn); cupola.localPosition = new Vector3(0, 8.15f, .9f);
            RoundedBlock(cupola, "Cupola Body", new Vector3(0, .68f, 0), new Vector3(1.65f, 1.25f, 1.65f), _cream);
            RoundedBlock(cupola, "Cupola Dark Window", new Vector3(0, .72f, -.84f), new Vector3(.92f, .62f, .08f), _glass);
            GameObject cupolaRoofLeft = RoundedBlock(cupola, "Pitched Cupola Roof Left", new Vector3(-.5f, 1.55f, 0), new Vector3(1.35f, .2f, 2.08f), _barnDark); cupolaRoofLeft.transform.localRotation = Quaternion.Euler(0, 0, 27f);
            GameObject cupolaRoofRight = RoundedBlock(cupola, "Pitched Cupola Roof Right", new Vector3(.5f, 1.55f, 0), new Vector3(1.35f, .2f, 2.08f), _barnDark); cupolaRoofRight.transform.localRotation = Quaternion.Euler(0, 0, -27f);
            RoundedBlock(cupola, "Cupola Ridge Cap", new Vector3(0, 1.86f, 0), new Vector3(.18f, .18f, 2.18f), _metal);
            Transform vanePost = DecorativePrimitive(cupola, PrimitiveType.Cylinder, "Weather Vane Post", new Vector3(0, 2.1f, 0), new Vector3(.055f, .6f, .055f), _metal).transform;
            Transform vaneArrow = RoundedBlock(cupola, "Weather Vane Arrow", new Vector3(0, 2.55f, 0), new Vector3(1.25f, .08f, .08f), _metal).transform; vaneArrow.localRotation = Quaternion.Euler(0, 18f, 0);

            for (int lampSide = -1; lampSide <= 1; lampSide += 2)
            {
                Transform lampArm = DecorativePrimitive(barn, PrimitiveType.Cylinder, "Gooseneck Lamp Arm", new Vector3(lampSide * 3.2f, 5.05f, -4.92f), new Vector3(.045f, .38f, .045f), _metal).transform; lampArm.localRotation = Quaternion.Euler(68f, 0, 0);
                DecorativePrimitive(barn, PrimitiveType.Sphere, "Warm Barn Lamp", new Vector3(lampSide * 3.2f, 4.75f, -5.18f), new Vector3(.22f, .14f, .22f), _cream);
            }

            Transform silo = new GameObject("Water Silo").transform;
            silo.SetParent(transform); silo.position = new Vector3(-48f, 0, -6f);
            Primitive(silo, PrimitiveType.Cylinder, "Silo Tank", new Vector3(0, 3.8f, 0), new Vector3(3.2f, 3.8f, 3.2f), _metal);
            Primitive(silo, PrimitiveType.Sphere, "Silo Cap", new Vector3(0, 7.55f, 0), new Vector3(3.25f, 1.1f, 3.25f), _barnDark);
            for (int band = 1; band <= 3; band++)
                DecorativePrimitive(silo, PrimitiveType.Cylinder, "Silo Reinforcing Band", new Vector3(0, band * 1.9f, 0), new Vector3(3.26f, .07f, 3.26f), _cream);
            FarmLadder.Fit(silo,new(0,0,-3.28f),6.91f,180);
            Block(silo,"Ladder landing",new(0,6.85f,-3.05f),new(1.2f,.12f,.84f),_wood);
            RoundedBlock(silo, "Silo Ladder Left Rail", new Vector3(-.35f, 3.55f, -3.22f), new Vector3(.09f, 6.5f, .09f), _cream);
            RoundedBlock(silo, "Silo Ladder Right Rail", new Vector3(.35f, 3.55f, -3.22f), new Vector3(.09f, 6.5f, .09f), _cream);
            for (int rung = 0; rung < 10; rung++)
                RoundedBlock(silo, "Silo Ladder Rung", new Vector3(0, .7f + rung * .64f, -3.28f), new Vector3(.78f, .07f, .07f), _cream);

            for (int i = 0; i < 5; i++)
            {
                Transform crate = new GameObject("Harvest Crate").transform;
                crate.SetParent(transform); crate.position = new Vector3(-27f + (i % 3) * 2.1f, .55f, -8f + (i / 3) * 2f);
                Material cratePaint = i % 2 == 0 ? _wood : _leaf;
                Block(crate, "Crate", Vector3.zero, new Vector3(1.7f, 1.1f, 1.5f), cratePaint);
                Block(crate, "Crate Rim", new Vector3(0, .58f, 0), new Vector3(1.86f, .12f, 1.66f), _cream);
                for (int slat = -1; slat <= 1; slat++)
                {
                    RoundedBlock(crate, "Crate Front Slat", new Vector3(slat * .48f, 0, -.77f), new Vector3(.38f, .86f, .08f), cratePaint);
                    RoundedBlock(crate, "Crate Back Slat", new Vector3(slat * .48f, 0, .77f), new Vector3(.38f, .86f, .08f), cratePaint);
                }
                for (int cornerX = -1; cornerX <= 1; cornerX += 2)
                for (int cornerZ = -1; cornerZ <= 1; cornerZ += 2)
                    RoundedBlock(crate, "Crate Corner Post", new Vector3(cornerX * .78f, 0, cornerZ * .68f), new Vector3(.12f, 1.04f, .12f), _cream);
            }

            BuildEquipmentWorkshop();
        }

        private void BuildEquipmentWorkshop()
        {
            Transform workshop = new GameObject("After-Hours Equipment Workshop").transform;
            workshop.SetParent(transform,false);
            workshop.localPosition = new(-20.5f, 0f, -14.98f);
            Material dark=Mat(new Color(.046f,.1f,.095f),.13f);
            Material trim=Mat(new Color(.78f,.44f,.168f),.37f);
            Material glow=Mat(Palette.Cream);
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor",new Color(1.6f,.86f,.32f));
            Material shade=Mat(new Color(.061f,.29f,.266f));
            Material panel=PbrMat(new Color(.37f,.74f,.78f),"farm_wood",0,.008f,new(1,2));

            void Part(string name, Vector3 p, Vector3 size, Material finish,float pitch=0)
            {
                MeshObject(workshop,name,p,size,ProceduralArt.RoundedBoxMesh,finish).transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
            Block(workshop, "Workshop deck", new(0,.14f,0),new(7.7f,.28f,4.25f),_wood);
            Block(workshop, "Workbench top", new(0,1.12f,-.18f),new(6.65f,.22f,1.55f),_wood);
            Block(workshop,"Storage cabinet",new(0,.69f,-.13f),new(6.34f,.85f,1.36f),dark);
            Block(workshop,"Timber screen",new(0,2.35f,.79f),new(6.65f,2.38f,.18f),panel);
            for(int j=-10;j<=10;j++)
                Part("Slat",new(j*.305f,2.35f,.69f),new(.027f,2.35f,.043f),dark);
            for(int j=-2;j<=2;j++)
            {
                Part("Drawer front",new(j*1.24f,.677f,-.836f),new(1.19f,.66f,.096f),shade);
                Part("Brass pull",new(j*1.24f,.84f,-.921f),new(.28f,.062f,.088f),trim);
            }
            Part("Counter edge",new(0,1.13f,-.964f),new(6.67f,.057f,.046f),trim);
            for(int side=-1;side<=1;side+=2)
            {
                Block(workshop, "Canopy post",new(side*3.35f,2.25f,.65f),new(.25f,4.2f,.25f),_wood);
                Part("Cast post shoe",new(side*3.35f,.62f,.65f),new(.32f,.73f,.32f),dark);
                Part("Brace",new(side*3.35f,3.63f,.06f),new(.15f,.15f,1.64f),_wood,39);
                Part("Rafter",new(side*3.35f,4.37f,.22f),new(.16f,.18f,3.65f),_wood,-10);
            }
            for(int i=-8;i<=8;i++)
            {
                var cloth=i%2==0 ? shade:_cream;
                Part("Canvas",new(i*.456f,4.49f,.23f),new(.465f,.098f,3.78f),cloth,-10);
                Part("Hem",new(i*.456f,4.065f,-1.623f),new(.457f,.25f,.077f),cloth);
                DecorativePrimitive(workshop,PrimitiveType.Sphere,"Scallop",new(i*.456f,3.959f,-1.623f),new(.455f,.249f,.072f),cloth);
            }
            Part("Brass fascia",new(0,3.598f,-1.548f),new(5.13f,.634f,.155f),trim);
            Part("Sign face",new(0,3.598f,-1.635f),new(5.01f,.517f,.066f),dark);
            var font=Resources.Load<Font>("Fonts/Rye-Regular");
            var paint=new Material(Resources.Load<Shader>("PaintedLetters")) {mainTexture=font.material.mainTexture};
            void Type(string text,Vector3 pos,float width)
            {
                var t=new GameObject("Painted "+text).AddComponent<TextMesh>();
                t.transform.SetParent(workshop,false); t.transform.localPosition=pos;
                t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
                t.font=font;t.fontSize=96;t.color=Palette.Cream;t.text=text;
                var r=t.GetComponent<MeshRenderer>();r.sharedMaterial=paint;
                t.characterSize=width/Mathf.Max(.01f,r.localBounds.size.x);
            }
            Type("After Hours Lab",new(0,3.606f,-1.68f),3.83f);
            foreach(int side in new[]{-1,1})
            {
                Part("Sign hanger",new(2.18f*side,3.99f,-1.506f),new(.073f,.45f,.068f),dark);
                DecorativePrimitive(workshop,PrimitiveType.Sphere,"Rivet",new(2.22f*side,3.59f,-1.676f),new(.084f,.084f,.063f),trim);
                Part("Wire",new(2.98f*side,3.68f,-.42f),new(.035f,1.27f,.035f),dark);
                DecorativePrimitive(workshop,PrimitiveType.Cylinder,"Lamp shade",new(2.98f*side,3.12f,-.42f),new(.42f,.068f,.42f),dark);
                DecorativePrimitive(workshop,PrimitiveType.Sphere,"Filament",new(2.98f*side,3,-.42f),new(.212f,.275f,.212f),glow);
                var lamp=new GameObject("Counter light").AddComponent<Light>();
                lamp.transform.SetParent(workshop,false);lamp.transform.localPosition=new(2.98f*side,2.93f,-.42f);
                lamp.range=4; lamp.intensity=1.25f;lamp.color=new Color(1,.61f,.32f);
            }
            // Walkable canopy, collidable valance and sign. Keep the sales aisle open.
            var canopy=Block(workshop,"Awning surface",new(0,4.49f,.23f),new(7.76f,.096f,3.78f),shade);
            canopy.transform.localRotation=Quaternion.Euler(-10,0,0);
            canopy.GetComponent<Renderer>().enabled=false;
            var fascia=workshop.gameObject.AddComponent<BoxCollider>();
            fascia.center=new(0,3.62f,-1.55f);fascia.size=new(5.17f,.7f,.2f);
            var hem=workshop.gameObject.AddComponent<BoxCollider>();
            hem.center=new(0,4,-1.62f);hem.size=new(7.77f,.38f,.11f);
            workshop.localRotation=Quaternion.Euler(0,180,0);
            workshop.gameObject.AddComponent<WorkshopDisplay>();
        }

        private void BuildFieldInfrastructure()
        {
            if (BuildProductionInfrastructure()) return;
            for (int row = 1; row < CropRows; row += 4)
            {
                float z = RowStart + row * RowSpacing - RowSpacing * .48f;
                GameObject pipe = Primitive(transform, PrimitiveType.Cylinder, "Drip Irrigation Main", new Vector3(0, .26f, z), new Vector3(.055f, 24.5f, .055f), _rubber);
                pipe.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                Destroy(pipe.GetComponent<Collider>());
                for (int nozzle = -4; nozzle <= 4; nozzle++)
                {
                    Primitive(transform, PrimitiveType.Sphere, "Irrigation Coupler", new Vector3(nozzle * 5.6f, .26f, z), new Vector3(.13f, .13f, .13f), _metal);
                }
            }

            Transform tower = new GameObject("Field Water Tower").transform;
            tower.SetParent(transform); tower.position = new Vector3(34f, 0, 18f);
            for (int leg = -1; leg <= 1; leg += 2)
            for (int depth = -1; depth <= 1; depth += 2)
                Block(tower, "Tower Leg", new Vector3(leg * 1.25f, 3.2f, depth * 1.25f), new Vector3(.2f, 6.4f, .2f), _metal).transform.localRotation = Quaternion.Euler(depth * 2f, 0, leg * 2f);
            for (int side = -1; side <= 1; side += 2)
            {
                RoundedBlock(tower, "Tower Cross Brace", new Vector3(side * .92f, 3.15f, -1.28f), new Vector3(.1f, 4.7f, .1f), _cream).transform.localRotation = Quaternion.Euler(0, 0, side * 24f);
                RoundedBlock(tower, "Tower Cross Brace", new Vector3(side * .92f, 3.15f, 1.28f), new Vector3(.1f, 4.7f, .1f), _cream).transform.localRotation = Quaternion.Euler(0, 0, side * -24f);
            }
            Primitive(tower, PrimitiveType.Cylinder, "Water Tank", new Vector3(0, 7.05f, 0), new Vector3(2.7f, 2.15f, 2.7f), _metal);
            Primitive(tower, PrimitiveType.Sphere, "Tank Cap", new Vector3(0, 9.12f, 0), new Vector3(2.72f, .65f, 2.72f), _barnDark);
            Block(tower, "Tank Band", new Vector3(0, 6.4f, -2.72f), new Vector3(5.5f, .18f, .12f), _cream);

            Transform windmill = new GameObject("Wind Pump Landmark").transform;
            windmill.SetParent(transform); windmill.position = new Vector3(36f, 0, 52f);
            Block(windmill, "Mast", new Vector3(0, 5.2f, 0), new Vector3(.28f, 10.4f, .28f), _wood);
            Primitive(windmill, PrimitiveType.Cylinder, "Rotor Hub", new Vector3(0, 9.4f, -.18f), new Vector3(.42f, .28f, .42f), _metal).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            RoundedBlock(windmill, "Windmill Tail Vane", new Vector3(0, 9.45f, 2.1f), new Vector3(2.4f, 1.15f, .12f), _barn);
            for (int blade = 0; blade < 8; blade++)
            {
                GameObject vane = Block(windmill, "Wind Vane", new Vector3(0, 9.4f, -.32f), new Vector3(.32f, 3.65f, .1f), blade % 2 == 0 ? _cream : _metal);
                vane.transform.localRotation = Quaternion.Euler(0, 0, blade * 45f);
            }

            for (int i = 0; i < 8; i++)
            {
                GameObject bale = Primitive(transform, PrimitiveType.Cylinder, "Wrapped Hay Bale", new Vector3(-42f + (i % 4) * 2.4f, 1.05f, 7f + (i / 4) * 2.4f), new Vector3(1.05f, 1.15f, 1.05f), _path);
                bale.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        }

        private void BuildBoundary()
        {
            if (BuildProductionBoundary()) return;
            for (int i = -10; i <= 10; i++)
            {
                Block(transform, "Fence Rail", new Vector3(i * 6f, .85f, -13f), new Vector3(5.8f, .18f, .18f), _cream);
                Block(transform, "Fence Post", new Vector3(i * 6f, .8f, -13f), new Vector3(.24f, 1.7f, .24f), _wood);
            }
        }

        public BarnStore Shop { get; private set; }
        public BarnPress PressTable { get; private set; }
        public Vector3 SupplyDoor { get; private set; } = new(-34,0,-1);


        public Vector3 RollerPosition=>SupplyDoor+new Vector3(3f,0,1.4f);
        public OrchardTruck Pickup { get; private set; }

        private bool BuildProductionBarnyard()
        {
            if (Resources.Load<GameObject>("Models/PixelModernFarm/FieldFence") == null) return false;

            Vector3 barn = new(-36f,0,-22f);
            Hayloft.Build(transform,barn);
            Shop=new GameObject("Farm Supply interior").AddComponent<BarnStore>();
            Shop.Build(transform,barn);
            SupplyDoor = barn + Vector3.forward * 6.4f;
            Granary.Build(transform,new Vector3(-50.8f,0,-23));
            gameObject.AddComponent<SiloFleet>();
            gameObject.AddComponent<BackMarket>();
            var rack=new GameObject("Jetpack stand");
            rack.transform.SetParent(transform,false);
            rack.AddComponent<FlightStand>();
            for(int i=-1;i<=1;i++)
                PlaceModel("FieldFence","Equipment yard rail "+i,new Vector3(-19f+4*i,0,-22),Vector3.one,0,true);
            Farmhouse.Build(transform,Farmhouse.Site);
            if (WorkshopAccess.Allowed)
            {
                var workshop=new GameObject("Field test workshop");
                workshop.transform.SetParent(transform,false);workshop.AddComponent<TestWorkshop>();
            }
            Pickup=OrchardTruck.Park(transform,new Vector3(-27.06f,0f,FarmCoop.Guest?-7.25f:-12.97f));
            OrchardCrates.Place(transform);
            PlaceModel("GardenTools", "Detailed Garden Tool Rack", new Vector3(-16f, 0f, -16.8f), Vector3.one, 180f, true);
            PlaceModel("FuelTank", "Detailed Farm Fuel Tank", new Vector3(-10f, 0f, -21f), Vector3.one, 90f, true);
            gameObject.AddComponent<HayStack>().Build(new Vector3(-42.68f, 0f, -14.55f));
            DressEntrance(PlaceModel("FarmSign", "Smoke Your Heart Out Farm Sign", new Vector3(-7f, 0f, -10.7f), Vector3.one * 1.25f, 180f, true));

            gameObject.AddComponent<YardFlowers>().Plant();
            BuildEquipmentWorkshop();
            return true;
        }

        void MachineryDisplay()
        {
            // Coachwork only. No harvest controller, inventory or exhaust on showroom units.
            for(int i=0;i<2;i++)
            {
                var body=new GameObject(i==0?"Tractor display":"Combine display").transform;
                body.SetParent(transform,false);
                body.localPosition=new(i==0?43:54,.02f,-23);
                body.localRotation=Quaternion.Euler(0,i==0?22:-22,0);
                if(i==0)TractorCoachwork.Fit(body,_tractorPaint);
                else TractorCoachwork.FitCombine(body,1,out _);
                AddCombinedBoxCollider(body.gameObject);
            }
            var sign=new GameObject("Machinery dealer sign").transform;
            sign.SetParent(transform,false);
            sign.localPosition=new(48,0,-18);
            sign.localRotation=Quaternion.Euler(0,180,0);
            for(int side=-1;side<=1;side+=2)
                Block(sign,"Cedar post",new(side*1.54f,.94f,0),new(.155f,1.88f,.155f),_wood);
            Block(sign,"Machinery board",new(0,1.43f,-.11f),new(3.85f,1.18f,.14f),_wood);
            Block(sign,"Rain cap",new(0,2.04f,-.11f),new(4,.095f,.28f),_wood);
            var font=Resources.Load<Font>("Fonts/Rye-Regular");
            void Paint(string line,float y,float width,Color color)
            {
                var text=new GameObject(line).AddComponent<TextMesh>();
                text.transform.SetParent(sign,false);
                text.transform.localPosition=new(0,y,-.188f);
                text.font=font;text.fontSize=96;text.anchor=TextAnchor.MiddleCenter;
                text.text=line;text.color=color;
                var letters=text.GetComponent<MeshRenderer>();
                letters.sharedMaterial=font.material;
                text.characterSize=width/letters.localBounds.size.x;
            }
            Paint("BUY BOTH AT",1.69f,1.45f,Palette.Sun);
            Paint("TRACTOR FIELD SERVICE",1.29f,3.49f,Palette.Cream);
        }

        Transform windRotor;
        void Update()
        {
            if(windRotor)windRotor.Rotate(Vector3.forward,Time.deltaTime*(42+7*Mathf.Sin(Time.time*.34f)),Space.Self);
        }

        private bool BuildProductionInfrastructure()
        {
            gameObject.AddComponent<CedarTower>().Build();
            MachineryDisplay();
            var turbine=PlaceModel("WindTurbine","Detailed Sunset Wind Turbine",new Vector3(49f,0f,-28f),Vector3.one*1.35f,18f,false);
            if (turbine)
            {
                // These two meshes are exported as siblings with different origins.
                Transform blades=null,hub=null;
                foreach(Transform part in turbine.transform)
                {
                    if(part.name.EndsWith("/rotor/white"))blades=part;
                    if(part.name.EndsWith("/rotor/slate"))hub=part;
                }
                if(blades && hub)
                {
                    windRotor=new GameObject("Wind rotor").transform;
                    windRotor.SetParent(turbine.transform,false);
                    windRotor.localPosition=hub.localPosition;
                    blades.SetParent(windRotor,true);
                    hub.SetParent(windRotor,true);
                }
                // The rotor is overhead. Keep the path around its mast walkable.
                var mast=turbine.AddComponent<CapsuleCollider>();
                mast.height=15; mast.center=Vector3.up*7.5f; mast.radius=.58f;
            }
            PlaceModel("Scarecrow", "Detailed Field Scarecrow", new Vector3(12f, 0f, -1.92f), Vector3.one * 1.08f, -24f, true);
            PlaceModel("RoundBaler", "Detailed Round Baler", new Vector3(37f, 0f, -15f), Vector3.one, 48f, true);
            gameObject.AddComponent<BaleWagon>().Build();
            return true;
        }

        private bool BuildProductionBoundary()
        {
            if (Resources.Load<GameObject>("Models/PixelModernFarm/FieldFence") == null) return false;

            const float segment = 4f;
            for (int i = -16; i <= 16; i++)
                if (i != 0 && (i < -11 || i > -7)) PlaceModel("FieldFence", "Detailed Front Fence " + i, new Vector3(i * segment, 0f, Mathf.Abs(i)<=2 ? -13f : -33f), Vector3.one, 0f, true);
            // The gate faces the field. Continue the road boundary behind it.
            for(int i=-2;i<=2;i++)
                PlaceModel("FieldFence","Back pasture rail "+i,new(i*segment,0,-33f),Vector3.one,0,true);
            PlaceModel("FieldGate", "Detailed Farm Gate", new Vector3(0f, 0f, -13f), Vector3.one, 0f, true);
            for (int i = 0; i < 6; i++)
            {
                PlaceModel("FieldFence", "West return " + i, new Vector3(-69.5f, 0f, -31f + i * segment), Vector3.one, 90f, true);
                PlaceModel("FieldFence", "East return " + i, new Vector3(69.5f, 0f, -31f + i * segment), Vector3.one, 90f, true);
            }
            return true;
        }

        private GameObject PlaceModel(string resourceName, string objectName, Vector3 position, Vector3 scale, float yaw, bool collider)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/PixelModernFarm/" + resourceName);
            if (prefab == null) return null;
            GameObject instance = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), transform);
            instance.name = objectName;
            instance.transform.localScale = scale;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            if (collider) AddCombinedBoxCollider(instance);
            return instance;
        }

        private static void AddCombinedBoxCollider(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds localBounds = new(root.transform.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
            foreach (Renderer renderer in renderers)
            {
                // A rotated world AABB would add a second margin on every side.
                Bounds bounds = renderer.localBounds;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * renderer.localToWorldMatrix;
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                for (int z = 0; z < 2; z++)
                    localBounds.Encapsulate(toRoot.MultiplyPoint3x4(new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z)));
            }
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = localBounds.center;
            box.size = localBounds.size;
        }

        private void BuildHorizon()
        {
            gameObject.AddComponent<FarmWindbreak>().Plant();
            gameObject.AddComponent<HarvestGarage>().Build(_wood,_barn,_metal,_cream,_rubber);
        }

        private void DressEntrance(GameObject sign)
        {
            if (!sign) return;
            var board = sign.transform;
            var font = Resources.Load<Font>("Fonts/Rye-Regular");
            DecorativePrimitive(board,PrimitiveType.Cube,"Oak backboard",new(0,1.58f,-.11f),new(2.63f,1.53f,.09f),_wood);
            DecorativePrimitive(board,PrimitiveType.Cube,"Sign face",new(0,1.58f,-.171f),new(2.49f,1.39f,.04f),_cream);
            for(int s=-1;s<=1;s+=2)
            for(int h=-1;h<=1;h+=2)
                DecorativePrimitive(board,PrimitiveType.Sphere,"Brass bolt",new(s*1.13f,1.58f+h*.56f,-.2f),new(.058f,.058f,.028f),_metal);
            var lettering = new Material(Resources.Load<Shader>("PaintedLetters")) {mainTexture=font.material.mainTexture};
            void Lettering(string label, float y, float width, Color color)
            {
                var text = new GameObject("Enamel lettering").AddComponent<TextMesh>();
                text.transform.SetParent(board,false);
                text.transform.localPosition = new Vector3(0,y,-.202f);
                text.font=font;
                text.fontSize=104;
                text.anchor=TextAnchor.MiddleCenter;
                text.alignment=TextAlignment.Center;
                text.color=color;
                text.text=label;
                var renderer = text.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=lettering;
                text.characterSize = width/Mathf.Max(.01f,renderer.localBounds.size.x);
            }
            Lettering("SMOKE YOUR",1.95f,1.65f,Palette.Ink);
            Lettering("HEART OUT",1.52f,1.93f,Palette.BarnDark);
            Lettering("F A M I L Y    F A R M",1.12f,1.17f,Palette.Ink);
            DecorativePrimitive(board,PrimitiveType.Cube,"Painted sign cap",new(0,2.37f,0),new(2.92f,.12f,.33f),_barn);
            var glow = Mat(Palette.Sun);
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor",new Color(1.75f,.69f,.14f));
            var wire = new GameObject("Gate lights").AddComponent<LineRenderer>();
            wire.transform.SetParent(transform,false);
            wire.sharedMaterial=_rubber;
            wire.startWidth=wire.endWidth=.023f;
            wire.positionCount=41;
            for(int i=0;i<=40;i++)
            {
                float t=i/40f;
                Vector3 p=new(Mathf.Lerp(-4,4,t),3.66f-2.9f*t*(1-t),-13f);
                wire.SetPosition(i,p);
                if(i%4!=2) continue;
                DecorativePrimitive(transform,PrimitiveType.Cylinder,"Garden socket",p-Vector3.up*.05f,new(.065f,.065f,.065f),_rubber);
                DecorativePrimitive(transform,PrimitiveType.Sphere,"Warm bulb",p-Vector3.up*.17f,new(.118f,.147f,.118f),glow);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var pole=gameObject.AddComponent<BoxCollider>();
                pole.center=new(s*4,1.87f,-13);
                pole.size=new(.15f,3.74f,.15f);
                DecorativePrimitive(transform,PrimitiveType.Cylinder,"Gate light pole",new(s*4,1.87f,-13),new(.15f,1.87f,.15f),_wood);
                var lamp = new GameObject("Gate amber").AddComponent<Light>();
                lamp.transform.SetParent(transform,false);
                lamp.transform.localPosition=new(s*2.8f,2.9f,-12.6f);
                lamp.color=new Color(1,.58f,.2f);
                lamp.range=5.2f; lamp.intensity=1.3f; lamp.renderMode=LightRenderMode.ForceVertex;
            }
        }

        private void BuildLighting()
        {
            GameObject sun = new("Sun"); sun.transform.SetParent(transform); sun.transform.rotation = Quaternion.Euler(12f, 193f, 0);
            Light light = sun.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = .965f; light.color = new Color(1f,.764f,.546f); light.useColorTemperature = true; light.colorTemperature = 3900f; light.shadows = LightShadows.Soft; light.shadowStrength = .82f; light.shadowBias = .035f; light.shadowNormalBias = .22f;
            RenderSettings.sun = light;
            // Cool skylight keeps shaded leaves legible without a second set of cast shadows.
            var fill = new GameObject("Valley skylight").AddComponent<Light>();
            fill.transform.SetParent(transform, false);
            fill.transform.localRotation = Quaternion.Euler(54, 331, 0);
            fill.type = LightType.Directional;
            fill.shadows = LightShadows.None;
            fill.color = new Color(.945f, .898f, .94f);
            fill.intensity = .795f;
            fill.renderMode = LightRenderMode.ForcePixel;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.SkyNight, Palette.Purple, .28f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.Purple, Palette.Orange, .42f);
            RenderSettings.ambientGroundColor = Color.Lerp(Palette.Ink, Palette.Soil, .24f);
            RenderSettings.ambientIntensity = .50f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 52f; RenderSettings.fogEndDistance = 870f; RenderSettings.fogColor = DayNightWeather.ValleyHaze;
            Shader skyShader = Resources.Load<Shader>("FarmSky");
            if (skyShader != null)
            {
                Material sky = new(skyShader) { name = "Palette Farm Sky" };
                sky.SetColor("_TopColor", Color.Lerp(Palette.SkyNight, Palette.Purple, .16f)); sky.SetColor("_MidColor", Color.Lerp(Palette.Purple, Palette.SkyNight, .32f)); sky.SetColor("_HorizonColor", new Color(1f,.715f,.464f)); sky.SetColor("_GroundColor", Color.Lerp(Palette.Hill, Palette.Soil, .38f)); sky.SetColor("_CloudColor", Color.Lerp(Palette.Cream, Palette.Gold, .28f)); sky.SetColor("_SunColor", Color.Lerp(Palette.Gold, Palette.Cream, .62f)); sky.SetFloat("_Exposure", .94f);
                sky.SetTexture("_Billows", Resources.Load<Texture2D>("Textures/SunsetBillows"));
                sky.SetTexture("_Valley", Resources.Load<Texture2D>("Textures/ApricotValley"));
                RenderSettings.skybox = sky;
            }
        }

        public PlantController FindNearest(Vector3 position, float range)
        {
            PlantController nearest = null; float closest = range * range;
            foreach (PlantController plant in Plants)
            {
                if (plant.Harvested || !plant.gameObject.activeSelf) continue;
                float sqr = (plant.transform.position - position).sqrMagnitude;
                if (sqr < closest) { closest = sqr; nearest = plant; }
            }
            return nearest;
        }

        public void EnsureTractor()
        {
            var data=GameManager.Instance.Data;

            bool paired=data.combine>0;
            if(data.tractor>0)
            {
                if(!_tractor)_tractor=TractorController.Create(transform,_tractorPaint,0,_combine?-_combine.Sector:-1);
                _tractor.gameObject.SetActive(true);
            }
            if(_combine && _combine.CombineLevel!=data.combine)
            {
                _combine.gameObject.SetActive(false);
                Destroy(_combine.gameObject);
                _combine=null;
            }
            if(paired && !_combine)
                _combine=TractorController.Create(transform,_tractorPaint,data.combine,_tractor?-_tractor.Sector:1);
        }

        public void StartRaid() => StartCoroutine(RaidSequence.Run(this));

        private GameObject Block(Transform parent, string label, Vector3 pos, Vector3 scale, Material mat) => Primitive(parent, PrimitiveType.Cube, label, pos, scale, mat);

        private GameObject RoundedBlock(Transform parent, string label, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = new(label, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            go.transform.SetParent(parent); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = ProceduralArt.RoundedBoxMesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private GameObject Primitive(Transform parent, PrimitiveType type, string label, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type); go.name = label; go.transform.SetParent(parent); go.transform.localPosition = pos; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat; return go;
        }

        private GameObject DecorativePrimitive(Transform parent, PrimitiveType type, string label, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = Primitive(parent, type, label, pos, scale, mat);
            Collider collider = go.GetComponent<Collider>(); if (collider != null) Destroy(collider);
            return go;
        }

        private static GameObject MeshObject(Transform parent, string label, Vector3 pos, Vector3 scale, Mesh mesh, Material material)
        {
            GameObject go = new(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static Material PlantMat(Shader shader, Color color, Texture2D texture, float sway, Texture2D normal = null, Texture2D roughness = null, Texture2D ao = null)
        {
            Material material = new(shader) { name = "Living Crop Material", color = color, mainTexture = texture };
            material.SetFloat("_SwayStrength", sway);
            material.SetFloat("_Glossiness", .16f);
            if (normal != null) material.SetTexture("_BumpMap", normal);
            if (roughness != null) material.SetTexture("_RoughnessMap", roughness);
            if (ao != null) material.SetTexture("_OcclusionMap", ao);
            material.enableInstancing = true;
            return material;
        }

        internal static Material PbrMat(Color tint, string materialName, float metallic, float heightStrength, Vector2 scale)
        {
            Shader shader = Resources.Load<Shader>(materialName == "farm_soil" ? "WorkedSoil" : "FarmPBR") ?? Shader.Find("Standard");
            Material material = new(shader) { name = $"Generated PBR {materialName}", color = tint };
            string root = $"Textures/Generated/{materialName}/{materialName}_";
            material.SetTexture("_MainTex", ProceduralArt.LoadTexture(root + "basecolor"));
            material.SetTexture("_BumpMap", ProceduralArt.LoadTexture(root + "normal"));
            material.SetTexture("_RoughnessMap", ProceduralArt.LoadTexture(root + "roughness"));
            material.SetTexture("_OcclusionMap", ProceduralArt.LoadTexture(root + "ao"));
            material.SetTexture("_HeightMap", ProceduralArt.LoadTexture(root + "height"));
            material.SetFloat("_NormalStrength", .82f);
            material.SetFloat("_HeightStrength", heightStrength);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (materialName == "farm_soil") material.SetFloat("_Earth", 1);
            material.mainTextureScale = scale;
            material.enableInstancing = true;
            return material;
        }

        public static Material Mat(Color color, float metallic = 0f, Texture2D texture = null, Texture2D normal = null, Vector2? scale = null)
        {
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
            Material material = new(shader) { name = "Palette Material", color = color };
            if (texture != null) { material.mainTexture = texture; material.mainTextureScale = scale ?? new Vector2(2f, 2f); }
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal); material.SetFloat("_BumpScale", .62f); material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .22f + metallic * .48f);
            material.enableInstancing = true;
            return material;
        }
    }
}
