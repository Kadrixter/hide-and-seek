using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The props of the garage break-in, built at runtime on the east gate: a brass padlock at hip height joining a tab on the
    /// left guide rail to a tab on the shutter's end slats (it rides up with the bar), the lock picker's tension wrench and rake, and the
    /// wooden plank (a rough 2 m beam) that leans on the driveway wall, props the shutter up and is kicked away.
    /// Gate space as in <see cref="ExitGate"/>.
    /// </summary>
    public sealed class BreakInProps
    {
        public Transform Lock, Shackle, Plank, Wrench, Pick;
        readonly ExitGate _g;
        readonly Transform _root;

        /// <summary>Padlock centre (gate space): hip height on the left guide rail, through a tab on the rail and one on the shutter's edge.</summary>
        public static readonly Vector3 LockPos = new(-3.42f, 0.95f, -0.32f);
        public static Vector3 Keyway => LockPos + new Vector3(0f, -0.006f, -0.0262f);
        /// <summary>The plank leaning on the driveway's wall on its side (+1 right, -1 left): its foot and its top.</summary>
        public readonly Vector3 LeanBase, LeanTop;
        readonly System.Collections.Generic.List<GameObject> _onBar = new();

        public BreakInProps(ExitGate g, Transform parent, float side)
        {
            _g = g;
            LeanBase = new Vector3(side * 3.38f, 0f, -1.45f);
            LeanTop = new Vector3(side * 3.74f, 1.97f, -1.38f);
            _root = CineKit.Node("BreakInProps", parent, Vector3.zero);
            _root.gameObject.layer = HideAndSeek.Map.LevelLighting.LayerOf(0);
            var steel = CineKit.Mat("BI_Steel", new Color(0.34f, 0.35f, 0.36f), 0.8f, 0.45f);
            var rusty = CineKit.Mat("BI_Rust", new Color(0.24f, 0.14f, 0.08f), 0.3f, 0.2f);
            var brass = CineKit.Mat("BI_Brass", new Color(0.72f, 0.55f, 0.24f), 0.85f, 0.62f);
            var chrome = CineKit.Mat("BI_Chrome", new Color(0.82f, 0.84f, 0.86f), 0.95f, 0.8f);
            var dark = CineKit.Mat("BI_Dark", new Color(0.03f, 0.03f, 0.03f), 0.2f, 0.3f);
            var wood = CineKit.Mat("BI_Wood", new Color(0.4f, 0.29f, 0.17f), 0f, 0.12f);
            var woodDark = CineKit.Mat("BI_WoodDark", new Color(0.22f, 0.15f, 0.09f), 0f, 0.1f);
            var paint = CineKit.Mat("BI_Paint", new Color(0.62f, 0.6f, 0.52f), 0f, 0.2f);

            // the rail's tab: an L of rusty plate welded to the front of the left guide rail, reaching under the lock
            var railTab = CineKit.Node("BI_RailTab", _root, Vector3.zero);
            railTab.SetPositionAndRotation(g.Local(new Vector3(-3.5f, 0.985f, -0.27f)), g.transform.rotation);
            CineKit.Box("Weld", railTab, new Vector3(0f, -0.02f, -0.003f), new Vector3(0.05f, 0.05f, 0.006f), rusty, 0.002f);
            CineKit.Box("Arm", railTab, new Vector3(0.05f, 0f, -0.006f), new Vector3(0.1f, 0.006f, 0.012f), rusty, 0.002f);
            CineKit.Box("Eye", railTab, new Vector3(0.08f, 0f, -0.04f), new Vector3(0.04f, 0.006f, 0.07f), steel, 0.002f);
            foreach (float y in new[] { -0.035f, -0.005f })
                CineKit.Cyl("Rivet", railTab, new Vector3(-0.012f, y, -0.007f), 0.009f, 0.004f, 2, steel);
            // the shutter's tab on its end slats (it rides up with the bar)
            var bar = g.BottomBar;
            if (bar != null)
            {
                float y = 1.0f - 0.045f;
                _onBar.Add(CineKit.Box("BI_TabB", bar, new Vector3(LockPos.x, y, -0.072f), new Vector3(0.05f, 0.006f, 0.12f), rusty, 0.002f).gameObject);
                _onBar.Add(CineKit.Box("BI_TabBracket", bar, new Vector3(LockPos.x, y - 0.03f, -0.017f), new Vector3(0.05f, 0.065f, 0.006f), rusty, 0.002f).gameObject);
                foreach (var go in _onBar) go.layer = _root.gameObject.layer;
            }

            // the padlock: a brass body with a keyway on its front face, the steel shackle through both tabs
            Lock = CineKit.Node("BI_Padlock", _root, Vector3.zero);
            // narrow face to the street (the keyway), the shackle through the holes of both tabs
            CineKit.Box("Body", Lock, Vector3.zero, new Vector3(0.022f, 0.042f, 0.05f), brass, 0.005f);
            CineKit.Box("Face", Lock, new Vector3(0f, -0.004f, -0.0252f), new Vector3(0.016f, 0.02f, 0.002f), chrome, 0.002f);
            CineKit.Box("Keyway", Lock, new Vector3(0f, -0.006f, -0.0262f), new Vector3(0.0025f, 0.012f, 0.002f), dark, 0.0005f);
            Shackle = CineKit.Node("Shackle", Lock, new Vector3(0f, 0.021f, 0f));
            foreach (float sz in new[] { -1f, 1f })
                CineKit.Cyl("Leg", Shackle, new Vector3(0f, 0.015f, sz * 0.015f), 0.008f, 0.03f, 1, chrome);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.PI * (k + 0.5f) / 5f;
                var seg = CineKit.Cyl("Arc", Shackle, new Vector3(0f, 0.03f + Mathf.Sin(a) * 0.015f, Mathf.Cos(a) * 0.015f), 0.008f, 0.011f, 1, chrome);
                seg.localRotation = Quaternion.Euler(-a * Mathf.Rad2Deg, 0f, 0f);
            }

            // the picks: an L-shaped tension wrench and a rake with a black grip (placed every frame at the keyway)
            Wrench = CineKit.Node("BI_Wrench", _root, Vector3.zero);
            CineKit.Box("Shaft", Wrench, new Vector3(0f, 0f, -0.035f), new Vector3(0.004f, 0.0015f, 0.07f), chrome, 0.0005f);
            CineKit.Box("Tip", Wrench, new Vector3(0f, 0.004f, 0f), new Vector3(0.004f, 0.008f, 0.0015f), chrome, 0.0005f);
            Pick = CineKit.Node("BI_Pick", _root, Vector3.zero);
            CineKit.Box("Shaft", Pick, new Vector3(0f, 0f, -0.04f), new Vector3(0.0012f, 0.003f, 0.08f), chrome, 0.0004f);
            CineKit.Box("Rake", Pick, new Vector3(0f, 0.0025f, 0.006f), new Vector3(0.0012f, 0.004f, 0.012f), chrome, 0.0004f);
            CineKit.Box("Grip", Pick, new Vector3(0f, 0f, -0.1f), new Vector3(0.006f, 0.008f, 0.05f), dark, 0.002f);
            // a size up, as the torn lever handle in the intro: thin steel would vanish under the blocky fists
            Wrench.localScale = Vector3.one * 1.7f;
            Pick.localScale = Vector3.one * 1.7f;
            ShowPicks(false);

            // the plank: a rough beam, pivot at its foot, +Y along it; old paint on one end, a dark knot or two
            Plank = CineKit.Node("BI_Plank", _root, Vector3.zero);
            CineKit.Box("Beam", Plank, new Vector3(0f, BreakInTimeline.PlankLen * 0.5f, 0f), new Vector3(0.09f, BreakInTimeline.PlankLen, 0.045f), wood, 0.006f);
            CineKit.Box("Paint", Plank, new Vector3(0f, 0.16f, 0f), new Vector3(0.092f, 0.3f, 0.047f), paint, 0.006f);
            CineKit.Box("Knot", Plank, new Vector3(0.02f, 1.1f, -0.0232f), new Vector3(0.022f, 0.03f, 0.002f), woodDark, 0.001f);
            CineKit.Box("Knot2", Plank, new Vector3(-0.025f, 1.62f, 0.0232f), new Vector3(0.016f, 0.022f, 0.002f), woodDark, 0.001f);
            CineKit.Box("Split", Plank, new Vector3(0f, 1.95f, 0.0232f), new Vector3(0.05f, 0.06f, 0.002f), woodDark, 0.001f);
            SetLayer(_root);
            SetLock(0f, false);
            SetPlank(_g.Local(LeanBase), _g.Local(LeanTop));
        }

        /// <summary>Removes the tabs added to the shutter's bar (the rest goes with the props' root).</summary>
        public void Dispose()
        {
            foreach (var go in _onBar) if (go != null) Object.Destroy(go);
            _onBar.Clear();
        }

        static void SetLayer(Transform t)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = t.gameObject.layer;
        }

        /// <summary>The padlock through the tabs (<paramref name="open"/> 0..1 = the shackle pops up).</summary>
        public void SetLock(float open, bool gone)
        {
            Lock.gameObject.SetActive(!gone);
            Lock.SetPositionAndRotation(_g.Local(LockPos), _g.transform.rotation);
            Shackle.localPosition = new Vector3(0f, 0.021f + 0.013f * open, 0f);
        }

        /// <summary>The padlock in a fist (world), the shackle open.</summary>
        public void HoldLock(Vector3 at, Quaternion rot)
        {
            Lock.gameObject.SetActive(true);
            Lock.SetPositionAndRotation(at, rot);
            Shackle.localPosition = new Vector3(0f, 0.034f, 0f);
        }

        public void ShowPicks(bool on)
        {
            Wrench.gameObject.SetActive(on);
            Pick.gameObject.SetActive(on);
        }

        /// <summary>The wrench in the bottom of the keyway (turned a little), the rake in it moving in and out.</summary>
        public void PlacePicks(float rake, float tension, out Vector3 wrenchGrip, out Vector3 pickGrip)
        {
            var gr = _g.transform.rotation;
            Vector3 key = _g.Local(Keyway);
            // both stick out of the keyway to the sides (the fists either side of the lock, the lock itself in view
            // between them): the wrench down and to the left, the rake out to the right
            Wrench.SetPositionAndRotation(key + gr * new Vector3(0f, -0.004f, 0f), gr * Quaternion.Euler(-38f, 48f + 6f * tension, 0f));
            Pick.SetPositionAndRotation(key + gr * new Vector3(0f, 0.002f, 0.004f * rake), gr * Quaternion.Euler(4f + 9f * Mathf.Sin(rake * 3f), -58f, 0f));
            wrenchGrip = Wrench.TransformPoint(new Vector3(0f, 0f, -0.068f));
            pickGrip = Pick.TransformPoint(new Vector3(0f, 0f, -0.11f));
        }

        /// <summary>The plank from its foot to its top (world points).</summary>
        public void SetPlank(Vector3 foot, Vector3 top)
        {
            Vector3 up = top - foot;
            if (up.sqrMagnitude < 1e-6f) return;
            Vector3 side = _g.LocalDir(Vector3.right);
            Vector3 fwd = Vector3.Cross(side, up.normalized);
            if (fwd.sqrMagnitude < 1e-4f) fwd = _g.LocalDir(Vector3.forward);
            Plank.SetPositionAndRotation(foot, Quaternion.LookRotation(fwd, up.normalized));
        }

        public Vector3 PlankPoint(float along) => Plank.TransformPoint(new Vector3(0f, along, 0f));
    }
}
