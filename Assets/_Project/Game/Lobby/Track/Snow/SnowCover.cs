using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// What is over the drift track's ground, seen from the sky (for the snow, <see cref="TrackSnow"/>): a 0.3 m grid over
    /// the pad holding the height of the topmost road deck / tunnel surface and the road's lateral offset there (the
    /// circuit deck chunks Road_* and the tunnel mesh are rasterised once on the CPU when the track is built). A point
    /// more than a little below that top is under a viaduct, a helix level or the tunnel roof: no snow falls or lies
    /// there. East of the gate (the passage and the garage) everything is indoors. The same grid goes to the shaders
    /// (RGHalf texture: R = top height, G = |lateral| of the road on top, 99 = no road) and answers C# queries
    /// (footsteps, wind, tests).
    /// </summary>
    public static class SnowCover
    {
        public const float Cell = 0.3f, NoTop = -100f, NoRoad = 99f;
        /// <summary>Below the top by more than this = covered.</summary>
        public const float Margin = 0.3f;
        /// <summary>Passage ceiling (+ a bit): under it, east of the gate plane, is indoors; further east everything.</summary>
        public static float IndoorX => DriftTrackLayout.PadEast;
        public const float IndoorY = 3.3f, WallThick = 0.45f;

        public static float MinX { get; private set; }
        public static float MinZ { get; private set; }
        public static int W { get; private set; }
        public static int H { get; private set; }
        public static Texture2D Tex { get; private set; }
        /// <summary>(minX, minZ, 1 / width m, 1 / depth m) for the shaders.</summary>
        public static Vector4 Rect => new(MinX, MinZ, 1f / (W * Cell), 1f / (H * Cell));
        public static Vector4 Indoor => new(IndoorX, IndoorY, IndoorX + WallThick, 0f);

        private static float[] _top, _lat;

        public static void Build(Transform track)
        {
            float t0 = Time.realtimeSinceStartup;
            MinX = DriftTrackLayout.PadWest - 10f;
            MinZ = DriftTrackLayout.PadSouth - 10f;
            W = Mathf.CeilToInt((DriftTrackLayout.PadLength + 20f) / Cell);
            H = Mathf.CeilToInt((DriftTrackLayout.PadDepth + 20f) / Cell);
            _top = new float[W * H];
            _lat = new float[W * H];
            for (int i = 0; i < _top.Length; i++) { _top[i] = NoTop; _lat[i] = NoRoad; }
            int tris = 0;
            foreach (var mf in track.GetComponentsInChildren<MeshFilter>(true))
            {
                bool road = mf.name.StartsWith("Road_");
                if (!road && mf.name != "Tunnel") continue;
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var m = mf.transform.localToWorldMatrix;
                var v = mesh.vertices;
                var uv = road ? mesh.uv : null;
                var t = mesh.triangles;
                for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    float la = NoRoad, lb = NoRoad, lc = NoRoad;
                    if (uv != null) { la = uv[t[i]].x * AsphaltMaps.TileMetres; lb = uv[t[i + 1]].x * AsphaltMaps.TileMetres; lc = uv[t[i + 2]].x * AsphaltMaps.TileMetres; }
                    Raster(v[t[i]], v[t[i + 1]], v[t[i + 2]], la, lb, lc, uv != null);
                    tris++;
                }
            }
            var px = new ushort[W * H * 2];
            for (int i = 0; i < _top.Length; i++)
            {
                px[i * 2] = Mathf.FloatToHalf(_top[i]);
                px[i * 2 + 1] = Mathf.FloatToHalf(_lat[i]);
            }
            if (Tex != null) Object.Destroy(Tex);
            Tex = new Texture2D(W, H, TextureFormat.RGHalf, false, true) { name = "SnowCover", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Tex.SetPixelData(px, 0);
            Tex.Apply(false, true);
            Debug.Log($"[Snow] cover map {W}x{H} ({Cell} m) from {tris} triangles in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
        }

        private static void Raster(Vector3 a, Vector3 b, Vector3 c, float la, float lb, float lc, bool road)
        {
            float area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
            if (Mathf.Abs(area) < 1e-5f) return; // vertical
            float inv = 1f / area;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - MinX) / Cell));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - MinX) / Cell));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - MinZ) / Cell));
            int z1 = Mathf.Min(H - 1, Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - MinZ) / Cell));
            const float eps = -0.02f;
            for (int z = z0; z <= z1; z++)
            {
                float pz = MinZ + (z + 0.5f) * Cell;
                for (int x = x0; x <= x1; x++)
                {
                    float px = MinX + (x + 0.5f) * Cell;
                    float wa = ((b.x - px) * (c.z - pz) - (c.x - px) * (b.z - pz)) * inv;
                    float wb = ((c.x - px) * (a.z - pz) - (a.x - px) * (c.z - pz)) * inv;
                    float wc = 1f - wa - wb;
                    if (wa < eps || wb < eps || wc < eps) continue;
                    float y = wa * a.y + wb * b.y + wc * c.y;
                    int k = z * W + x;
                    if (y <= _top[k]) continue;
                    _top[k] = y;
                    _lat[k] = road ? Mathf.Abs(wa * la + wb * lb + wc * lc) : NoRoad;
                }
            }
        }

        /// <summary>Top surface height over (x, z) (<see cref="NoTop"/> = open sky down to the ground).</summary>
        public static float TopAt(float x, float z)
        {
            if (_top == null) return NoTop;
            int ix = Mathf.FloorToInt((x - MinX) / Cell), iz = Mathf.FloorToInt((z - MinZ) / Cell);
            if (ix < 0 || iz < 0 || ix >= W || iz >= H) return NoTop;
            return _top[iz * W + ix];
        }

        public static bool IsIndoor(Vector3 p) => p.x > IndoorX && (p.y < IndoorY || p.x > IndoorX + WallThick);

        /// <summary>Indoors, or under a deck / the tunnel roof.</summary>
        public static bool Covered(Vector3 p) => IsIndoor(p) || TopAt(p.x, p.z) > p.y + Margin;

        public static void Release()
        {
            if (Tex != null) Object.Destroy(Tex);
            Tex = null;
            _top = _lat = null;
        }
    }
}
