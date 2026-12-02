using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Garage props (<see cref="LobbyLayout.Garage"/>): a pegboard with hand tools on the west wall (LobbyPegboard.cs) (in place of the moon
    /// painting), a stack of old tyres in the south-east corner (in place of the plant) and a blue oil drum in the
    /// north-east corner.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>Pegboard centre on the west wall (the wall sconces stand 0.7 m either side of it).</summary>
        public static Vector3 GaragePegboard => new(-LobbyLayout.HalfW, 1.55f, 0.1f);
        public static readonly Vector3 GarageTyres = new(7.42f, 0f, -5.42f);
        public static readonly Vector3 GarageDrum = new(7.5f, 0f, 5.42f);

        private static void BuildGarageProps(Transform root)
        {
            var g = new GameObject("GarageProps").transform;
            g.SetParent(root, false);
            Pegboard(g, GaragePegboard);
            TyreStack(g, GarageTyres);
            OilDrum(g, GarageDrum);
            GarageJerrycan(g, new Vector3(LobbyLayout.HalfW - 0.38f, 0f, 4.7f), -100f); // LobbyGarageBits.cs
        }

        /// <summary>Four worn tyres, slightly off-centre and tilted, one collider for the stack.</summary>
        private static void TyreStack(Transform parent, Vector3 pos)
        {
            var t = new GameObject("TyreStack").transform;
            t.SetParent(parent, false);
            var rubber = Mat("GarageTyre", new Color(0.09f, 0.09f, 0.09f), Tex("garage_tread", TexKind.Fabric), 0.12f, new Vector2(30f, 2f));
            var m = new ProcMesh();
            for (int i = 0; i < 4; i++)
            {
                var off = new Vector3((Hash01(i * 7 + 1) - 0.5f) * 0.07f, 0.11f + i * 0.205f, (Hash01(i * 13 + 2) - 0.5f) * 0.07f);
                var rot = Quaternion.Euler((Hash01(i * 3) - 0.5f) * 4f, Hash01(i * 5) * 90f, (Hash01(i * 11) - 0.5f) * 4f);
                // squared-off torus: tread + sidewalls via a lathe profile
                TyreWithTread(m, off, rot, 36);
            }
            var go = new GameObject("Tyres");
            go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(m.ToMesh("GarageTyresTread"), "GarageTyresTread");
            go.AddComponent<MeshRenderer>().sharedMaterial = rubber;
            var col = t.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.42f, 0f);
            col.height = 0.84f;
            col.radius = 0.34f;
            t.position = pos;
            t.gameObject.isStatic = true;
        }

        /// <summary>200 l steel drum (blue, rolling hoops, two bungs), oil running down from the top.</summary>
        private static void OilDrum(Transform parent, Vector3 pos)
        {
            var d = new GameObject("OilDrum").transform;
            d.SetParent(parent, false);
            var paint = Mat("GarageDrum", new Color(0.1f, 0.24f, 0.5f), Tex("garage_drum", TexKind.Concrete), 0.4f, new Vector2(2f, 1f), 0.4f);
            const float r = 0.29f, h = 0.88f;
            var prof = new System.Collections.Generic.List<Vector2> { new(0f, 0.005f), new(r - 0.02f, 0.005f), new(r - 0.01f, 0f), new(r, 0.02f) };
            foreach (float hy in new[] { 0.3f, 0.58f })
            {
                prof.Add(new Vector2(r, hy - 0.025f)); prof.Add(new Vector2(r + 0.012f, hy - 0.012f));
                prof.Add(new Vector2(r + 0.012f, hy + 0.012f)); prof.Add(new Vector2(r, hy + 0.025f));
            }
            prof.Add(new Vector2(r, h - 0.02f)); prof.Add(new Vector2(r - 0.008f, h)); prof.Add(new Vector2(r - 0.02f, h - 0.015f)); prof.Add(new Vector2(0f, h - 0.015f));
            var m = new ProcMesh();
            m.At(Vector3.zero).Lathe(prof.ToArray(), 40, 35f);
            var go = new GameObject("Drum");
            go.transform.SetParent(d, false);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(m.ToMesh("GarageDrum"), "GarageDrum");
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
            var steel = Mat("GarageSteel", new Color(0.3f, 0.31f, 0.33f), null, 0.45f, Vector2.one, 0.6f);
            foreach (var (bx, bz, bd) in new[] { (0.16f, 0.05f, 0.07f), (-0.17f, -0.04f, 0.045f) })
            {
                var b = Cyl("Bung", d, Vector3.zero, bd, 0.016f, steel);
                b.transform.localPosition = new Vector3(bx, h - 0.008f, bz);
            }
            // oil: a dark puddle on the lid and a run down the side
            var oil = Mat("GarageOil", new Color(0.03f, 0.025f, 0.02f), null, 0.85f, Vector2.one, 0.1f);
            var puddle = Cyl("OilOnLid", d, Vector3.zero, 0.2f, 0.002f, oil);
            puddle.transform.localPosition = new Vector3(0.05f, h - 0.012f, 0.06f);
            puddle.transform.localScale = new Vector3(0.22f, 0.001f, 0.15f);
            var run = LocalBox(d, "OilRun", new Vector3(0f, h - 0.25f, -r - 0.002f), new Vector3(0.05f, 0.42f, 0.003f), oil);
            run.isStatic = false;
            var floorOil = Cyl("OilOnFloor", d, Vector3.zero, 0.5f, 0.002f, oil);
            floorOil.transform.localPosition = new Vector3(-0.15f, 0.002f, -0.3f);
            floorOil.transform.localScale = new Vector3(0.55f, 0.001f, 0.32f);
            var col = d.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, h * 0.5f, 0f);
            col.height = h;
            col.radius = r + 0.01f;
            d.position = pos;
            d.rotation = Quaternion.Euler(0f, 200f, 0f);
            d.gameObject.isStatic = true;
        }
    }
}
