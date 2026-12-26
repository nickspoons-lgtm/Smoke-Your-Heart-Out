using UnityEngine;

namespace SmokeYourHeartOut
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonFarmer : MonoBehaviour
    {
        public Transform View { get; private set; }
        private CharacterController _controller;
        bool secondJump;
        float thrust;
        internal float PackCooldown {get;private set;}
        bool recharging,_spentInFlight;
        internal float Fuel=>thrust;
        internal void Vertical(int level,bool grounded,bool tap,bool held,float dt)
        {
            if(grounded)
            {
                if(_spentInFlight)
                {
                    _spentInFlight=false;recharging=true;PackCooldown=1;thrust=0;secondJump=false;
                }
                if(recharging)
                {
                    PackCooldown=Mathf.Max(0,PackCooldown-dt);
                    if(PackCooldown<.0001f){recharging=false;PackCooldown=0;}
                }
                _verticalVelocity=tap?6.4f:-1;
                if(recharging)return;
                secondJump=level>0;
                thrust=level switch {2=>.75f,3=>1.5f,4=>2.25f,5=>3,_=>0};
                return;
            }
            if(recharging && !_spentInFlight)
            {
                PackCooldown=1;
                _verticalVelocity+=Physics.gravity.y*dt;
                return;
            }
            if(tap && secondJump)
            {
                secondJump=false;_spentInFlight=true;
                _verticalVelocity=5.6f;
            }
            else if(held && level>=2 && thrust>0)
            {
                _spentInFlight=true;
                thrust=Mathf.Max(0,thrust-dt);
                _verticalVelocity=Mathf.MoveTowards(_verticalVelocity,3.6f,dt*12);
                if(thrust<=.0001f)
                {
                    thrust=0;secondJump=false;
                    _verticalVelocity=Mathf.Min(0,_verticalVelocity);
                }
            }
            else _verticalVelocity+=Physics.gravity.y*dt;
        }
        FarmLadder climbing;
        internal string LadderHint=>climbing?"W / S   Climb     Space   Let go":FarmLadder.Near(transform.position)?"F   Grab ladder     W / S   Climb":"";
        bool Climb(Vector3 input)
        {
            if(!climbing)
            {
                bool grab=Input.GetKeyDown(KeyCode.F);
                var nearby=FarmLadder.Near(transform.position);
                if(!grab && !(nearby && Input.GetKey(KeyCode.W) && nearby.Facing(transform)))return false;
                climbing=nearby;
                if(!climbing)return false;
                _verticalVelocity=0;
            }
            else if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F))
            {
                _verticalVelocity=Input.GetKeyDown(KeyCode.Space)?3.2f:0;
                climbing=null;return true;
            }
            if(climbing.Step(_controller,input.z,Time.deltaTime))climbing=null;
            return true;
        }
        private float _pitch, _verticalVelocity, _actionCooldown;
        private Vector3 _cameraHome;
        private Transform _handsRoot;
        private Camera _worldLens,_handLens;
        private RollingSheet _roll;
        private LineRenderer _tipSmoke;
        private Vector3 _plumeMiddle, _plumeTail;
        private bool _plumeActive;
        private Transform _bowlTip;
        private PocketPress _pocketPress;
        private Material _feedGlass, _seaGlass, _violetGlass, _beakerAir, _rigAir, _loopAir, _frontLoop;
        private Material _emberHeat, _lagoon, _orchid;
        private readonly Transform[] _returnBubbles = new Transform[5];
        private static readonly int Slope = Shader.PropertyToID("_Slope");
        private void OnDestroy()
        {
            _leftHand?.Dispose(); _rightHand?.Dispose();
            if (_handPaint) Destroy(_handPaint);
            if (_denim) Destroy(_denim);
            if (_leftSleeve) Destroy(_leftSleeve);
            if (_rightSleeve) Destroy(_rightSleeve);
            _pocketPress?.Dispose();
            _roll?.Dispose();
            _shears?.Dispose();
            _saw?.Dispose();
            crust?.Dispose();
            if (_tipSmoke != null) Destroy(_tipSmoke.sharedMaterial);
            if(_beakerAir)Destroy(_beakerAir);
            if(_rigAir)Destroy(_rigAir);
            if(_loopAir)Destroy(_loopAir);
            if(_frontLoop)Destroy(_frontLoop);
            if (_feedGlass) Destroy(_feedGlass);
            if (_seaGlass) Destroy(_seaGlass);
            if(_dabPool)Destroy(_dabPool);
            if(_dabResin)Destroy(_dabResin);
            if (_violetGlass) Destroy(_violetGlass);
            if (_lagoon != null) Destroy(_lagoon);
            if (_orchid != null) Destroy(_orchid);
            if (_emberHeat != null) Destroy(_emberHeat);
            if(_wrap)Destroy(_wrap);
            if(_blunt)Destroy(_blunt);
            if (_jointPaperMaterial) Destroy(_jointPaperMaterial);
            if (_goldJointMaterial) Destroy(_goldJointMaterial);
            if (_char) Destroy(_char.GetComponent<Renderer>().sharedMaterial);
            if (_filter)
            {
                Destroy(_filter.GetComponent<MeshFilter>().sharedMesh);
                Destroy(_filter.GetComponent<Renderer>().sharedMaterial);
            }
        }

        private Transform _leftArm, _rightArm, _joint, _ember;
        private Transform _bongProp;
        private Material _dabResin;
        private Mesh _dabPool;
        private Transform _concentrate;
        private Transform _rigProp, _rigBanger, _rigVapor, _rigCarbCap;
        private Vector3 _leftArmHome, _rightArmHome;
        private Transform _char, _filter;
        private EmberCrust crust;
        private Material burntWrap;
        private FarmerHand _leftHand, _rightHand;
        private Material _handPaint, _denim;
        private Mesh _leftSleeve, _rightSleeve;
        private Quaternion _leftArmHomeRotation, _rightArmHomeRotation;
        private float _harvestAnimation, _rollAnimation, _smokeAnimation, _smokeAnimationTotal, _dabAnimation;
        private bool _usingBong;
        private bool _usingGoldenJoint,_tobaccoDraw;
        private Material _wrap;
        private Mesh _blunt;
        private MeshFilter _wrapper;
        private MeshRenderer _jointRenderer;
        private Material _jointPaperMaterial, _goldJointMaterial;
        private int _drawPower;
        private bool _exhaled;
        private float _rollTotal;
        private float _dabTotal;
        private PruningShears _shears;
        private ChainSaw _saw;
        private float _cutDuration = .38f;
        private bool _cutPending,_cutGold,_cutHit;
        private Vector3 _rowPosition = new(0,.12f,.45f);
        private Quaternion _rowRotation = Quaternion.identity;
        private float _rowPitch;
        private float _travelHeld;
        private bool _travelLatch;
        public bool ReturnReady { get; private set; }
        bool truckTrip;
        Quaternion rowTruckHeading;
        internal bool TruckReturn=>ReturnReady && truckTrip;
        public float TripProgress => Mathf.Clamp01(_travelHeld / .85f);

        internal void Travel(GameManager game)
        {
            if (!game.Started || game.Paused || game.RaidActive) return;
            var pickup=game.World.Pickup;
            bool driving=pickup && pickup.Driving;
            bool returning=driving?pickup.AtHome:game.AtBarn;
            if(driving && returning && !TruckReturn)return;
            if (returning && !ReturnReady) { game.HUD.Toast("Walk to the field. Tickets start from your row."); return; }
            if(!returning && game.Data.barnTickets<1){game.HUD.Toast("Buy a barn ticket at Farm Supply first.");return;}
            var departure=transform.position;
            var facing=transform.rotation;
            if(driving)
            {
                var heading=pickup.transform.rotation;
                if(!pickup.Relocate(game,returning,_rowPosition,rowTruckHeading))return;
                if(!returning)rowTruckHeading=heading;
            }
            if (!returning)
            {
                game.Data.barnTickets--;
                _rowPosition = departure;
                _rowRotation = facing;
                _rowPitch = _pitch;
            }
            ReturnReady = !returning;
            truckTrip=driving && !returning;
            if(driving)
            {
                game.Notify();
                game.HUD.Toast(returning?"Truck back in the field":"Parked at the barn    G Exit    Hold B to return");
                return;
            }
            _controller.enabled = false;
            transform.SetPositionAndRotation(returning ? _rowPosition : game.World.SupplyDoor + new Vector3(0,.12f,5.4f),
                returning ? _rowRotation : Quaternion.Euler(0,180,0));
            _controller.enabled = true;
            _verticalVelocity = 0;
            _pitch = returning ? _rowPitch : -3;
            View.localRotation = Quaternion.Euler(_pitch,0,0);
            _cutPending = false;
            _harvestAnimation = 0;
            game.Notify();
            game.HUD.Toast(returning ? "Back in the field" : "Shop inside the barn    Hold B to return");
        }

        public static FirstPersonFarmer Create(Vector3 position)
        {
            GameObject root = new("First Person Farmer"); root.transform.position = position;
            var controller = root.AddComponent<CharacterController>(); controller.height = 1.8f; controller.radius = .38f; controller.center = new Vector3(0,.9f,0);
            var farmer = root.AddComponent<FirstPersonFarmer>();
            GameObject view = new("Player Camera"); view.tag = "MainCamera"; view.transform.SetParent(root.transform); view.transform.localPosition = new Vector3(0,1.62f,0);
            Camera camera = view.AddComponent<Camera>(); camera.fieldOfView = 72f; camera.nearClipPlane = .05f; camera.farClipPlane = 910f; camera.allowHDR = true; camera.backgroundColor = Palette.Sky;
            view.AddComponent<AudioListener>(); view.AddComponent<FarmPostProcess>(); farmer.View = view.transform; farmer._cameraHome = view.transform.localPosition;
            farmer.BuildHands();
            farmer.ConfigureViewModel(camera);
            return farmer;
        }

        internal void PlaceForTesting(Vector3 p,float yaw)
        {
            _controller.enabled=false;
            transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            _pitch=7;_verticalVelocity=0;
            View.localRotation=Quaternion.Euler(_pitch,0,0);
            _controller.enabled=true;
        }

        private void ConfigureViewModel(Camera world)
        {
            // Render held props after the world so nearby leaves cannot slice through them.
            int layer = LayerMask.NameToLayer("FirstPerson");
            if (layer < 0) return;
            foreach (Transform part in _handsRoot.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = layer;
            foreach (Renderer part in _handsRoot.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                part.receiveShadows = false;
            }
            world.cullingMask &= ~(1 << layer);
            var equipment = new GameObject("Equipment Camera").AddComponent<Camera>();
            _worldLens=world; _handLens=equipment;
            equipment.transform.SetParent(View, false);
            equipment.depth = world.depth + 1;
            equipment.clearFlags = CameraClearFlags.Depth;
            equipment.cullingMask = 1 << layer;
            equipment.fieldOfView = 72;
            equipment.nearClipPlane = .025f;
            equipment.farClipPlane = 3f;
            equipment.useOcclusionCulling = false;
            equipment.allowHDR = false;
        }

        private void Awake() { _controller = GetComponent<CharacterController>(); }

        bool _opening;
        float _openingClock;

        public void ShowOpening(bool show)
        {
            _opening=show;
            _openingClock=0;
            _handsRoot.gameObject.SetActive(!show);
            View.GetComponent<Camera>().fieldOfView=show?58:72;
            if(show) FrameOpening();
            else
            {
                View.localPosition=_cameraHome;
                View.localRotation=Quaternion.identity;
            }
        }

        internal void ProductTint(int grade)
        {
            var tone=StrainLot.Color(grade);
            foreach(var mat in new[]{_dabResin,_jointPaperMaterial,_violetGlass,_seaGlass,_feedGlass})
                mat.SetColor("_StrainInk",tone);
            _roll.Tint(tone);
            var bowl=new MaterialPropertyBlock();
            bowl.SetColor("_StrainInk",tone);
            _bowlTip.GetComponent<Renderer>().SetPropertyBlock(bowl);
        }
        internal void Wear(int look)
        {
            _denim.SetColor("_ClothColor",FarmerStyle.Shirt(look));
            _denim.SetFloat("_ShirtStyle",(look>>15)&7);
            _handPaint.SetColor("_SkinColor",FarmerStyle.Skin(look));
        }
        internal void ShowHands(bool show)=>_handsRoot.gameObject.SetActive(show);
        void FrameOpening()
        {
            float phase=_openingClock*.31f;
            // World-space framing is independent of the saved player location.
            View.position=new Vector3(-.674f+.036f*Mathf.Sin(phase),1.722f+.015f*Mathf.Sin(phase*.75f),-.932f+.044f*Mathf.Cos(phase));
            View.rotation=Quaternion.Euler(2.6f+.32f*Mathf.Sin(phase*.75f),-11.8f+.97f*Mathf.Sin(phase),0);
        }

        private void Update()
        {
            _saw?.TickMotor();
            if(_opening)
            {
                _openingClock+=Time.unscaledDeltaTime;
                FrameOpening();
                return;
            }
            GameManager game = GameManager.Instance;
            if (game == null || View == null || _controller == null || !game.Started || game.RaidActive || game.HUD == null || game.HUD.ShopOpen || Time.timeScale == 0f)
            {
                _travelHeld = 0;
                return;
            }
            if(game.AtRoller && game.World.Pickup?.Driving!=true)
            {
                if(Input.GetKeyDown(KeyCode.X))game.ServiceRoller(false);
                if(Input.GetKeyDown(KeyCode.Z))game.ServiceRoller(true);
            }
            if(Input.GetKeyDown(KeyCode.C)) game.CycleReserve();
            if(Input.GetKeyDown(KeyCode.V)) game.ToggleRoller();
            var truck=game.World.Pickup;
            bool driving=truck && truck.Driving;
            bool canTravel=driving
                ? (truck.AtHome?TruckReturn:game.Data.barnTickets>0)
                : (game.AtBarn?ReturnReady:game.Data.barnTickets>0);
            if(!Input.GetKey(KeyCode.B)){_travelHeld=0;_travelLatch=false;}
            else if(!canTravel || Input.GetKeyDown(KeyCode.G))_travelHeld=0;
            else if(!_travelLatch)
            {
                _travelHeld+=Time.deltaTime;
                if(TripProgress>=1)
                {
                    _travelLatch=true;
                    _travelHeld=0;
                    Travel(game);
                    return;
                }
            }
            if(truck && (truck.Driving || (Input.GetKeyDown(KeyCode.G) && truck.Near(transform.position))))
            {
                if(Input.GetKeyDown(KeyCode.G))
                {
                    if(truck.Toggle(game))
                    {
                        _handsRoot.gameObject.SetActive(!truck.Driving);
                        _cutPending=false;
                        _harvestAnimation=_rollAnimation=_smokeAnimation=_dabAnimation=_verticalVelocity=0;
                        _pitch=0;
                    }
                }
                else if(truck.Driving)
                {
                    if(Input.GetKeyDown(KeyCode.X))HarvestGarage.Take(game,0);
                    if(Input.GetKeyDown(KeyCode.E))truck.RequestCut(!truck.CutterOn);
                    truck.Drive(game,Input.GetAxisRaw("Vertical"),Input.GetAxisRaw("Horizontal"),
                        _travelHeld>0 || _travelLatch || Input.GetKey(KeyCode.Space),Input.GetAxisRaw("Mouse X"),Time.deltaTime,
                        Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
                }
                return;
            }
            float mouseX = Input.GetAxisRaw("Mouse X") * 2.2f;
            float mouseY = Input.GetAxisRaw("Mouse Y") * 2.2f;
            transform.Rotate(Vector3.up * mouseX); _pitch = Mathf.Clamp(_pitch - mouseY, -82f, 82f); View.localRotation = Quaternion.Euler(_pitch,0,0);

            Vector3 input = _travelHeld > 0 ? Vector3.zero : new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")); input = Vector3.ClampMagnitude(input,1f);
            if(Climb(input))return;
            float speed = (Input.GetKey(KeyCode.LeftShift) ? 8.5f : 5.3f) * game.WalkingRate;
            Vector3 move = transform.TransformDirection(input) * speed;
            Vertical(game.Data.jetpack,_controller.isGrounded,Input.GetKeyDown(KeyCode.Space),Input.GetKey(KeyCode.Space),Time.deltaTime);
            if(!_controller.isGrounded && game.Data.jetpack>=2)move*=1+.04f*game.Data.jetpack;
            move.y = _verticalVelocity; if((_controller.Move(move * Time.deltaTime)&CollisionFlags.Above)!=0)_verticalVelocity=0;

            float bob = input.sqrMagnitude > .1f && _controller.isGrounded ? Mathf.Sin(Time.time * (speed > 7f ? 14f : 9f)) * .025f : 0f;
            Vector3 shake = JuiceSystem.Instance != null ? JuiceSystem.Instance.ShakeOffset : Vector3.zero;
            View.localPosition = Vector3.Lerp(View.localPosition, _cameraHome + Vector3.up * bob + shake, Time.deltaTime * 18f);
            if (_handsRoot != null)
            {
                float sway = Mathf.Sin(Time.time * 2.7f) * .006f;
                _handsRoot.localPosition = Vector3.Lerp(_handsRoot.localPosition, new Vector3(mouseX * -.0012f, -bob * .55f + sway, 0), Time.deltaTime * 10f);
                _handsRoot.localRotation = Quaternion.Slerp(_handsRoot.localRotation, Quaternion.Euler(mouseY * .18f, mouseX * -.2f, input.x * -2.5f), Time.deltaTime * 10f);
                UpdateHandAnimation();
            }
            Camera camera = View.GetComponent<Camera>(); camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, game.Boosted ? 84f : (speed > 7f ? 77f : 72f), Time.deltaTime * 6f);

            _actionCooldown -= Time.deltaTime * game.WorkRate;
            if(BackMarket.Near(transform.position) && Input.GetKeyDown(KeyCode.F))
            {
                game.HUD.OpenMarket(game);
                return;
            }
            if(Input.GetKeyDown(KeyCode.F))
            {
                if(game.CanClearCarrots)game.ClearCarrots();
                else if(TestWorkshop.AtMirror(transform.position))game.HUD.VisitWardrobe();
                else if(game.HUD.FacingScroll(View))game.HUD.ReadScroll(game);
                else if(Farmhouse.NearCards(transform.position) || game.World.Roulette.Near(transform.position))game.HUD.OpenRoulette(game);
                else game.HUD.SetShop(true);
                return;
            }
            float scroll=Input.mouseScrollDelta.y;
            if(Mathf.Abs(scroll)>.01f)game.CycleSmokeTool(scroll<0?1:-1);
            if(Input.GetKeyDown(KeyCode.Alpha1))game.SelectSmokeTool(SmokeTool.Joint);
            if(Input.GetKeyDown(KeyCode.Alpha2))game.SelectSmokeTool(SmokeTool.Bong);
            if(Input.GetKeyDown(KeyCode.Alpha3))game.SelectSmokeTool(SmokeTool.Rig);
            if (_actionCooldown <= 0f && game.PortablePhase<0)
            {
                if(truck && game.Data.truck>0 && truck.Near(transform.position) && game.Data.Tank(0).bud>0 && Input.GetKey(KeyCode.E))
                {
                    if(Input.GetKeyDown(KeyCode.E))HarvestGarage.Take(game,0);
                }
                else if(game.DisplaySide==8 && Input.GetKey(KeyCode.E))
                {
                    if(Input.GetKeyDown(KeyCode.E))SiloFleet.Collect(game);
                }
                else if((game.AtPress && Input.GetKey(KeyCode.E)) || (game.Data.portablePress && Input.GetKey(KeyCode.Alpha4)))
                {
                    if(game.Press(!Input.GetKey(KeyCode.E)))_actionCooldown=BarnPress.Duration;
                    else _actionCooldown=.25f;
                }
                else if (Input.GetKey(KeyCode.E))
                {
                    BeginHarvest(game);
                }
                else if (Input.GetKey(KeyCode.R) && game.Data.joints+game.Data.goldenJoints>=game.JointCapacity)
                {
                    if(Input.GetKeyDown(KeyCode.R))
                    {
                        JuiceSystem.Instance.StorageFull(true);
                        game.HUD.Toast("Joint case full. Smoke some or upgrade storage.");
                    }
                }
                else if (Input.GetKey(KeyCode.R) && game.Roll()) _actionCooldown = _rollTotal;
                else if(Input.GetMouseButton(1) || Input.GetMouseButton(0))
                {
                    if(game.Smoke())_actionCooldown=game.SelectedSmokeTool==SmokeTool.PocketPress?BarnPress.Duration:game.SelectedSmokeTool==SmokeTool.Rig?_dabTotal:_smokeAnimationTotal;
                    else _actionCooldown=.18f;
                }
                else if (Input.GetKey(KeyCode.Q) && game.Dab()) _actionCooldown = _dabTotal;
                else if (Input.GetKeyDown(KeyCode.T) && game.UseTobacco()) _actionCooldown = _smokeAnimationTotal * game.WorkRate;
            }
        }

        private void BuildHands()
        {
            _handsRoot = new GameObject("Animated First Person Hands").transform;
            _handsRoot.SetParent(View); _handsRoot.localPosition = Vector3.zero; _handsRoot.localRotation = Quaternion.identity;
            Material sleeve = _denim = new Material(Resources.Load<Shader>("WorkShirt"))
            {
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/WorkDenim")
            };
            Material skin = _handPaint = new Material(Resources.Load<Shader>("FieldHands"));
            Material paper = new Material(Resources.Load<Shader>("RagPaper"))
                {mainTexture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper")};
            Material goldPaper = FarmWorld.Mat(Palette.Gold, .28f, ProceduralArt.PaintedTexture("Golden Rolling Paper", Color.Lerp(Color.white, Palette.Gold, .22f), Palette.Orange, 171));
            goldPaper.EnableKeyword("_EMISSION"); if (goldPaper.HasProperty("_EmissionColor")) goldPaper.SetColor("_EmissionColor", Palette.Gold * .28f);
            Material ember = _emberHeat = new Material(Resources.Load<Shader>("LiveCoal"));
            var flakes=Resources.Load<Texture2D>("Textures/Generated/Cinder");
            ember.mainTexture=flakes;
            paper.SetTexture("_Crust",flakes);
            ember.SetColor("_EmissionColor",new Color(.94f,.19f,.02f));
            Transform leftHand = BuildArm("Left Hand", new Vector3(-.57f, -.72f, .35f), new Vector3(15f, 20f, 9f), sleeve, skin);
            Transform rightHand = BuildArm("Right Hand", new Vector3(.57f, -.72f, .35f), new Vector3(17f, -20f, -8f), sleeve, skin);
            _leftArm = leftHand.parent; _rightArm = rightHand.parent;
            _leftArmHome = _leftArm.localPosition; _rightArmHome = _rightArm.localPosition;
            _leftArmHomeRotation = _leftArm.localRotation; _rightArmHomeRotation = _rightArm.localRotation;
            GameObject joint = new("Hand Rolled Joint", typeof(MeshFilter), typeof(MeshRenderer)); joint.transform.SetParent(rightHand);
            // +Y runs from the mouthpiece out to the coal. Keep the grip fixed as the paper recedes.
            joint.transform.localRotation = Quaternion.Euler(12f,0,-19f);
            joint.transform.localScale = new Vector3(1.35f, 1.55f, 1.35f);
            _joint = joint.transform;
            var wrapper=new GameObject("Rolled paper",typeof(MeshFilter),typeof(MeshRenderer));
            wrapper.transform.SetParent(_joint,false);
            _wrapper=wrapper.GetComponent<MeshFilter>();
            _wrapper.sharedMesh=ProceduralArt.JointMesh;
            _wrap=FarmWorld.PbrMat(new Color(.73f,.39f,.15f),"leaf_surface",0,.002f,new(2,3));
            _blunt=ProceduralArt.BuildLatheMesh("Leaf wrapped blunt",new Vector2[]{
                new(0,-.51f),new(.051f,-.508f),new(.056f,-.489f),new(.061f,-.329f),
                new(.065f,-.132f),new(.069f,.142f),new(.071f,.405f),new(.069f,.489f),new(0,.497f)},40);
            _jointRenderer = wrapper.GetComponent<MeshRenderer>();
            _jointRenderer.sharedMaterial = _jointPaperMaterial = paper;
            _goldJointMaterial = goldPaper;
            crust=new EmberCrust(_handsRoot);
            _ember = MeshProp(_joint, crust.Cap, "Glowing Tip", new(0,.497f,0),
                new(.124f,.068f,.124f), ember);
            burntWrap=new Material(ember);
            burntWrap.SetFloat("_Band",1);
            _char=PropPart(_joint, PrimitiveType.Cylinder, "Charred paper", new(0,.456f,0),
                new(.126f,.019f,.126f), burntWrap);
            // A continuous wrap with an open paper spiral and folded core at the lip.
            var fold=new FarmCraft();
            fold.Tube(80,t=>{
                float a=t*8.8f;
                float radius=.0244f-t*.0042f;
                return new Vector3(Mathf.Cos(a)*radius,-.073f-.001f*t,Mathf.Sin(a)*radius);
            },.00175f,Vector3.up,8);
            Vector2[] pleats={new(-.018f,-.004f),new(-.01f,.014f),new(0,-.016f),new(.01f,.014f),new(.018f,-.004f)};
            for(int k=1;k<pleats.Length;k++)
            {
                var from=pleats[k-1];var to=pleats[k];
                fold.Tube(2,t=>{
                    var xy=Vector2.Lerp(from,to,t);
                    return new Vector3(xy.x,-.073f,xy.y);
                },.00155f,Vector3.up,8);
            }
            _filter=MeshProp(_joint,fold.Bake("Folded paper spiral"),"Mouthpiece",new(0,-.444f,0),Vector3.one,
                FarmWorld.Mat(new Color(.97f,.913f,.759f),0,Resources.Load<Texture2D>("Textures/Generated/LedgerPaper")));
            _tipSmoke = new GameObject("Ember wisp").AddComponent<LineRenderer>();
            _tipSmoke.transform.SetParent(_handsRoot, false);
            _tipSmoke.useWorldSpace = false;
            _tipSmoke.sharedMaterial = new Material(Resources.Load<Shader>("SunsetVapour"));
            _tipSmoke.sharedMaterial.SetFloat("_Shape",2);
            _tipSmoke.textureMode=LineTextureMode.Stretch;
            _tipSmoke.positionCount = 44;
            _tipSmoke.startWidth = .014f;
            _tipSmoke.endWidth = .133f;
            _tipSmoke.endColor = new Color(.8f,.87f,1,0);
            _tipSmoke.enabled = false;
            _roll = new RollingSheet(_handsRoot, paper);
            BuildEquipmentProps();
        }

        internal bool Rolling => _rollAnimation > 0;
        internal bool DrawingGold => _smokeAnimation > 0 && !_usingBong && _usingGoldenJoint;

        // Negative means idle. Read the actual hand clocks, including upgrades and boosts.
        internal float HandPhase(int slot)
        {
            if (slot == 0 && Rolling) return 1 - _rollAnimation / _rollTotal;
            if (slot == 3 && _dabAnimation > 0) return 1 - _dabAnimation / _dabTotal;
            if (_smokeAnimation > 0 && !_tobaccoDraw && slot == (_usingBong ? 1 : 0))
                return 1 - _smokeAnimation / _smokeAnimationTotal;
            return -1;
        }

        public void PlayRollAnimation()
        {
            _rollAnimation = _rollTotal = GameManager.RollSeconds(GameManager.Instance.Data.rolling);
            _harvestAnimation = _smokeAnimation = _dabAnimation = 0f;
        }

        private void BeginHarvest(GameManager game)
        {
            // Resolve the crosshair now. Aiming elsewhere during the swing
            // must not move this cut onto a different plant.
            int gold=game.Data.goldenBud;
            bool full=game.Data.bud+gold>=game.HarvestCapacity;
            if(full && game.World.HasTarget(View,game.HandReach,game.Data.harvesting))
            {
                if(Input.GetKeyDown(KeyCode.E))
                {
                    JuiceSystem.Instance.StorageFull(false);
                    game.HUD.Toast("Harvest crate full. Roll some joints or upgrade storage.");
                }
                return;
            }
            _cutHit=!full && (!FarmCoop.Guest || game.World.HasTarget(View,game.HandReach,game.Data.harvesting))
                && game.HarvestNearest();
            _cutGold=game.Data.goldenBud>gold;
            _actionCooldown = GameManager.CutInterval(game.Data.harvesting,game.Data.clipperSpeed);
            // A single slow sweep can cover several independent harvest ticks.
            bool chainsaw=game.Data.harvesting>GameManager.ForkLimit;
            if(chainsaw && _harvestAnimation>0)return;
            PlayHarvestAnimation();
            _cutDuration = chainsaw?.8f:Mathf.Min(.38f,_actionCooldown/game.WorkRate);
            _cutPending = true;
        }

        public void PlayHarvestAnimation()
        {
            _cutPending = false;
            _harvestAnimation = 1f;
            _cutDuration = .38f;
            _rollAnimation = _smokeAnimation = _dabAnimation = 0f;
        }

        public void PlaySmokeAnimation(bool usingBong, bool goldenJoint, int power, bool tobacco=false)
        {
            _tobaccoDraw=tobacco;
            crust.Begin();
            _wrapper.sharedMesh=tobacco?_blunt:ProceduralArt.JointMesh;
            _filter.gameObject.SetActive(!tobacco);
            _char.gameObject.SetActive(tobacco||goldenJoint);
            _joint.localScale=tobacco?new Vector3(1.65f,1.32f,1.65f):new Vector3(1.35f,1.55f,1.35f);
            // Seat the paper across the space between the two distal finger pads.
            Vector3 pinch = tobacco ? new(-.255f,-.132f,.84f) : new(-.26f,-.132f,.72f);
            _joint.localPosition=pinch+_joint.localRotation*Vector3.up*(_joint.localScale.y*.348f);
            _ember.localScale=tobacco?new Vector3(.141f,.065f,.141f):new Vector3(.124f,.068f,.124f);
            _char.localScale=tobacco?new Vector3(.145f,.024f,.145f):new Vector3(.126f,.019f,.126f);
            var data=GameManager.Instance.Data;
            _smokeAnimationTotal=tobacco?1.52f:usingBong?GameManager.BongSeconds(data.BongTier):GameManager.JointSeconds(data.lungs);
            _drawPower=power;
            _exhaled=false;
            _plumeActive=false;
            _smokeAnimation = _smokeAnimationTotal;
            _harvestAnimation = _rollAnimation = _dabAnimation = 0f;
            _usingBong = usingBong;
            _usingGoldenJoint = goldenJoint;
        }

        public void PlayDabAnimation()
        {
            _dabAnimation = _dabTotal = GameManager.RigSeconds(GameManager.Instance.Data.RigTier);
            _drawPower = 10+GameManager.Instance.Data.RigTier*2;
            _exhaled=false;
            _plumeActive=false;
            _harvestAnimation = _rollAnimation = _smokeAnimation = 0f;
        }

        float carry;
        private void UpdateHandAnimation()
        {
            var gameState = GameManager.Instance;
            float clock=Time.deltaTime*gameState.WorkRate;
            float pressing=gameState.PortablePhase;
            bool holdingPress=pressing>=0 && gameState.Data.portablePress;
            _pocketPress.Root.gameObject.SetActive(holdingPress);
            if(holdingPress)_smokeAnimation=_rollAnimation=_dabAnimation=_harvestAnimation=0;
            int gear = gameState.Data.harvesting;
            bool saw=gear>GameManager.ForkLimit;
            Vector3 feet=transform.position;
            bool inRows=feet.z>=-1 && feet.z<FarmWorld.FieldDepth && Mathf.Abs(feet.x)<FarmWorld.FieldWidth*.5f && feet.y<2;
            bool free=!holdingPress && _rollAnimation<=0 && _smokeAnimation<=0 && _dabAnimation<=0 &&
                !(gameState.World.PressTable && gameState.World.PressTable.Busy);
            carry=free && !saw?Mathf.MoveTowards(carry,inRows?1:0,Time.deltaTime*3.8f):0;
            bool ready=carry>0 || _harvestAnimation>0;
            _shears.Root.gameObject.SetActive(ready && gear==0);
            _shears.Fork.gameObject.SetActive(ready && gear>0 && !saw);
            _saw.Root.gameObject.SetActive(_harvestAnimation>0 && saw);
            if (_harvestAnimation <= 0) _cutPending = false;
            _bongProp.localScale=Vector3.one*(gameState.Data.BongTier>5?.606f:.51f);
            _rigProp.localScale=Vector3.one*(gameState.Data.RigTier>4?.612f:.512f);
            _bongProp.gameObject.SetActive(_smokeAnimation > 0f && _usingBong);
            float grasp=0, support=0, pinch=0, guide=0, cradle=0, spread=0, folding=0;
            _rigProp.gameObject.SetActive(_dabAnimation > 0f);
            _roll.Root.gameObject.SetActive(_rollAnimation > 0f);
            _joint.gameObject.SetActive(_smokeAnimation > 0f && !_usingBong);
            _tipSmoke.enabled = _smokeAnimation > 0 || _dabAnimation > 0;
            if (_jointRenderer != null)
            {
                bool inventoryGold = GameManager.Instance != null && GameManager.Instance.Data.goldenJoints > 0;
                _jointRenderer.sharedMaterial = _tobaccoDraw?_wrap:(_smokeAnimation > 0f ? _usingGoldenJoint : inventoryGold) ? _goldJointMaterial : _jointPaperMaterial;
            }

            if(holdingPress)
            {
                float lift=ActionHold(pressing,.185f,.815f);
                _pocketPress.Animate(pressing);
                var press=_pocketPress.Root;
                float force=PocketPress.Travel(pressing);
                press.localPosition=Vector3.Lerp(new(-.19f,-.79f,.69f),new(-.036f,-.14f-.012f*force,.623f),lift);
                press.localRotation=Quaternion.Euler(-9+3*force,15,-4+3*force);
                // Keep both contact points in the animated tool's space during recoil.
                Brace(_handsRoot.InverseTransformPoint(press.TransformPoint(-.115f,-.304f,-.064f)),lift);
                var handle=_handsRoot.InverseTransformPoint(_pocketPress.Grip.position);
                ReachFor(handle+new Vector3(.054f,-.014f,-.063f),lift);
                grasp=.69f*lift;
                support=.27f*lift;
            }
            else if(gameState.World.PressTable && gameState.World.PressTable.Busy &&
                    _harvestAnimation<=0 && _rollAnimation<=0 && _smokeAnimation<=0 && _dabAnimation<=0 &&
                    _worldLens && _handLens)
            {
                var bench=gameState.World.PressTable;
                var point=_worldLens.WorldToViewportPoint(bench.Grip.position);
                var center=_worldLens.WorldToViewportPoint(bench.transform.position+Vector3.up*1.35f);
                float reach=ActionHold(bench.CyclePhase,.18f,.82f);
                reach*=Mathf.InverseLerp(.42f,.18f,Mathf.Abs(center.x-.5f))
                    *Mathf.InverseLerp(.63f,.37f,Mathf.Abs(center.y-.5f))
                    *Mathf.InverseLerp(2.25f,1.65f,gameState.PressDistance)
                    *Mathf.InverseLerp(.15f,.63f,point.z);
                point.z=Mathf.Clamp(point.z*.56f,.59f,1.12f);
                Vector3 grip=_handsRoot.InverseTransformPoint(_handLens.ViewportToWorldPoint(point));
                ReachFor(grip+new Vector3(.046f,-.014f,-.048f),reach);
                grasp=.79f*reach;
                _leftArm.localPosition=_leftArmHome;
                _leftArm.localRotation=_leftArmHomeRotation;
            }
            else if (ready)
            {
                _harvestAnimation = Mathf.Max(0f, _harvestAnimation - Time.deltaTime / _cutDuration);
                float p = 1f - _harvestAnimation;
                float lift = ActionHold(p, .17f, .67f);
                float grip = Mathf.SmoothStep(0,1,Mathf.Clamp01(lift*2f));
                float rest=Mathf.SmoothStep(0,1,carry)*(1-lift);
                grip=Mathf.Max(grip,Mathf.SmoothStep(0,1,carry));
                Vector3 palm = saw?_saw.Sweep(p,lift,gear-GameManager.ForkLimit):gear > 0 ? _shears.Sweep(p,lift,gear,rest) : _shears.Animate(p,lift,rest);
                Quaternion wrist = Quaternion.Euler(-18,-71,-53-10*_shears.Closure-9*rest);
                if(gear==0)palm+=rest*new Vector3(-.016f,-.012f,.016f);
                if(gear>0)
                {
                    // Grip the centre of the wrapped handle and roll the wrist through the sweep.
                    float progress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.61f,p));
                    wrist=Quaternion.Euler(-24,-64,38+24*progress*(1-rest));
                    if(saw)wrist=Quaternion.Euler(-17,-33,19);
                    palm-=wrist*new Vector3(0,-.051f,.073f);
                }
                _rightArm.localPosition = Vector3.Lerp(_rightArmHome, palm-wrist*Vector3.forward*.58f,grip);
                _rightArm.localRotation = Quaternion.Slerp(_rightArmHomeRotation,wrist,grip);
                grasp=gear>0?grip:grip*Mathf.Lerp(.31f+.17f*rest,.63f,_shears.Closure);
                Vector3 offHand=gear>0 ? new Vector3(-.04f,-.14f,-.03f) : new Vector3(.05f,.04f,-.05f);
                _leftArm.localPosition = Vector3.Lerp(_leftArm.localPosition, _leftArmHome + offHand * lift, Time.deltaTime * 24f);
                if(saw)
                {
                    support=grip;
                    Quaternion hold=Quaternion.Euler(-48,46,-49);
                    _leftArm.localRotation=Quaternion.Slerp(_leftArmHomeRotation,hold,grip);
                    _leftArm.localPosition=Vector3.Lerp(_leftArmHome,_saw.Front-hold*new Vector3(0,-.051f,.653f),grip);
                }
                if (_cutPending && p >= PruningShears.Contact)
                {
                    _cutPending = false;
                    if(saw)_saw.Rev(gear-GameManager.ForkLimit);
                    if(_cutHit)_shears.Snip(_cutGold,saw?_saw.Contact:(Vector3?)null,saw?_saw.CutSpan:Vector3.zero);
                }
            }
            else if (_dabAnimation > 0f)
            {
                _dabAnimation = Mathf.Max(0f, _dabAnimation - clock);
                float p = 1f - _dabAnimation / _dabTotal;
                Exhale(p,true);
                float lift = ActionHold(p, .17f, .82f);
                _rigProp.localPosition = Vector3.Lerp(new Vector3(.48f, -.76f, .86f), new Vector3(.118f, -.19f, .665f), lift);
                _rigProp.localRotation = Quaternion.Euler(Mathf.Lerp(8f, -9f, lift), -16f, -5f);
                if(gameState.Data.RigTier>4)_rigProp.localPosition+=new Vector3(0,-.01f,.054f)*lift;
                FollowBreath(_rigProp,p);
                float sizzle = Mathf.Sin(p * Mathf.PI * 18f) * lift;
                _violetGlass.SetFloat("_Draw",p);
                _feedGlass.SetFloat("_Draw",p);
                TiltLiquid(_rigProp, _orchid, _rigAir, _violetGlass, p, lift);
                float melt=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.41f,p));
                float spent=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.88f,p));
                float poolWidth=(.079f+.029f*melt)*(1-.92f*spent);
                _concentrate.localScale=new(poolWidth,(.043f-.024f*melt+.004f*sizzle)*(1-.9f*spent),poolWidth);
                _concentrate.localPosition=new(0,-.073f+.5f*_concentrate.localScale.y,0);
                _dabResin.SetFloat("_Heat",.17f+melt*(1-spent));
                float vapor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - .25f) / .28f)) * lift;
                _rigVapor.localScale = Vector3.one * (.46f + vapor*.48f + Mathf.Abs(sizzle)*.06f);
                _rigVapor.localPosition = new Vector3(0, .115f + vapor*.042f, 0);
                _rigCarbCap.localRotation = Quaternion.Euler(0, p * 540f, sizzle * 8f);
                _rigCarbCap.localPosition = Vector3.Lerp(new Vector3(-.489f, .915f, 0), new Vector3(-.489f, .777f, 0), vapor);
                for (int i=0; i<_returnBubbles.Length; i++)
                {
                    float t = Mathf.Repeat(p*1.8f + i*.197f, 1f);
                    _returnBubbles[i].localPosition = StudioGlass.OnReturn(t);
                    float diameter = (.014f + i*.002f)*vapor*Mathf.Sin(t*Mathf.PI);
                    _returnBubbles[i].localScale = Vector3.one * Mathf.Max(.0001f,diameter);
                }
                GripGlass(_rigProp, lift);
                Wisp(_rigBanger.TransformPoint(new(0,.084f,0)),lift*(1-vapor*.75f),.14f);
                cradle=lift; grasp=.22f*lift; support=.33f*lift;
            }
            else if (_rollAnimation > 0f)
            {
                _rollAnimation = Mathf.Max(0f, _rollAnimation - clock);
                float p = 1f - _rollAnimation / _rollTotal;
                float envelope = ActionHold(p, .12f, .86f);
                float work = Mathf.Sin(p * Mathf.PI * 8f) * envelope;
                float finish = Mathf.Exp(-Mathf.Pow((p - .78f)*14f, 2f));
                float wrap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .74f, p));
                float rise = finish * .038f;
                folding=envelope;
                pinch=.83f*envelope+.16f*work;
                guide=.83f*envelope-.16f*work;
                Brace(new Vector3(-.186f,-.249f+rise+work*.004f,.625f), envelope);
                ReachFor(new Vector3(.186f,-.249f+rise+work*.003f,.625f), envelope);
                _roll.Root.localPosition = new Vector3(0f, -.19f + rise + work*.005f - (1f-envelope)*.36f, .656f);
                _roll.Root.localRotation = Quaternion.Euler(-29f + work*13f + wrap*80f, work*5f, -work*4f);
                _roll.Bend(wrap, work, _jointRenderer.sharedMaterial);
            }
            else if (_smokeAnimation > 0f)
            {
                _smokeAnimation = Mathf.Max(0f, _smokeAnimation - clock);
                float p = 1f - _smokeAnimation / _smokeAnimationTotal;
                Exhale(p,false);
                float lift = ActionHold(p, .28f, .76f);
                // Relax the free hand as the paper rises, even on a rapid follow-up draw.
                _leftArm.localPosition = Vector3.Lerp(_leftArm.localPosition, _leftArmHome + new Vector3(.08f, -.04f, 0), Mathf.Max(lift,1-Mathf.Exp(-14f*Time.deltaTime)));
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation,_leftArmHomeRotation,lift);
                if (!_usingBong) {pinch=1f;spread=_tobaccoDraw?1f:.25f;}
                if (!_usingBong)
                {
                    float draw=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.60f,p));
                    float inhale=ActionHold(p,.48f,.55f);
                    var wrist=Quaternion.Euler(-23f+6*inhale,-50f+5*inhale,-8f-6*inhale);
                    var palm=new Vector3(.136f,-.147f,.53f)+new Vector3(-.023f,.025f,-.154f)*inhale;
                    _rightArm.localRotation=Quaternion.Slerp(_rightArmHomeRotation,wrist,lift);
                    _rightArm.localPosition=Vector3.Lerp(_rightArmHome,palm-wrist*Vector3.forward*.58f,lift);
                    float spent=.35f*draw;
                    _jointRenderer.transform.localScale=new(1,1-spent,1);
                    // Scale around the open end so the folded lip never separates.
                    float retreat=spent*(_tobaccoDraw?.51f:.52f);
                    _jointRenderer.transform.localPosition=Vector3.down*retreat;
                    _ember.localPosition=Vector3.up*(.491f*(1-spent)-retreat);
                    _char.localPosition=Vector3.up*(.456f*(1-spent)-retreat);
                }
                float emberPulse = (.45f+.55f*ActionHold(p,.32f,.51f)) * lift;
                _emberHeat.SetColor("_EmissionColor", (_usingGoldenJoint ? new Color(1,.53f,.02f) :
                    new Color(1,.24f,.019f))*(.25f+emberPulse*1.7f));
                if (!_usingBong)
                {
                    _jointPaperMaterial.SetFloat("_Heat",emberPulse);
                    if(_char.gameObject.activeSelf)burntWrap.SetColor("_EmissionColor",_emberHeat.GetColor("_EmissionColor"));
                    crust.Shed(_ember,p);
                    Wisp(_ember.TransformPoint(0,.41f,0),lift,.248f);
                }
                if (_usingBong)
                {
                    _bongProp.localPosition = Vector3.Lerp(new Vector3(.34f, -.78f, .86f), new Vector3(.076f, -.215f, .692f), lift);
                    _bongProp.localRotation = Quaternion.Euler(Mathf.Lerp(6f, -11f, lift), -8f, -6f);
                    if(gameState.Data.BongTier>5)_bongProp.localPosition+=new Vector3(0,-.016f,.086f)*lift;
                    FollowBreath(_bongProp,p);
                    GripGlass(_bongProp, lift);
                    Wisp(_bowlTip.position,lift,.17f);
                    cradle=lift; grasp=.38f*lift; support=.26f*lift;
                    _seaGlass.SetFloat("_Draw",p);
                    TiltLiquid(_bongProp, _lagoon, _beakerAir, _seaGlass, p, lift);
                }
            }
            else
            {
                _leftArm.localPosition = Vector3.Lerp(_leftArm.localPosition, _leftArmHome, Time.deltaTime * 14f);
                _rightArm.localPosition = Vector3.Lerp(_rightArm.localPosition, _rightArmHome, Time.deltaTime * 14f);
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, _leftArmHomeRotation, Time.deltaTime * 14f);
                _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, _rightArmHomeRotation, Time.deltaTime * 14f);

            }
            // Keep the local ember bounce on the view model. No world light follows the camera.
            float energy=0;
            Vector3 source=Vector3.zero;
            if(_smokeAnimation>0)
            {
                float age=1-_smokeAnimation/_smokeAnimationTotal;
                source=(_usingBong?_bowlTip:_ember).position;
                energy=ActionHold(age,.31f,.62f)*(.86f+.08f*Mathf.Sin(65*age)+.06f*Mathf.Sin(41*age));
            }
            else if(_dabAnimation>0)
            {
                source=_concentrate.position;
                energy=.76f*ActionHold(1-_dabAnimation/_dabTotal,.39f,.57f);
            }
            Vector4 bounce=source-View.position;
            bounce.w=energy;
            _handPaint.SetVector("_CoalBounce",bounce);
            _denim.SetVector("_CoalBounce",bounce);
            _rightHand.Pose(grasp,pinch,cradle,_usingBong && _smokeAnimation>0?cradle:0,spread,folding);
            _leftHand.Pose(support,guide,folding:folding);
        }

        void Wisp(Vector3 source, float weight, float height)
        {
            // Two world-space samples lag behind the hand. Limit their offset when
            // turning quickly so the ribbon cannot stretch across the whole screen.
            if(!_plumeActive || weight<.06f) _plumeMiddle=_plumeTail=source;
            _plumeActive=true;
            float dt=Time.deltaTime;
            _plumeMiddle=Vector3.Lerp(_plumeMiddle,source,1-Mathf.Exp(-dt*11));
            _plumeTail=Vector3.Lerp(_plumeTail,_plumeMiddle,1-Mathf.Exp(-dt*5));
            Vector3 Trail(Vector3 sample)
            {
                var offset=sample-source;
                offset.y*=.26f;
                return _handsRoot.InverseTransformVector(Vector3.ClampMagnitude(offset,height*.37f));
            }
            Vector3 tip=_handsRoot.InverseTransformPoint(source);
            Vector3 mid=Trail(_plumeMiddle),tail=Trail(_plumeTail);
            Vector3 rise=_handsRoot.InverseTransformDirection(Vector3.up);
            _tipSmoke.startColor=new Color(1f,.95f,.84f,weight*.97f);
            for(int i=0;i<_tipSmoke.positionCount;i++)
            {
                float t=i/(float)(_tipSmoke.positionCount-1);
                // Keep the centre line broad. Tight curls belong inside the ribbon,
                // where they cannot fold wide camera-facing segments over each other.
                float phase=t*3.2f-Time.time*2.2f;
                float drift=.076f*Mathf.Sin(phase)-.22f*t;
                var lag=2*(1-t)*mid+t*tail;
                var current=drift*Vector3.right+rise+Vector3.forward*Mathf.Cos(phase)*.039f;
                _tipSmoke.SetPosition(i,tip+(lag+current*height)*t);
            }
        }

        void Exhale(float progress,bool rig)
        {
            if (_exhaled || progress<.57f) return;
            _exhaled=true;
            JuiceSystem.Instance.Exhale(View,_drawPower,!rig && _usingGoldenJoint,rig || _usingBong,rig);
        }

        void Brace(Vector3 palm, float lift)
        {
            Quaternion angle = Quaternion.Euler(-32f,60f,-15f);
            _leftArm.localRotation = Quaternion.Slerp(_leftArmHomeRotation, angle, lift);
            _leftArm.localPosition = Vector3.Lerp(_leftArmHome, palm - angle * Vector3.forward * .58f, lift);
        }

        // Let the glass settle to the lips and ease away before lowering it.
        static void FollowBreath(Transform prop,float phase)
        {
            float draw=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.51f,phase));
            float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.84f,phase));
            float settle=draw*(1-release);
            prop.localPosition+=new Vector3(-.013f,.009f,-.037f)*settle;
            prop.localRotation*=Quaternion.Euler(-3.5f*settle,4*settle,1.3f*settle);
        }

        void GripGlass(Transform prop, float lift)
        {
            bool beaker=prop==_bongProp;
            // The glass tilts during the draw. Keep the fingers and supporting palm
            // locked to the neck or lower globe as it turns.
            Quaternion wrist=prop.localRotation*Quaternion.Euler(-22,beaker?-71:-72,85);
            Vector3 anchor=beaker ? new(.052f,.188f,-.121f) : new Vector3(.084f,.05f,-.158f);
            Vector3 palm=prop.localPosition+prop.localRotation*anchor;
            Vector3 basePoint=prop.localPosition+prop.localRotation*new Vector3(-.079f,beaker?-.115f:-.098f,-.031f);
            Brace(basePoint,lift);
            float grip=Mathf.SmoothStep(0,1,Mathf.Clamp01(lift*2.6f));
            Vector3 homePalm=_rightArmHome+_rightArmHomeRotation*Vector3.forward*.58f;
            _rightArm.localRotation=Quaternion.Slerp(_rightArmHomeRotation,wrist,grip);
            _rightArm.localPosition=Vector3.Lerp(homePalm,palm,grip)-_rightArm.localRotation*Vector3.forward*.58f;
        }

        void ReachFor(Vector3 palm, float lift)
        {
            Quaternion angle = Quaternion.Euler(-32f,-60f,15f);
            _rightArm.localRotation = Quaternion.Slerp(_rightArmHomeRotation, angle, lift);
            _rightArm.localPosition = Vector3.Lerp(_rightArmHome, palm - angle * Vector3.forward * .58f, lift);
        }

        private static void TiltLiquid(Transform vessel, Material liquid, Material air, Material shell, float phase, float lift)
        {
            Vector3 up = vessel.InverseTransformDirection(Vector3.up);
            float wobble = .065f * Mathf.Sin(phase*19f)*lift;
            Vector2 slope = new Vector2(-up.x, -up.z) / Mathf.Max(.4f,up.y);
            slope = Vector2.ClampMagnitude(slope + new Vector2(wobble,wobble*.45f), .32f);
            var tilt=new Vector4(slope.x,slope.y,phase,lift);
            liquid.SetVector(Slope,tilt);
            shell.SetVector(Slope,tilt);
            if(air)air.SetVector(Slope,tilt);
        }

        private static float ActionHold(float progress, float enterEnd, float exitStart)
        {
            float enter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / enterEnd));
            float exit = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - exitStart) / Mathf.Max(.001f, 1f - exitStart)));
            return enter * exit;
        }

        internal void StockWorkshop(Transform counter)
        {
            // Duplicate the assembled artwork only. Keep the held prop's animated
            // liquid materials and first-person rendering layer off the counter.
            void Display(Transform original, float x, float size, float foot)
            {
                var copy=Instantiate(original,counter,false);
                copy.localPosition=new(x,1.23f+foot*size,-.186f);
                copy.localRotation=Quaternion.identity;
                copy.localScale=Vector3.one*size;
                foreach(var child in copy.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer=counter.gameObject.layer;
                    if(child.name=="Internal feed" || child.name=="Quartz elbow" || child.name=="Quartz inlet" ||
                       child.name=="Clear beaker" || child.name=="Paired globes" || child.name=="Upper chamber")
                    {
                        var still=new MaterialPropertyBlock();
                        still.SetFloat("_Draw",0);
                        still.SetVector(Slope,Vector4.zero);
                        child.GetComponent<Renderer>().SetPropertyBlock(still);
                    }
                    if(child.name=="Moving water")
                    {
                        var renderer=child.GetComponent<Renderer>();
                        renderer.material.SetVector("_Slope",Vector4.zero);
                    }
                    if(child.name.Contains("Bubble") || child.name.Contains("bubble") || child.name=="Swirling vapor" || child.name=="Inhale stream")
                        child.gameObject.SetActive(false);
                }
                copy.gameObject.SetActive(true);
                var body=copy.gameObject.AddComponent<CapsuleCollider>();
                body.center=new(0,.25f,0);body.height=.67f;body.radius=.139f;
            }
            Display(_bongProp,-2.28f,1.52f,.092f);
            Display(_bongProp,-.82f,2.02f,.092f);
            Display(_rigProp,.81f,1.48f,.093f);
            Display(_rigProp,2.25f,1.97f,.093f);
        }

        private void BuildEquipmentProps()
        {
            Material glass = TransparentPropMaterial(new Color(.74f,.94f,.96f), .14f, .55f);
            Material amethyst = TransparentPropMaterial(new Color(.81f,.79f,.99f), .16f, .55f);
            _seaGlass=new Material(glass);
            _violetGlass=new Material(amethyst);
            _feedGlass=new Material(amethyst){renderQueue=3005};
            _feedGlass.SetFloat("_Style",3);
            _seaGlass.SetFloat("_Style",1);
            _violetGlass.SetFloat("_Style",2);
            // Draw the foot and diffuser before water, then the bubbles and finally the wall.
            _seaGlass.renderQueue=_violetGlass.renderQueue=3010;
            Material frost = TransparentPropMaterial(new Color(.76f,.83f,.81f),.65f,.1f);
            Material plum = FarmWorld.Mat(new Color(.32f,.105f,.37f),.31f);
            Material gilt = FarmWorld.Mat(new Color(1f,.61f,.16f),.42f);
            Material Liquid(Transform parent, Color color, float size)
            {
                var liquid = TransparentPropMaterial(color,.79f,.18f);
                liquid.renderQueue = 3001;
                liquid.SetTexture("_Caustics",Resources.Load<Texture2D>("Textures/Generated/PoolLight"));
                if (liquid.HasProperty("_Liquid")) liquid.SetFloat("_Liquid",1f);
                MeshProp(parent, parent == _rigProp ? StudioGlass.Reservoir : StudioGlass.Liquid, "Moving water", Vector3.zero, Vector3.one*size, liquid);
                return liquid;
            }
            void Rim(Transform parent, float y, float r, Material finish, float x=0, float thickness=1)
            {
                MeshProp(parent, StudioGlass.Rim,"Rolled trim",new Vector3(x,y,0),new Vector3(r,r*thickness,r),finish);
            }
            _dabResin=AmberFinish.Create(.18f);
            _dabPool=AmberFinish.Pool();

            _pocketPress=new PocketPress(_handsRoot);
            _pocketPress.Root.localScale=Vector3.one*.382f;
            _pocketPress.Root.gameObject.SetActive(false);
            _shears = new PruningShears(_handsRoot);
            _saw=new ChainSaw(_handsRoot);

            _bongProp = new GameObject("Animated Bong").transform; _bongProp.SetParent(_handsRoot); _bongProp.localPosition = new Vector3(.34f, -.78f, .86f);
            MeshProp(_bongProp, StudioGlass.Beaker, "Clear beaker", Vector3.zero, Vector3.one, _seaGlass);
            Rim(_bongProp,-.068f,.204f,glass,0,.34f);
            Rim(_bongProp,.895f,.082f,gilt,0,.16f);
            Rim(_bongProp,.848f,.082f,gilt,0,.16f);
            for(int i=0;i<3;i++)
            {
                var pinch = PropPart(_bongProp,PrimitiveType.Sphere,"Ice pinch",Vector3.zero,new(.062f,.059f,.088f),glass);
                pinch.localRotation = Quaternion.Euler(0,i*120,0);
                pinch.localPosition = new Vector3(0,.362f,0)+pinch.localRotation*Vector3.forward*.036f;
            }
            var socket = MeshProp(_bongProp,StudioGlass.Stem,"Diagonal downstem",new(-.12f,.173f,0),Vector3.one,glass);
            socket.localRotation=Quaternion.Euler(0,0,48);
            MeshProp(socket,StudioGlass.Sleeve,"Frosted collar",new(0,.089f,0),Vector3.one*.86f,frost);
            for(int i=0;i<3;i++) Rim(socket,-.238f+.014f*i,.025f,glass,0,.54f);
            MeshProp(socket,StudioGlass.Cup,"Flared slide",new(0,.176f,0),Vector3.one*.59f,glass);
            Rim(socket,.208f,.047f,glass,0,.58f);
            MeshProp(socket,StudioGlass.Stem,"Pull tab",new(.04f,.157f,0),Vector3.one*.295f,glass).localRotation=Quaternion.Euler(0,0,106);
            _bowlTip=PropPart(socket,PrimitiveType.Sphere,"Bowl ember",new(0,.187f,0),new(.054f,.016f,.054f),_emberHeat);
            _lagoon = Liquid(_bongProp,new Color(.15f,.67f,.74f),1);
            Material Stream(Transform parent,Material water,Vector3 outlet)
            {
                if(!water.HasProperty("_Outlet"))return null;
                var air=new Material(water){name="Bubble highlights",renderQueue=3002};
                air.SetFloat("_Liquid",2);
                air.SetVector("_Outlet",outlet);
                water.SetVector("_Outlet",outlet);
                MeshProp(parent,StudioGlass.Bubbles,"Inhale stream",Vector3.zero,Vector3.one,air);
                return air;
            }
            _beakerAir=Stream(_bongProp,_lagoon,socket.localPosition+socket.localRotation*Vector3.down*.26f);
            _loopAir=TransparentPropMaterial(Palette.Cream,.82f,.05f);
            _loopAir.renderQueue=3011;
            _loopAir.SetFloat("_Liquid",3);
            _bongProp.localScale = Vector3.one * .51f;
            _bongProp.gameObject.SetActive(false);


            _rigProp = new GameObject("Animated Dab Rig").transform; _rigProp.SetParent(_handsRoot); _rigProp.localPosition = new Vector3(.48f, -.76f, .86f);
            MeshProp(_rigProp,StudioGlass.Rig,"Paired globes",Vector3.zero,Vector3.one,_violetGlass);
            MeshProp(_rigProp,StudioGlass.Funnel,"Upper chamber",Vector3.zero,Vector3.one,_violetGlass);
            MeshProp(_rigProp,StudioGlass.Mouth,"Curved mouthpiece",Vector3.zero,Vector3.one,glass);
            MeshProp(_rigProp,StudioGlass.Rim,"Rolled lip",new(.095f,.866f,-.068f),new(.069f,.091f,.069f),glass)
                .localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(.074f,.051f,-.043f));
            _frontLoop=new Material(amethyst){renderQueue=3012};
            MeshProp(_rigProp,StudioGlass.Return,"Front loop",Vector3.zero,Vector3.one,_frontLoop);
            MeshProp(_rigProp,StudioGlass.Return,"Back loop",Vector3.zero,Vector3.one,glass).localRotation=Quaternion.Euler(0,180,0);
            MeshProp(_rigProp,StudioGlass.Bypass,"Side bypass",Vector3.zero,Vector3.one,glass);
            for (int i=0; i<_returnBubbles.Length; i++)
                _returnBubbles[i] = PropPart(_rigProp,PrimitiveType.Sphere,"Return bubble",Vector3.zero,Vector3.one*.001f,_loopAir);
            MeshProp(_rigProp,StudioGlass.Inlet,"Quartz inlet",Vector3.zero,Vector3.one,_feedGlass);
            MeshProp(_rigProp,StudioGlass.Sleeve,"Ground joint",new(-.26f,.473f,0),new(1.06f,1.24f,1.06f),frost);
            MeshProp(_rigProp,StudioGlass.Bridge,"Quartz elbow",Vector3.zero,Vector3.one,_feedGlass);
            Rim(_rigProp,.411f,.04f,plum,-.26f,.62f);
            Rim(_rigProp,.405f,.04f,gilt,-.26f,.24f);
            Rim(_rigProp,.537f,.041f,plum,-.26f,.65f);
            Rim(_rigProp,.545f,.042f,gilt,-.26f,.32f);
            Rim(_rigProp,.756f,.075f,gilt,-.489f,.19f);
            Rim(_rigProp,.599f,.068f,amethyst,-.489f,.47f);
            MeshProp(_rigProp,StudioGlass.Foot,"Weighted base",new(0,-.054f,0),Vector3.one*.94f,amethyst);
            Rim(_rigProp,-.073f,.222f,glass,0,.38f);
            Rim(_rigProp,.202f,.146f,glass,0,.42f);
            Rim(_rigProp,.203f,.148f,gilt,0,.14f);
            Rim(_rigProp,.657f,.12f,gilt,0,.18f);
            _orchid = Liquid(_rigProp,new Color(.42f,.48f,.87f),1);
            MeshProp(_rigProp,StudioGlass.Diffuser,"Internal feed",Vector3.zero,Vector3.one,_feedGlass);
            Rim(_rigProp,.064f,.036f,amethyst,-.049f,.92f);
            Rim(_rigProp,.053f,.034f,gilt,-.049f,.39f);
            _rigAir=Stream(_rigProp,_orchid,new Vector3(-.049f,.053f,0));
            _rigBanger = MeshProp(_rigProp,StudioGlass.Bucket,"Quartz cup",new(-.489f,.68f,0),Vector3.one,glass);
            _concentrate=MeshProp(_rigBanger,_dabPool,"Amber concentrate",new(0,-.062f,0),new(.103f,.024f,.103f),_dabResin);
            var mist = TransparentPropMaterial(new Color(.85f,.78f,.92f),.26f,.02f);
            mist.renderQueue = 2985;
            _rigVapor = MeshProp(_rigProp,StudioGlass.Chamber,"Swirling vapor",Vector3.zero,Vector3.one,mist);
            _rigCarbCap = MeshProp(_rigProp,StudioGlass.Foot,"Enamel lid",new Vector3(-.489f,.777f,0),Vector3.one*.34f,plum);
            PropPart(_rigCarbCap,PrimitiveType.Sphere,"Brass knob",new Vector3(0,.071f,0),new Vector3(.14f,.17f,.14f),gilt);
            _rigProp.localScale = Vector3.one * .512f;
            _rigProp.gameObject.SetActive(false);
        }

        private static Material PalettePart(Color color) => FarmWorld.Mat(color, .22f);

        private static Transform PropPart(Transform parent, PrimitiveType type, string label, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type); part.name = label; part.transform.SetParent(parent, false);
            part.transform.localPosition = position; part.transform.localScale = scale; part.GetComponent<Renderer>().sharedMaterial = material; Destroy(part.GetComponent<Collider>());
            return part.transform;
        }

        private static Transform MeshProp(Transform parent, Mesh mesh, string label, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = new(label, typeof(MeshFilter), typeof(MeshRenderer)); part.transform.SetParent(parent, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh; part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static Material TransparentPropMaterial(Color color, float alpha, float metallic)
        {
            color.a = alpha;
            var glass = Resources.Load<Shader>("FieldGlass");
            if (glass && glass.isSupported)
                return new Material(glass) { name = "Sunset Glass", color = color };
            Material material = FarmWorld.Mat(color, metallic);
            material.name = "Transparent Equipment Glass";
            if (material.HasProperty("_Mode")) material.SetFloat("_Mode", 3f);
            if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON"); material.DisableKeyword("_ALPHABLEND_ON"); material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            return material;
        }

        private Transform BuildArm(string label, Vector3 position, Vector3 rotation, Material sleeve, Material skin)
        {
            GameObject arm = new(label); arm.transform.SetParent(_handsRoot);
            arm.transform.localPosition = position; arm.transform.localRotation = Quaternion.Euler(rotation);
            bool left = label.StartsWith("Left");
            var shirt=WorkShirt.Tailor(left);
            if(left) _leftSleeve=shirt;
            else _rightSleeve=shirt;
            MeshProp(arm.transform,shirt,"Gathered denim",Vector3.zero,Vector3.one,sleeve);
            GameObject hand = new("Articulated Rounded Hand", typeof(MeshFilter), typeof(MeshRenderer)); hand.transform.SetParent(arm.transform, false);
            hand.transform.localPosition = new Vector3(0, 0, .58f); hand.transform.localScale = new Vector3(.16f, .135f, .18f);
            var model = new FarmerHand(hand.transform,left,skin);
            if (left) _leftHand=model;
            else _rightHand=model;
            return hand.transform;
        }
    }
}
