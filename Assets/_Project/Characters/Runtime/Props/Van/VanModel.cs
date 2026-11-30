using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The old eight-seat minibus of the round start (lobby, the drive to the map, parked by the gate): a faded red
    /// nineties long-nose van that has seen better days - rust on the sills, the arch lips and the door bottoms eaten
    /// through in places, a grey primer passenger door from the scrapyard, a cracked windscreen, a tail lamp patched
    /// with red tape, a mirror held on with duct tape, one hubcap missing, a sagging headliner, torn seat with the
    /// foam showing - but it still drives. Four rows of two seats (the blocky players are 0.9 m across the shoulders),
    /// front doors both sides, a sliding door on the right.
    /// <para>
    /// Built once from code (meshes shared, materials shared, the lamp glow per van); no colliders except what the
    /// caller adds. Driven through <see cref="VanRig"/> (doors, sliding door, wheels, steering, key, lamps, body sway).
    /// </para>
    /// </summary>
    public static partial class VanModel
    {
        // Material slots (sub-mesh index = slot).
        internal const int MPaint = 0, MGlass = 1, MTrim = 2, MUnder = 3, MChrome = 4, MLens = 5, MTail = 6, MAmber = 7, MGrey = 8,
            MPlate = 9, MTyre = 10, MSteel = 11, MHubcap = 12, MFabric = 13, MDash = 14, MFloor = 15, MHeadliner = 16, MPanel = 17,
            MFoam = 18, MRust = 19, MGauge = 20, MTape = 21, MRedTape = 22, MMirror = 23, MSeam = 24, MReflector = 25, MDark = 26,
            MInk = 27, MCarpet = 28, MAlloy = 29, MPolish = 30, MLug = 31, MWood = 32, MPaper = 33, MRed = 34, MCeramic = 35, MGreen = 36, Slots = 37;

        /// <summary>Seats: 0 driver, 1 front passenger, then rows 2..4 left / right.</summary>
        public const int SeatCount = 8;
        public const float SeatX = 0.44f, SeatTop = 0.66f - SeatDrop;
        static readonly float[] RowZ = { 0.82f, -0.25f, -1.12f, -1.98f };

        /// <summary>Seat pan point (centre of the cushion top under the pelvis) in car space; +Z forward.</summary>
        public static Vector3 SeatPoint(int seat)
        {
            int row = seat / 2;
            float x = seat % 2 == 0 ? -SeatX : SeatX;
            return new Vector3(x, SeatTop, RowZ[row]);
        }

        /// <summary>Hinge line of a front door (car space, closed): left = driver.</summary>
        public static Vector3 HingePoint(bool left) => new Vector3(left ? -0.985f : 0.985f, 0.8f, ZDoorF - 0.03f);

        /// <summary>Car-space key / ignition point and the steering wheel hub.</summary>
        public static readonly Vector3 WheelHub = new Vector3(-SeatX, 1.19f, 1.21f);
        public const float WheelRim = 0.195f;
        /// <summary>Tilt of the steering wheel plane from vertical (its top leans forward; the column runs forward and down).</summary>
        public const float WheelTilt = 38f;
        /// <summary>Ignition lock on the dash face right of the column; the key goes in along local +Z.</summary>
        public static readonly Vector3 KeyPoint = new Vector3(-SeatX + 0.13f, 1.09f, 1.315f);
        public static readonly Quaternion KeyRest = Quaternion.Euler(-10f, 0f, 0f);
        public static readonly Quaternion WheelRest = Quaternion.Euler(WheelTilt, 0f, 0f);
        public static readonly Vector3 ExhaustTipPoint = new Vector3(-0.55f, 0.27f, BumperR - 0.05f);

        public sealed class Parts
        {
            public Transform Root, Body, DoorFL, DoorFR, Slide, SteeringWheel, Key, ExhaustTip;
            /// <summary>FR, FL, RR, RL (spin about local X).</summary>
            public readonly Transform[] Wheels = new Transform[4];
            /// <summary>Front steering pivots (R, L).</summary>
            public readonly Transform[] Steer = new Transform[2];
            public readonly Transform[] Seats = new Transform[SeatCount];
            public Transform WiperL, WiperR, FoldSeat, CatPaw;
            public Material HeadGlow, TailGlow, BrakeGlow, DomeGlow, DashGlow;
            public Light Dome;
        }

        static Mesh _body, _doorFL, _doorFR, _slide, _wheelR, _wheelL, _wheelBareL, _steer, _key, _wiper, _catPaw;
        static Mesh _glowHead, _glowTail, _glowBrake, _glowDome, _glowDash;
        static Material[] _mats;
        static VanLoft _loft;

        /// <summary>Starts the slow parts (texture bake) early.</summary>
        public static void Prewarm() => VanAtlas.Prewarm();

        public static Parts Create(Transform parent, int layer)
        {
            EnsureMeshes();
            var p = new Parts();
            p.Root = Node("Van", parent, layer);
            p.Body = Node("VanBody", p.Root, layer);
            Renderer("Shell", p.Body, _body, layer);

            p.DoorFL = Node("DoorFL", p.Body, layer);
            p.DoorFL.localPosition = HingePoint(true);
            Renderer("Door", p.DoorFL, _doorFL, layer).localPosition = -HingePoint(true);
            p.DoorFR = Node("DoorFR", p.Body, layer);
            p.DoorFR.localPosition = HingePoint(false);
            Renderer("Door", p.DoorFR, _doorFR, layer).localPosition = -HingePoint(false);
            p.Slide = Node("SlideDoor", p.Body, layer);
            Renderer("Door", p.Slide, _slide, layer);

            for (int i = 0; i < 4; i++)
            {
                bool right = i % 2 == 0, front = i < 2;
                var pos = new Vector3(right ? TrackX : -TrackX, WheelR, front ? AxleF : AxleR);
                Transform mount = p.Root;
                if (front)
                {
                    var pivot = Node(right ? "SteerR" : "SteerL", p.Root, layer);
                    pivot.localPosition = pos;
                    p.Steer[i] = pivot;
                    mount = pivot;
                }
                // one hubcap lost long ago (rear left)
                var mesh = right ? _wheelR : i == 3 ? _wheelBareL : _wheelL;
                var w = Renderer("Wheel" + i, mount, mesh, layer);
                w.localPosition = front ? Vector3.zero : pos;
                p.Wheels[i] = w;
            }

            p.SteeringWheel = Node("SteeringWheel", p.Body, layer);
            p.SteeringWheel.localPosition = WheelHub;
            p.SteeringWheel.localRotation = WheelRest;
            Renderer("Rim", p.SteeringWheel, _steer, layer);
            p.Key = Node("Key", p.Body, layer);
            p.Key.localPosition = KeyPoint;
            p.Key.localRotation = KeyRest;
            Renderer("KeyMesh", p.Key, _key, layer);
            p.ExhaustTip = Node("ExhaustTip", p.Body, layer);
            p.ExhaustTip.localPosition = ExhaustTipPoint;

            p.WiperL = Node("WiperL", p.Body, layer);
            p.WiperL.localPosition = WiperPivot(true);
            Renderer("Arm", p.WiperL, _wiper, layer).localRotation = WiperRest;
            p.WiperR = Node("WiperR", p.Body, layer);
            p.WiperR.localPosition = WiperPivot(false);
            Renderer("Arm", p.WiperR, _wiper, layer).localRotation = WiperRest;

            p.CatPaw = Node("CatPaw", p.Body, layer);
            p.CatPaw.localPosition = CatAt + CatPawPivot;
            Renderer("Paw", p.CatPaw, _catPaw, layer).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            for (int s = 0; s < SeatCount; s++)
            {
                var t = Node("Seat" + s, p.Body, layer);
                t.localPosition = SeatPoint(s);
                p.Seats[s] = t;
            }

            p.HeadGlow = GlowMat("VanHeadGlow");
            p.TailGlow = GlowMat("VanTailGlow");
            p.BrakeGlow = GlowMat("VanBrakeGlow");
            p.DomeGlow = GlowMat("VanDomeGlow");
            p.DashGlow = GlowMat("VanDashGlow");
            GlowRenderer("HeadGlow", p.Body, _glowHead, p.HeadGlow, layer);
            GlowRenderer("TailGlow", p.Body, _glowTail, p.TailGlow, layer);
            GlowRenderer("BrakeGlow", p.Body, _glowBrake, p.BrakeGlow, layer);
            GlowRenderer("DomeGlow", p.Body, _glowDome, p.DomeGlow, layer);
            GlowRenderer("DashGlow", p.Body, _glowDash, p.DashGlow, layer);

            var dome = Node("DomeLight", p.Body, layer);
            dome.localPosition = new Vector3(0f, YRoof(-0.45f) - 0.14f, -0.45f);
            p.Dome = dome.gameObject.AddComponent<Light>();
            p.Dome.type = LightType.Point;
            p.Dome.range = 3.4f;
            p.Dome.color = new Color(1f, 0.82f, 0.55f);
            p.Dome.intensity = 0f;
            p.Dome.shadows = LightShadows.None;
            p.Dome.enabled = false;

            p.Root.gameObject.AddComponent<VanRig>().Init(p);
            return p;
        }

        // ================================================================ build

        static void EnsureMeshes()
        {
            if (_body != null) return;
            _loft = BuildLoft();
            var body = new VanMesh(Slots);
            var dfl = new VanMesh(Slots);
            var dfr = new VanMesh(Slots);
            var sl = new VanMesh(Slots);
            EmitShell(_loft, body, dfl, dfr, sl);   // VanModel.Body.cs
            AddExterior(_loft, body);               // VanModel.Exterior.cs
            AddLamps(body);                         // VanModel.Lamps.cs
            AddDoorDetails(_loft, dfl, dfr, sl);    // VanModel.Exterior.cs
            AddInterior(_loft, body);               // VanModel.Interior.cs
            AddCabinClutter(body);                  // VanModel.Cabin.cs
            _body = body.ToMesh("Van_Body");
            _doorFL = dfl.ToMesh("Van_DoorFL");
            _doorFR = dfr.ToMesh("Van_DoorFR");
            _slide = sl.ToMesh("Van_Slide");
            _wheelR = BuildWheel(1f, true);          // VanModel.Wheels.cs
            _wheelL = BuildWheel(-1f, true);
            _wheelBareL = BuildWheel(-1f, false);
            _steer = BuildSteeringWheel();           // VanModel.Interior.cs
            _key = BuildKey();
            _wiper = BuildWiper();                   // VanModel.Wheels.cs
            _catPaw = BuildCatPaw();                 // VanModel.Cabin.cs
            BuildGlows(_loft, out _glowHead, out _glowTail, out _glowBrake, out _glowDome, out _glowDash);
        }

        internal static Transform Node(string name, Transform parent, int layer)
        {
            var t = new GameObject(name).transform;
            t.gameObject.layer = layer;
            if (parent != null) t.SetParent(parent, false);
            return t;
        }

        static Transform Renderer(string name, Transform parent, Mesh mesh, int layer)
        {
            var t = Node(name, parent, layer);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials = Materials;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            return t;
        }

        static void GlowRenderer(string name, Transform parent, Mesh mesh, Material m, int layer)
        {
            var t = Node(name, parent, layer);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Material GlowMat(string name)
        {
            var sh = Shader.Find("Sprites/Default");
            var m = new Material(sh) { name = name, hideFlags = HideFlags.DontSave, color = Color.black };
            return m;
        }

        // ================================================================ materials

        internal static Material[] Materials
        {
            get
            {
                if (_mats != null && _mats[0] != null) return _mats;
                _mats = new Material[Slots];
                _mats[MPaint] = PaintMat();
                _mats[MGlass] = GlassMat();
                _mats[MTrim] = Mat("VanTrim", new Color(0.045f, 0.045f, 0.048f), 0.25f, 0f);
                _mats[MUnder] = Mat("VanUnder", new Color(0.05f, 0.04f, 0.035f), 0.08f, 0f);
                _mats[MChrome] = Mat("VanChrome", new Color(0.6f, 0.6f, 0.6f), 0.62f, 0.85f);
                _mats[MLens] = Mat("VanLens", new Color(0.8f, 0.82f, 0.84f), 0.9f, 0.4f);
                _mats[MTail] = Mat("VanTail", new Color(0.55f, 0.03f, 0.03f), 0.85f, 0.1f);
                _mats[MAmber] = Mat("VanAmber", new Color(0.85f, 0.42f, 0.05f), 0.85f, 0.1f);
                _mats[MGrey] = Mat("VanBumper", new Color(0.19f, 0.19f, 0.185f), 0.18f, 0f);
                _mats[MPlate] = Mat("VanPlate", Color.white, 0.35f, 0f, VanArt.Plate);
                _mats[MTyre] = Mat("VanTyre", new Color(0.05f, 0.05f, 0.052f), 0.15f, 0f);
                _mats[MSteel] = Mat("VanSteelRim", new Color(0.12f, 0.115f, 0.11f), 0.3f, 0.5f);
                _mats[MHubcap] = Mat("VanHubcap", new Color(0.55f, 0.56f, 0.57f), 0.5f, 0.6f);
                _mats[MFabric] = Mat("VanFabric", Color.white, 0.05f, 0f, VanArt.Fabric, 21f);
                _mats[MDash] = Mat("VanDash", new Color(0.085f, 0.085f, 0.09f), 0.28f, 0f);
                _mats[MFloor] = Mat("VanFloor", new Color(0.06f, 0.06f, 0.062f), 0.22f, 0f, VanArt.Ribs, 30f);
                _mats[MHeadliner] = Mat("VanHeadliner", new Color(0.52f, 0.5f, 0.46f), 0.05f, 0f, VanArt.Stains, 1f);
                _mats[MPanel] = Mat("VanPanel", new Color(0.3f, 0.3f, 0.31f), 0.22f, 0f);
                _mats[MFoam] = Mat("VanFoam", new Color(0.86f, 0.72f, 0.25f), 0.05f, 0f);
                _mats[MRust] = Mat("VanRust", new Color(0.36f, 0.15f, 0.06f), 0.1f, 0.2f);
                _mats[MGauge] = Mat("VanGauge", Color.white, 0.6f, 0f, VanArt.Gauges);
                _mats[MTape] = Mat("VanTape", new Color(0.55f, 0.56f, 0.57f), 0.45f, 0.1f);
                _mats[MRedTape] = Mat("VanRedTape", new Color(0.95f, 0.2f, 0.12f), 0.85f, 0f);
                _mats[MMirror] = Mat("VanMirrorGlass", new Color(0.55f, 0.6f, 0.65f), 0.95f, 1f);
                _mats[MSeam] = Mat("VanSeam", new Color(0.03f, 0.02f, 0.018f), 0.05f, 0f);
                _mats[MReflector] = Mat("VanReflector", new Color(0.75f, 0.75f, 0.73f), 0.8f, 0.9f);
                _mats[MDark] = Mat("VanDarkMetal", new Color(0.09f, 0.085f, 0.08f), 0.25f, 0.4f);
                _mats[MInk] = Mat("VanInk", new Color(0.02f, 0.02f, 0.025f), 0.2f, 0f);
                _mats[MCarpet] = Mat("VanCarpet", new Color(0.16f, 0.16f, 0.17f), 0.02f, 0f);
                _mats[MAlloy] = Mat("VanRimBronze", new Color(0.5f, 0.38f, 0.2f), 0.58f, 0.85f);
                _mats[MPolish] = Mat("VanRimLip", new Color(0.74f, 0.74f, 0.72f), 0.78f, 1f);
                _mats[MLug] = Mat("VanLugNut", new Color(0.62f, 0.04f, 0.03f), 0.65f, 0.7f);
                _mats[MWood] = Mat("VanWood", new Color(0.36f, 0.2f, 0.09f), 0.55f, 0f);
                _mats[MPaper] = Mat("VanPaper", new Color(0.8f, 0.78f, 0.72f), 0.08f, 0f);
                _mats[MRed] = Mat("VanRedPlastic", new Color(0.62f, 0.05f, 0.04f), 0.5f, 0f);
                _mats[MCeramic] = Mat("VanCeramic", new Color(0.92f, 0.9f, 0.86f), 0.82f, 0f);
                _mats[MGreen] = Mat("VanGreen", new Color(0.12f, 0.42f, 0.16f), 0.35f, 0f);
                return _mats;
            }
        }

        static Material Mat(string name, Color c, float gloss, float metal, Texture2D tex = null, float tile = 1f)
        {
            var sh = Shader.Find("Standard");
            var m = new Material(sh != null ? sh : Shader.Find("Diffuse")) { name = name + " (runtime)", color = c, hideFlags = HideFlags.DontSave };
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Glossiness", gloss);
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = new Vector2(tile, tile);
            }
            return m;
        }

        /// <summary>The paint atlas with its bump (rust pitting, blisters, dents, scratches) and gloss (rust and grime matte).</summary>
        static Material PaintMat()
        {
            var m = Mat("VanPaint", Color.white, 0.5f, 0f, VanAtlas.Paint);
            if (m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", VanAtlas.Normal);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", VanAtlas.Gloss);
                m.SetFloat("_GlossMapScale", 1f);
                m.EnableKeyword("_METALLICGLOSSMAP");
                // the same keyword set as the lobby asphalt, so the player build keeps this Standard variant
                m.EnableKeyword("_DETAIL_MULX2");
            }
            return m;
        }

        static Material GlassMat()
        {
            var sh = Shader.Find("Hns/Glass");
            if (sh == null) return Mat("VanGlassOpaque", new Color(0.08f, 0.1f, 0.1f), 0.9f, 0.3f);
            var m = new Material(sh) { name = "VanGlass (runtime)", hideFlags = HideFlags.DontSave };
            m.SetTexture("_MainTex", VanAtlas.Glass);
            m.SetColor("_Tint", new Color(0.3f, 0.36f, 0.34f, 0.06f));
            m.SetColor("_Edge", new Color(0.62f, 0.7f, 0.72f, 0.5f));
            m.SetFloat("_Streak", 0.32f);
            return m;
        }

        /// <summary>Wipers rest along the cowl (pivots under the windscreen, car space).</summary>
        static Vector3 WiperPivot(bool left) => new Vector3(left ? -0.55f : 0.15f, 1.16f, ZCowl + 0.03f);
        static readonly Quaternion WiperRest = Quaternion.identity;
    }
}
