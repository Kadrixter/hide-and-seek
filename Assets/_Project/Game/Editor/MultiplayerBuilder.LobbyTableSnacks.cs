using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Snacks on the lounge table (built for the old table centre (-1.5, 0.8), then moved by LobbyLayout.TableShift):
    /// an open pizza box with a half-eaten pizza and a slice on a napkin (LobbyFood.cs), real soda cans (SodaCan model,
    /// spawned by <see cref="LobbyTableCans"/>), a TV remote with a button grid and a chips bag with spilled chips.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void TableSnacks(Transform p)
        {
            const float top = 0.45f;
            var t = new GameObject("TableSnacks").transform;
            t.SetParent(p, false);

            // ---- open pizza box with a half-eaten pizza, a slice on a napkin (MultiplayerBuilder.LobbyFood.cs)
            var print = SmoothTex("lobby_pizza_box2", 256, 256, (x, y) =>
            {
                var c = new Color(0.8f, 0.64f, 0.43f) * (0.94f + 0.06f * Hash01(x * 7 + y * 13));
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(128f, 140f));
                if (d < 70f && d > 62f) return new Color(0.72f, 0.1f, 0.07f);
                if (d < 54f)
                {
                    // chef hat + checker band
                    if (y > 150 && y < 186 && Mathf.Abs(x - 128) < 30 - (y - 150) * 0.2f) return new Color(0.97f, 0.95f, 0.9f);
                    if (y > 120 && y <= 150 && Mathf.Abs(x - 128) < 22) return ((x / 6 + y / 6) % 2 == 0) ? new Color(0.72f, 0.1f, 0.07f) : new Color(0.15f, 0.45f, 0.18f);
                    return new Color(0.95f, 0.88f, 0.62f);
                }
                if (y > 40 && y < 58 && x > 50 && x < 206 && ((x / 7) % 2 == 0 || y % 6 < 3)) return new Color(0.72f, 0.1f, 0.07f);
                if (y > 26 && y < 32 && x > 70 && x < 186) return new Color(0.15f, 0.45f, 0.18f);
                if (Vector2.Distance(new Vector2(x, y), new Vector2(205f, 210f)) < 18f + 6f * Mathf.PerlinNoise(x * 0.1f, y * 0.1f)) return c * 0.72f; // grease
                return c;
            });
            OpenPizzaBox(t, new Vector3(-1.9f, top, 0.7f), 12f, print);
            SliceOnNapkin(t, new Vector3(-1.6f, top, 1.02f), 52f);

            // ---- soda cans (one tipped over, one opened)
            var cans = new GameObject("TableCans");
            cans.transform.SetParent(t, false);
            const float canHalf = 0.061f * 1.4f, canR = 0.033f * 1.4f;
            cans.AddComponent<LobbyTableCans>().Set(
                new[] { new Vector3(-1.08f, top + canHalf, 0.58f), new Vector3(-0.98f, top + canR, 0.98f), new Vector3(-2.15f, top + canHalf, 1.12f) },
                new[] { new Vector3(0f, 40f, 0f), new Vector3(0f, 30f, 90f), new Vector3(0f, 200f, 0f) },
                new[] { 0, 5, 1 }, new[] { true, true, false }, 1.4f);
            var spill = Mat("LobbySodaSpill", new Color(0.25f, 0.12f, 0.06f), null, 0.95f, Vector2.one);
            var sp = GMeshObj("Spill", t, new ProcMesh().At(Vector3.zero).Lathe(new[] { new Vector2(0.075f, 0f), new Vector2(0.07f, 0.0008f), new Vector2(0f, 0.0012f) }, 18, 60f), "SnackSpill", spill,
                new Vector3(-0.9f, top, 1.06f), null, false);
            sp.transform.localScale = new Vector3(1.4f, 1f, 0.8f);

            // ---- TV remote: rounded body, IR window, power key, d-pad ring, 3 x 4 number keys, volume rocker
            var remote = new GameObject("Remote").transform;
            remote.SetParent(t, false);
            remote.localPosition = new Vector3(-1.32f, top, 0.6f);
            remote.localRotation = Quaternion.Euler(0f, 28f, 0f);
            var black = Mat("LobbyRemote", new Color(0.05f, 0.05f, 0.06f), null, 0.4f, Vector2.one);
            var grey = Mat("LobbyRemoteKey", new Color(0.32f, 0.33f, 0.35f), null, 0.35f, Vector2.one);
            var red = Mat("LobbyRemoteRed", new Color(0.8f, 0.1f, 0.1f), null, 0.4f, Vector2.one);
            var ir = Mat("LobbyRemoteIr", new Color(0.15f, 0.02f, 0.03f), null, 0.9f, Vector2.one);
            GMeshObj("Body", remote, new ProcMesh().At(new Vector3(0f, 0.011f, 0f)).RoundBox(new Vector3(0.05f, 0.022f, 0.18f), 0.008f, 4), "SnackRemoteBody", black, Vector3.zero);
            GMeshObj("IrWindow", remote, new ProcMesh().At(new Vector3(0f, 0.011f, 0.089f)).RoundBox(new Vector3(0.03f, 0.01f, 0.006f), 0.002f, 2), "SnackRemoteIr", ir, Vector3.zero);
            var key = new ProcMesh().At(Vector3.zero).Lathe(new[] { new Vector2(0.0055f, 0f), new Vector2(0.0055f, 0.002f), new Vector2(0.004f, 0.0032f), new Vector2(0f, 0.0035f) }, 12, 50f);
            var keyMesh = SaveMesh(key.ToMesh("SnackRemoteKey"), "SnackRemoteKey");
            MeshObj("Power", remote, keyMesh, red, new Vector3(0.013f, 0.0215f, 0.07f));
            GMeshObj("DPad", remote, new ProcMesh().At(new Vector3(0f, 0.022f, 0.038f)).Torus(0.011f, 0.0035f, 20, 6), "SnackRemoteDPad", grey, Vector3.zero);
            MeshObj("Ok", remote, keyMesh, grey, new Vector3(0f, 0.0215f, 0.038f));
            for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
                MeshObj("Key", remote, keyMesh, grey, new Vector3((c - 1) * 0.014f, 0.0215f, 0.008f - r * 0.016f), null, false).transform.localScale = new Vector3(0.9f, 1f, 0.8f);
            GMeshObj("Rocker", remote, new ProcMesh().At(new Vector3(-0.016f, 0.0225f, -0.062f)).RoundBox(new Vector3(0.01f, 0.004f, 0.03f), 0.0018f, 2), "SnackRemoteRocker", grey, Vector3.zero);

            // ---- chips bag: foil pillow, crimped seal, open mouth, chips spilled (MultiplayerBuilder.LobbyFood.cs)
            var chipsTex = SmoothTex("lobby_chips2", 128, 192, (x, y) =>
            {
                if (y < 14 || y > 176) return new Color(0.78f, 0.78f, 0.8f) * (0.85f + 0.15f * ((x / 3) % 2));
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 104f));
                if (d < 30f) return new Color(0.98f, 0.82f, 0.25f) * (0.9f + 0.1f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f)); // chip picture
                if (d < 34f) return new Color(1f, 0.95f, 0.85f);
                if (y > 40 && y < 60 && x > 22 && x < 106) return (x / 5 + y / 5) % 2 == 0 ? new Color(1f, 0.95f, 0.85f) : new Color(0.98f, 0.85f, 0.2f);
                return new Color(0.82f, 0.1f, 0.08f) * (0.92f + 0.08f * Mathf.PerlinNoise(x * 0.05f, y * 0.05f));
            });
            var foil = Mat("LobbyChips2", Color.white, chipsTex, 0.75f, Vector2.one, 0.2f);
            var seal = Mat("LobbyChipsSeal", new Color(0.78f, 0.78f, 0.8f), null, 0.8f, Vector2.one, 0.6f);
            ChipsBag(t, new Vector3(-1.62f, top, 0.42f), -70f, foil, seal);
        }
    }
}
