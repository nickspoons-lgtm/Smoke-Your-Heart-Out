using UnityEngine;

namespace SmokeYourHeartOut
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonFarmer : MonoBehaviour
    {
        public Transform View { get; private set; }
        private CharacterController _controller;
        private float _pitch, _verticalVelocity, _actionCooldown;
        private Vector3 _cameraHome;
        private Transform _handsRoot;
        private RollingSheet _roll;
        private LineRenderer _tipSmoke;
        private Material _emberHeat, _lagoon, _orchid;
        private readonly Transform[] _returnBubbles = new Transform[5];
        private static readonly int Slope = Shader.PropertyToID("_Slope");
        private void OnDestroy()
        {
            _roll?.Dispose();
            _press?.Dispose();
            _shears?.Dispose();
            if (_tipSmoke != null) Destroy(_tipSmoke.sharedMaterial);
            if (_lagoon != null) Destroy(_lagoon);
            if (_orchid != null) Destroy(_orchid);
            if (_emberHeat != null) Destroy(_emberHeat);
        }

        private Transform _leftArm, _rightArm, _joint, _ember;
        private Transform _bongProp, _bongBubbleA, _bongBubbleB, _bongBubbleC;
        private Transform _rigProp, _rigBanger, _rigVapor, _rigCarbCap;
        private Vector3 _leftArmHome, _rightArmHome, _jointHomeScale, _emberHomeScale;
        private PressView _press;
        private readonly Transform[] _gripFingers = new Transform[4];
        private Transform _gripThumb;
        private bool _grippingTool;
        private Quaternion _leftArmHomeRotation, _rightArmHomeRotation;
        private float _harvestAnimation, _rollAnimation, _smokeAnimation, _smokeAnimationTotal, _pressAnimation, _dabAnimation;
        private bool _usingBong;
        private bool _usingGoldenJoint;
        private MeshRenderer _jointRenderer;
        private Material _jointPaperMaterial, _goldJointMaterial;
        private const float RollDuration = .82f;
        private const float SmokeDuration = 1.04f;
        private PruningShears _shears;
        private float _cutDuration = .38f;
        private bool _cutPending;
        private Vector3 _rowPosition = new(0,.12f,.45f);
        private Quaternion _rowRotation = Quaternion.identity;
        private float _rowPitch;
        private float _travelHeld;
        private bool _travelLatch;
        public float TripProgress => Mathf.Clamp01(_travelHeld / .85f);

        internal void Travel(GameManager game)
        {
            if (!game.Started || game.Paused || game.RaidActive) return;
            bool returning = game.AtBarn;
            if (!returning)
            {
                _rowPosition = transform.position;
                _rowRotation = transform.rotation;
                _rowPitch = _pitch;
            }
            _controller.enabled = false;
            transform.SetPositionAndRotation(returning ? _rowPosition : game.World.SupplyDoor + new Vector3(0,.12f,5.4f),
                returning ? _rowRotation : Quaternion.Euler(0,180,0));
            _controller.enabled = true;
            _verticalVelocity = 0;
            _pitch = returning ? _rowPitch : -10;
            View.localRotation = Quaternion.Euler(_pitch,0,0);
            _cutPending = false;
            _harvestAnimation = 0;
            game.HUD.Toast(returning ? "Back in the field" : "Farm Supply    TAB to shop    Hold B to return");
        }

        public static FirstPersonFarmer Create(Vector3 position)
        {
            GameObject root = new("First Person Farmer"); root.transform.position = position;
            var controller = root.AddComponent<CharacterController>(); controller.height = 1.8f; controller.radius = .38f; controller.center = new Vector3(0,.9f,0);
            var farmer = root.AddComponent<FirstPersonFarmer>();
            GameObject view = new("Player Camera"); view.tag = "MainCamera"; view.transform.SetParent(root.transform); view.transform.localPosition = new Vector3(0,1.62f,0);
            Camera camera = view.AddComponent<Camera>(); camera.fieldOfView = 72f; camera.nearClipPlane = .05f; camera.farClipPlane = 1400f; camera.allowHDR = true; camera.backgroundColor = Palette.Sky;
            view.AddComponent<AudioListener>(); view.AddComponent<FarmPostProcess>(); farmer.View = view.transform; farmer._cameraHome = view.transform.localPosition;
            farmer.BuildHands();
            farmer.ConfigureViewModel(camera);
            return farmer;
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

        public void ShowOpening(bool show)
        {
            _handsRoot.gameObject.SetActive(!show);
            View.localPosition = _cameraHome - (show ? Vector3.up*.6f : Vector3.zero);
            View.localRotation = show ? Quaternion.Euler(0,-9,0) : Quaternion.identity;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || View == null || _controller == null || !game.Started || game.RaidActive || game.HUD == null || game.HUD.ShopOpen || Time.timeScale == 0f)
            {
                _travelHeld = 0;
                return;
            }
            if (!Input.GetKey(KeyCode.B)) { _travelHeld = 0; _travelLatch = false; }
            else if (!_travelLatch)
            {
                _travelHeld += Time.deltaTime;
                if (TripProgress >= 1)
                {
                    _travelLatch = true;
                    _travelHeld = 0;
                    Travel(game);
                    return;
                }
            }

            float mouseX = Input.GetAxisRaw("Mouse X") * 2.2f;
            float mouseY = Input.GetAxisRaw("Mouse Y") * 2.2f;
            transform.Rotate(Vector3.up * mouseX); _pitch = Mathf.Clamp(_pitch - mouseY, -82f, 82f); View.localRotation = Quaternion.Euler(_pitch,0,0);

            Vector3 input = _travelHeld > 0 ? Vector3.zero : new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")); input = Vector3.ClampMagnitude(input,1f);
            float speed = (Input.GetKey(KeyCode.LeftShift) ? 8.5f : 5.3f) * (game.AdrenalineSeconds > 0 ? 1.65f : 1f);
            Vector3 move = transform.TransformDirection(input) * speed;
            if (_controller.isGrounded)
            {
                _verticalVelocity = Input.GetKeyDown(KeyCode.Space) ? 6.4f : -1f;
            }
            else _verticalVelocity += Physics.gravity.y * Time.deltaTime;
            move.y = _verticalVelocity; _controller.Move(move * Time.deltaTime);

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
            Camera camera = View.GetComponent<Camera>(); camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, game.AdrenalineSeconds > 0 ? 84f : (speed > 7f ? 77f : 72f), Time.deltaTime * 6f);

            _actionCooldown -= Time.deltaTime * (game.AdrenalineSeconds > 0 ? 1.5f : 1f);
            if (Input.GetKeyDown(KeyCode.Alpha1)) game.SelectSmokeTool(SmokeTool.Joint);
            if (Input.GetKeyDown(KeyCode.Alpha2)) game.SelectSmokeTool(SmokeTool.Bong);
            if (_actionCooldown <= 0f)
            {
                if (Input.GetKey(KeyCode.E) && game.Data.bud + game.Data.goldenBud < game.HarvestCapacity)
                {
                    BeginHarvest(game);
                }
                else if (Input.GetKeyDown(KeyCode.E)) game.HUD.Toast("Harvest crate full. Roll some joints or upgrade storage.");
                else if (Input.GetKey(KeyCode.R) && game.Roll()) _actionCooldown = Mathf.Max(.13f,.9f/(1+game.Data.rolling*.35f));
                else if (Input.GetMouseButton(0) && game.Smoke()) _actionCooldown = Mathf.Max(.16f,1.05f/(1+game.Data.lungs*.35f));
                else if (Input.GetKey(KeyCode.F) && game.Press()) _actionCooldown = .8f;
                else if (Input.GetKey(KeyCode.Q) && game.Dab()) _actionCooldown = .7f;
                else if (Input.GetKeyDown(KeyCode.T) && game.UseTobacco()) _actionCooldown = .3f;
            }
        }

        private void BuildHands()
        {
            _handsRoot = new GameObject("Animated First Person Hands").transform;
            _handsRoot.SetParent(View); _handsRoot.localPosition = Vector3.zero; _handsRoot.localRotation = Quaternion.identity;
            Material sleeve = FarmWorld.Mat(Color.white, 0f, ProceduralArt.PaintedTexture("Sleeve Cloth", new Color(.085f,.23f,.29f), new Color(.22f,.43f,.4f), 62));
            Material skin = FarmWorld.Mat(Palette.Skin, 0f, ProceduralArt.PaintedTexture("Hand Paint", Palette.Skin, Palette.Cream, 67));
            Material paper = FarmWorld.Mat(Palette.Cream, 0f, ProceduralArt.PaintedTexture("Rolling Paper", Palette.Cream, Palette.Gold, 71));
            Material goldPaper = FarmWorld.Mat(Palette.Gold, .28f, ProceduralArt.PaintedTexture("Golden Rolling Paper", Color.Lerp(Color.white, Palette.Gold, .22f), Palette.Orange, 171));
            goldPaper.EnableKeyword("_EMISSION"); if (goldPaper.HasProperty("_EmissionColor")) goldPaper.SetColor("_EmissionColor", Palette.Gold * .28f);
            Material ember = _emberHeat = FarmWorld.Mat(Palette.Orange, .1f);
            ember.EnableKeyword("_EMISSION");
            Transform leftHand = BuildArm("Left Hand", new Vector3(-.57f, -.56f, .82f), new Vector3(15f, 20f, 9f), sleeve, skin);
            Transform rightHand = BuildArm("Right Hand", new Vector3(.57f, -.55f, .8f), new Vector3(17f, -20f, -8f), sleeve, skin);
            _leftArm = leftHand.parent; _rightArm = rightHand.parent;
            _leftArmHome = _leftArm.localPosition; _rightArmHome = _rightArm.localPosition;
            _leftArmHomeRotation = _leftArm.localRotation; _rightArmHomeRotation = _rightArm.localRotation;
            GameObject joint = new("Hand Rolled Joint", typeof(MeshFilter), typeof(MeshRenderer)); joint.transform.SetParent(rightHand);
            joint.transform.localPosition = new Vector3(-.34f, .38f, .62f); joint.transform.localRotation = Quaternion.Euler(14f, 0, 64f); joint.transform.localScale = new Vector3(1.35f, 1.55f, 1.35f);
            joint.GetComponent<MeshFilter>().sharedMesh = ProceduralArt.JointMesh; joint.GetComponent<MeshRenderer>().sharedMaterial = paper;
            _jointRenderer = joint.GetComponent<MeshRenderer>(); _jointPaperMaterial = paper; _goldJointMaterial = goldPaper;
            _ember = PropPart(joint.transform, PrimitiveType.Sphere, "Glowing Tip", new(0,.49f,0), new(.064f,.055f,.064f), ember);
            _joint = joint.transform; _jointHomeScale = _joint.localScale; _emberHomeScale = _ember.localScale;
            PropPart(_joint, PrimitiveType.Cylinder, "Charred paper", new(0,.447f,0),
                new(.075f,.022f,.075f), FarmWorld.Mat(new Color(.21f,.105f,.07f)));
            PropPart(_joint, PrimitiveType.Cylinder, "Filter seam", new(0,-.3f,0),
                new(.076f,.012f,.076f), FarmWorld.Mat(new Color(.69f,.35f,.14f)));
            _tipSmoke = new GameObject("Ember wisp").AddComponent<LineRenderer>();
            _tipSmoke.transform.SetParent(_handsRoot, false);
            _tipSmoke.useWorldSpace = false;
            _tipSmoke.sharedMaterial = new Material(Resources.Load<Shader>("PaletteParticles"))
                { mainTexture = ProceduralArt.SoftParticleTexture };
            _tipSmoke.positionCount = 32;
            _tipSmoke.startWidth = .009f;
            _tipSmoke.endWidth = .054f;
            _tipSmoke.endColor = new Color(.8f,.87f,1,0);
            _tipSmoke.enabled = false;
            _roll = new RollingSheet(_handsRoot, paper);
            BuildEquipmentProps();
        }

        public void PlayRollAnimation()
        {
            _rollAnimation = RollDuration;
            _harvestAnimation = _smokeAnimation = _pressAnimation = _dabAnimation = 0f;
        }

        private void BeginHarvest(GameManager game)
        {
            _actionCooldown = Mathf.Max(.13f,.72f/(1+game.Data.harvesting*.35f));
            PlayHarvestAnimation();
            _cutDuration = Mathf.Min(.38f,_actionCooldown/(game.AdrenalineSeconds > 0 ? 1.5f : 1f));
            _cutPending = true;
        }

        public void PlayHarvestAnimation()
        {
            _cutPending = false;
            _harvestAnimation = 1f;
            _cutDuration = .38f;
            _rollAnimation = _smokeAnimation = _pressAnimation = _dabAnimation = 0f;
        }

        public void PlaySmokeAnimation(bool usingBong, bool goldenJoint, int power)
        {
            _smokeAnimationTotal = SmokeDuration + Mathf.Min(power, 4) * .055f;
            _smokeAnimation = _smokeAnimationTotal;
            _harvestAnimation = _rollAnimation = _pressAnimation = _dabAnimation = 0f;
            _usingBong = usingBong;
            _usingGoldenJoint = goldenJoint;
        }

        public void PlayPressAnimation()
        {
            _pressAnimation = .82f;
            _harvestAnimation = _rollAnimation = _smokeAnimation = _dabAnimation = 0f;
        }

        public void PlayDabAnimation()
        {
            _dabAnimation = .9f;
            _harvestAnimation = _rollAnimation = _smokeAnimation = _pressAnimation = 0f;
        }

        private void UpdateHandAnimation()
        {
            int gear = GameManager.Instance.Data.harvesting;
            _shears.Root.gameObject.SetActive(_harvestAnimation > 0f && gear == 0);
            _shears.Fork.gameObject.SetActive(_harvestAnimation > 0f && gear > 0);
            if (_harvestAnimation <= 0) _cutPending = false;
            _bongProp.gameObject.SetActive(_smokeAnimation > 0f && _usingBong);
            _press.Root.gameObject.SetActive(_pressAnimation > 0f);
            if (_grippingTool && _pressAnimation <= 0 && _harvestAnimation <= 0) CurlGrip(0);
            _rigProp.gameObject.SetActive(_dabAnimation > 0f);
            _roll.Root.gameObject.SetActive(_rollAnimation > 0f);
            _joint.gameObject.SetActive(_smokeAnimation > 0f && !_usingBong);
            _tipSmoke.enabled = _joint.gameObject.activeSelf;
            if (_jointRenderer != null)
            {
                bool inventoryGold = GameManager.Instance != null && GameManager.Instance.Data.goldenJoints > 0;
                _jointRenderer.sharedMaterial = (_smokeAnimation > 0f ? _usingGoldenJoint : inventoryGold) ? _goldJointMaterial : _jointPaperMaterial;
            }

            if (_harvestAnimation > 0f)
            {
                _harvestAnimation = Mathf.Max(0f, _harvestAnimation - Time.deltaTime / _cutDuration);
                float p = 1f - _harvestAnimation;
                float lift = ActionHold(p, .17f, .67f);
                float grip = Mathf.SmoothStep(0,1,Mathf.Clamp01(lift*2f));
                Vector3 palm = gear > 0 ? _shears.Sweep(p,lift,gear) : _shears.Animate(p,lift);
                Quaternion wrist = Quaternion.Euler(-22,-62,-48);
                _rightArm.localPosition = Vector3.Lerp(_rightArmHome, palm-wrist*Vector3.forward*.58f,grip);
                _rightArm.localRotation = Quaternion.Slerp(_rightArmHomeRotation,wrist,grip);
                CurlGrip(grip);
                _leftArm.localPosition = Vector3.Lerp(_leftArm.localPosition, _leftArmHome + new Vector3(.05f, .04f, -.05f) * lift, Time.deltaTime * 24f);
                if (_cutPending && p >= PruningShears.Contact)
                {
                    _cutPending = false;
                    var game = GameManager.Instance;
                    int gold = game.Data.goldenBud;
                    if (game.HarvestNearest()) _shears.Snip(game.Data.goldenBud > gold);
                    else _actionCooldown = .16f;
                }
            }
            else if (_pressAnimation > 0f)
            {
                _pressAnimation = Mathf.Max(0f, _pressAnimation - Time.deltaTime);
                float p = 1f - _pressAnimation / .82f;
                float envelope = ActionHold(p, .14f, .82f);
                float load = _press.Animate(p, envelope);
                float grip = Mathf.SmoothStep(0,1,Mathf.Clamp01(envelope*2.5f));
                CurlGrip(grip);
                Quaternion wrist = Quaternion.Euler(-28+load*4,-62+load*4,-68+load*33);
                Vector3 target = _handsRoot.InverseTransformPoint(_press.Grip.position) + new Vector3(.065f,-.033f,-.036f);
                _rightArm.localRotation = Quaternion.Slerp(_rightArmHomeRotation,wrist,grip);
                _rightArm.localPosition = Vector3.Lerp(_rightArmHome,target - wrist*Vector3.forward*.58f,grip);
                Brace(new Vector3(-.225f,-.29f,.69f), envelope);
            }
            else if (_dabAnimation > 0f)
            {
                _dabAnimation = Mathf.Max(0f, _dabAnimation - Time.deltaTime);
                float p = 1f - _dabAnimation / .9f;
                float lift = ActionHold(p, .17f, .82f);
                _rigProp.localPosition = Vector3.Lerp(new Vector3(.48f, -.76f, .86f), new Vector3(.118f, -.19f, .665f), lift);
                _rigProp.localRotation = Quaternion.Euler(Mathf.Lerp(8f, -9f, lift), -16f, -5f);
                float sizzle = Mathf.Sin(p * Mathf.PI * 18f) * lift;
                TiltLiquid(_rigProp, _orchid, p, lift);
                _rigBanger.localScale = Vector3.one * (1f + Mathf.Abs(sizzle)*.045f);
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
                _ember.localScale = _emberHomeScale * (1f + Mathf.Sin(p * Mathf.PI * 10f) * .16f * lift);
            }
            else if (_rollAnimation > 0f)
            {
                _rollAnimation = Mathf.Max(0f, _rollAnimation - Time.deltaTime);
                float p = 1f - _rollAnimation / RollDuration;
                float envelope = ActionHold(p, .12f, .86f);
                float work = Mathf.Sin(p * Mathf.PI * 8f) * envelope;
                float finish = Mathf.Exp(-Mathf.Pow((p - .78f)*14f, 2f));
                float wrap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .74f, p));
                float rise = finish * .038f;
                Brace(new Vector3(-.186f,-.255f+rise+work*.009f,.625f), envelope);
                ReachFor(new Vector3(.186f,-.255f+rise-work*.009f,.625f), envelope);
                _roll.Root.localPosition = new Vector3(0f, -.19f + rise + work*.005f - (1f-envelope)*.36f, .656f);
                _roll.Root.localRotation = Quaternion.Euler(-29f + work*13f + wrap*80f, work*5f, -work*4f);
                _roll.Bend(wrap, work, _jointRenderer.sharedMaterial);
            }
            else if (_smokeAnimation > 0f)
            {
                _smokeAnimation = Mathf.Max(0f, _smokeAnimation - Time.deltaTime);
                float p = 1f - _smokeAnimation / _smokeAnimationTotal;
                float lift = ActionHold(p, .28f, .76f);
                _leftArm.localPosition = Vector3.Lerp(_leftArm.localPosition, _leftArmHome + new Vector3(.08f, -.04f, 0), Time.deltaTime * 14f);
                if (!_usingBong) ReachFor(new Vector3(.15f,-.12f,.62f), lift);
                float emberPulse = 1f + Mathf.Sin(p * Mathf.PI * 12f) * .24f * lift;
                _ember.localScale = _emberHomeScale * emberPulse;
                if (!_usingBong)
                {
                    _emberHeat.SetColor("_EmissionColor", new Color(1f,.26f,.035f) * (lift*emberPulse*2f));
                    Vector3 tip = _handsRoot.InverseTransformPoint(_ember.position);
                    _tipSmoke.startColor = new Color(1f,.95f,.84f,lift*.9f);
                    for (int i=0; i<_tipSmoke.positionCount; i++)
                    {
                        float t = i / (float)(_tipSmoke.positionCount-1);
                        float phase = t*11f - Time.time*7f;
                        float drift = Mathf.Sin(phase)*.022f - .028f*t;
                        _tipSmoke.SetPosition(i, tip + new Vector3(drift, .21f*lift, Mathf.Cos(phase)*.018f)*t);
                    }
                }
                if (_usingBong)
                {
                    _bongProp.localPosition = Vector3.Lerp(new Vector3(.34f, -.78f, .86f), new Vector3(.076f, -.215f, .692f), lift);
                    _bongProp.localRotation = Quaternion.Euler(Mathf.Lerp(6f, -11f, lift), -8f, -6f);
                    GripGlass(_bongProp, lift);
                    TiltLiquid(_bongProp, _lagoon, p, lift);
                    AnimateBubble(_bongBubbleA, p * 3.2f, -.08f, lift);
                    AnimateBubble(_bongBubbleB, p * 3.9f + .31f, -.047f, lift);
                    AnimateBubble(_bongBubbleC, p * 4.6f + .64f, -.021f, lift);
                }
            }
            else
            {
                _leftArm.localPosition = Vector3.Lerp(_leftArm.localPosition, _leftArmHome, Time.deltaTime * 14f);
                _rightArm.localPosition = Vector3.Lerp(_rightArm.localPosition, _rightArmHome, Time.deltaTime * 14f);
                _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, _leftArmHomeRotation, Time.deltaTime * 14f);
                _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, _rightArmHomeRotation, Time.deltaTime * 14f);
                _joint.localScale = Vector3.Lerp(_joint.localScale, _jointHomeScale, Time.deltaTime * 14f);
                _ember.localScale = Vector3.Lerp(_ember.localScale, _emberHomeScale, Time.deltaTime * 14f);

            }
        }

        private void CurlGrip(float amount)
        {
            _grippingTool = amount > 0;
            for (int i=0; i<_gripFingers.Length; i++)
            {
                float spread = (i-1.5f)*.235f;
                var digit = _gripFingers[i];
                digit.localPosition = Vector3.Lerp(new(spread,-.02f,.58f),new(spread,-.155f,.439f),amount);
                digit.localRotation = Quaternion.Slerp(Quaternion.Euler(90+Mathf.Abs(spread)*5,0,spread*7),
                    Quaternion.Euler(142,0,0),amount);
            }
            _gripThumb.localPosition = Vector3.Lerp(new(-.39f,.25f,.39f),new(-.36f,.13f,.41f),amount);
            _gripThumb.localRotation = Quaternion.Slerp(Quaternion.Euler(64,-18,12),Quaternion.Euler(91,24,0),amount);
        }

        void Brace(Vector3 palm, float lift)
        {
            Quaternion angle = Quaternion.Euler(-32f,60f,-15f);
            _leftArm.localRotation = Quaternion.Slerp(_leftArmHomeRotation, angle, lift);
            _leftArm.localPosition = Vector3.Lerp(_leftArmHome, palm - angle * Vector3.forward * .58f, lift);
        }

        void GripGlass(Transform prop, float lift)
        {
            Quaternion wrist = Quaternion.Euler(-23f,-76f,-53f);
            Vector3 palm = prop.localPosition + new Vector3(.121f,.007f,-.092f);
            Vector3 basePoint = prop.localPosition + prop.localRotation * new Vector3(-.079f,-.115f,-.031f);
            Brace(basePoint, lift);
            CurlGrip(.56f*lift);
            float grip = Mathf.SmoothStep(0,1,Mathf.Clamp01(lift*2.6f));
            _rightArm.localRotation = Quaternion.Slerp(_rightArmHomeRotation,wrist,grip);
            _rightArm.localPosition = Vector3.Lerp(_rightArmHome,palm - wrist*Vector3.forward*.58f,grip);
        }

        void ReachFor(Vector3 palm, float lift)
        {
            Quaternion angle = Quaternion.Euler(-32f,-60f,15f);
            _rightArm.localRotation = Quaternion.Slerp(_rightArmHomeRotation, angle, lift);
            _rightArm.localPosition = Vector3.Lerp(_rightArmHome, palm - angle * Vector3.forward * .58f, lift);
        }

        private static void TiltLiquid(Transform vessel, Material liquid, float phase, float lift)
        {
            Vector3 up = vessel.InverseTransformDirection(Vector3.up);
            float wobble = .065f * Mathf.Sin(phase*19f)*lift;
            Vector2 slope = new Vector2(-up.x, -up.z) / Mathf.Max(.4f,up.y);
            slope = Vector2.ClampMagnitude(slope + new Vector2(wobble,wobble*.45f), .32f);
            liquid.SetVector(Slope, new Vector4(slope.x,slope.y,0,0));
        }

        private static void AnimateBubble(Transform bubble, float phase, float x, float strength)
        {
            float rise = Mathf.Repeat(phase, 1f);
            bubble.localPosition = new Vector3(x + Mathf.Sin(phase * 11f) * .012f, -.035f + rise * .151f, -.043f + Mathf.Cos(phase * 8f) * .025f);
            float size = (.029f + rise * .023f) * strength * Mathf.Clamp01((1-rise)*8);
            bubble.localScale = Vector3.one * Mathf.Max(.002f, size);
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
                    if(child.name=="Moving water")
                    {
                        var renderer=child.GetComponent<Renderer>();
                        renderer.material.SetVector("_Slope",Vector4.zero);
                    }
                    if(child.name.Contains("Bubble") || child.name.Contains("bubble") || child.name=="Swirling vapor")
                        child.gameObject.SetActive(false);
                }
                copy.gameObject.SetActive(true);
            }
            Display(_bongProp,-.26f,1.52f,.092f);
            Display(_rigProp,1.28f,1.48f,.093f);
        }

        private void BuildEquipmentProps()
        {
            Material glass = TransparentPropMaterial(new Color(.74f,.94f,.96f), .14f, .55f);
            Material amethyst = TransparentPropMaterial(new Color(.81f,.79f,.99f), .16f, .55f);
            Material frost = TransparentPropMaterial(new Color(.76f,.83f,.81f),.65f,.1f);
            Material plum = FarmWorld.Mat(new Color(.32f,.105f,.37f),.31f);
            Material gilt = FarmWorld.Mat(new Color(1f,.61f,.16f),.42f);
            Material Liquid(Transform parent, Color color, float size)
            {
                var liquid = TransparentPropMaterial(color,.79f,.18f);
                liquid.renderQueue = 2980;
                if (liquid.HasProperty("_Liquid")) liquid.SetFloat("_Liquid",1f);
                MeshProp(parent, parent == _rigProp ? StudioGlass.Reservoir : StudioGlass.Liquid, "Moving water", Vector3.zero, Vector3.one*size, liquid);
                return liquid;
            }
            void Rim(Transform parent, float y, float r, Material finish, float x=0, float thickness=1)
            {
                MeshProp(parent, StudioGlass.Rim,"Rolled trim",new Vector3(x,y,0),new Vector3(r,r*thickness,r),finish);
            }
            Material hot = FarmWorld.Mat(Palette.Orange, .16f);

            _shears = new PruningShears(_handsRoot);

            _bongProp = new GameObject("Animated Bong").transform; _bongProp.SetParent(_handsRoot); _bongProp.localPosition = new Vector3(.34f, -.78f, .86f);
            MeshProp(_bongProp, StudioGlass.Beaker, "Clear beaker", Vector3.zero, Vector3.one, glass);
            Rim(_bongProp,-.068f,.2f,glass,0,.34f);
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
            PropPart(socket,PrimitiveType.Sphere,"Bowl ember",new(0,.187f,0),new(.054f,.016f,.054f),hot);
            _lagoon = Liquid(_bongProp,new Color(.15f,.67f,.74f),1);
            Material bubble = TransparentPropMaterial(Palette.Cream, .82f, .05f);
            bubble.renderQueue = 2990;
            _bongBubbleA = PropPart(_bongProp, PrimitiveType.Sphere, "Bong Bubble A", Vector3.zero, Vector3.one * .02f, bubble);
            _bongBubbleB = PropPart(_bongProp, PrimitiveType.Sphere, "Bong Bubble B", Vector3.zero, Vector3.one * .02f, bubble);
            _bongBubbleC = PropPart(_bongProp, PrimitiveType.Sphere, "Bong Bubble C", Vector3.zero, Vector3.one * .02f, bubble);
            _bongProp.localScale = Vector3.one * .51f;
            _bongProp.gameObject.SetActive(false);

            _press = new PressView(_handsRoot);

            _rigProp = new GameObject("Animated Dab Rig").transform; _rigProp.SetParent(_handsRoot); _rigProp.localPosition = new Vector3(.48f, -.76f, .86f);
            MeshProp(_rigProp,StudioGlass.Rig,"Paired globes",Vector3.zero,Vector3.one,amethyst);
            MeshProp(_rigProp,StudioGlass.Funnel,"Upper chamber",Vector3.zero,Vector3.one,amethyst);
            MeshProp(_rigProp,StudioGlass.Mouth,"Curved mouthpiece",Vector3.zero,Vector3.one,glass);
            MeshProp(_rigProp,StudioGlass.Rim,"Rolled lip",new(.095f,.866f,-.068f),new(.069f,.091f,.069f),glass)
                .localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(.074f,.051f,-.043f));
            MeshProp(_rigProp,StudioGlass.Return,"Front loop",Vector3.zero,Vector3.one,glass);
            MeshProp(_rigProp,StudioGlass.Return,"Back loop",Vector3.zero,Vector3.one,glass).localRotation=Quaternion.Euler(0,180,0);
            MeshProp(_rigProp,StudioGlass.Bypass,"Side bypass",Vector3.zero,Vector3.one,glass);
            for (int i=0; i<_returnBubbles.Length; i++)
                _returnBubbles[i] = PropPart(_rigProp,PrimitiveType.Sphere,"Return bubble",Vector3.zero,Vector3.one*.001f,bubble);
            MeshProp(_rigProp,StudioGlass.Inlet,"Quartz inlet",Vector3.zero,Vector3.one,glass);
            MeshProp(_rigProp,StudioGlass.Sleeve,"Ground joint",new(-.26f,.473f,0),new(1.06f,1.24f,1.06f),frost);
            MeshProp(_rigProp,StudioGlass.Bridge,"Quartz elbow",Vector3.zero,Vector3.one,glass);
            MeshProp(_rigProp,StudioGlass.Foot,"Weighted base",new(0,-.054f,0),Vector3.one*.94f,amethyst);
            Rim(_rigProp,-.073f,.222f,glass,0,.38f);
            Rim(_rigProp,.202f,.146f,glass,0,.42f);
            _orchid = Liquid(_rigProp,new Color(.42f,.48f,.87f),1);
            _rigBanger = MeshProp(_rigProp,StudioGlass.Bucket,"Quartz cup",new(-.489f,.68f,0),Vector3.one,glass);
            PropPart(_rigBanger,PrimitiveType.Sphere,"Amber concentrate",new(0,-.062f,0),new(.103f,.024f,.103f),hot);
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

        static Mesh _palm;
        static Mesh PalmMesh
        {
            get
            {
                if (_palm != null) return _palm;
                _palm = ProceduralArt.BuildLatheMesh("Wrist to knuckles", new Vector2[]
                {
                    new(0,-.54f), new(.37f,-.52f), new(.4f,-.33f), new(.49f,-.08f),
                    new(.515f,.16f), new(.49f,.33f), new(.41f,.43f), new(.2f,.49f), new(0,.51f)
                }, 24);
                var points = _palm.vertices;
                for (int i=0; i<points.Length; i++)
                {
                    var v = points[i];
                    float flatten = Mathf.Lerp(.9f, .59f, v.y+.5f);
                    points[i] = new Vector3(v.x, -v.z*flatten, v.y);
                }
                _palm.vertices = points;
                _palm.RecalculateNormals();
                _palm.RecalculateBounds();
                return _palm;
            }
        }

        private Transform BuildArm(string label, Vector3 position, Vector3 rotation, Material sleeve, Material skin)
        {
            GameObject arm = new(label); arm.transform.SetParent(_handsRoot);
            arm.transform.localPosition = position; arm.transform.localRotation = Quaternion.Euler(rotation);
            GameObject forearm = new("Tailored Tapered Sleeve", typeof(MeshFilter), typeof(MeshRenderer)); forearm.transform.SetParent(arm.transform);
            forearm.transform.localPosition = new Vector3(0, 0, .2f); forearm.transform.localRotation = Quaternion.Euler(90f, 0, 0); forearm.transform.localScale = new Vector3(.92f, .95f, .92f);
            forearm.GetComponent<MeshFilter>().sharedMesh = ProceduralArt.SleeveMesh; forearm.GetComponent<MeshRenderer>().sharedMaterial = sleeve;
            var binding = FarmWorld.Mat(new Color(.085f,.21f,.24f));
            var stripe = FarmWorld.Mat(new Color(.94f,.57f,.19f));
            void Band(float z, float width, float radius, Material mat)
            {
                var part = PropPart(arm.transform, PrimitiveType.Cylinder, "Knit binding",
                    new Vector3(0,0,z), new Vector3(radius,width,radius), mat);
                part.localRotation = Quaternion.Euler(90f,0,0);
            }
            Band(.49f,.039f,.174f,binding);
            Band(.473f,.005f,.178f,stripe);
            Band(.487f,.002f,.178f,stripe);
            Band(.523f,.007f,.177f,sleeve);
            GameObject hand = new("Articulated Rounded Hand", typeof(MeshFilter), typeof(MeshRenderer)); hand.transform.SetParent(arm.transform, false);
            hand.transform.localPosition = new Vector3(0, 0, .58f); hand.transform.localScale = new Vector3(.16f, .135f, .18f);
            hand.GetComponent<MeshFilter>().sharedMesh = PalmMesh; hand.GetComponent<MeshRenderer>().sharedMaterial = skin;
            bool left = label.StartsWith("Left");
            for (int finger = 0; finger < 4; finger++)
            {
                float spread = (finger - 1.5f) * .235f;
                float length = .31f - Mathf.Abs(finger - 1.5f) * .05f;
                Transform digit = PropPart(hand.transform, PrimitiveType.Capsule, $"Finger {finger + 1}", new Vector3(spread, -.02f, .58f), new Vector3(.235f, length, .25f), skin);
                digit.localRotation = Quaternion.Euler(90f + Mathf.Abs(spread) * 5f, 0f, spread * (left ? -7f : 7f));
                if (!left) _gripFingers[finger] = digit;
            }
            float side = left ? 1f : -1f;
            var thumb = PropPart(hand.transform, PrimitiveType.Capsule, "Thumb",
                new Vector3(side*.39f,.25f,.39f), new Vector3(.32f,.33f,.3f), skin);
            thumb.localRotation = Quaternion.Euler(64f, side*18f, -side*12f);
            if (!left) _gripThumb = thumb;
            return hand.transform;
        }
    }
}
