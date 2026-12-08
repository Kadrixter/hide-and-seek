using System.Collections;
using System.IO;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testszafa, the wearable tiles: every slot's tiles at rest, a hovered tile mid-way and settled, a reversal
    /// mid-way (smooth both ways), the way back to scale 1 / angle 0, no thumbnail renders while nothing moves,
    /// a colour change re-rendering the slot. The cursor is simulated inside the game (WardrobeEditor.TestPointer),
    /// a short video of the hovering goes to DIR/video_kafelki/.
    /// </summary>
    public partial class NetSession
    {
        /// <summary>-szafafake21: the tile grid with Brak + 21 (and Brak + 9) tiles, repeating the real wearables.</summary>
        private IEnumerator WardrobeFakeTiles(string dir, WardrobeEditor ed)
        {
            if (!WardrobeEditor.FakeAllowed)
            {
                Debug.Log($"[{_wrTag}] no -szafafake21: the 22-tile layout is not shot");
                yield break;
            }
            ed.TestPointer = new Vector2(-10f, -10f);
            foreach (var tab in new[] { WardrobeEditor.Tab.Torso, WardrobeEditor.Tab.Feet })
            {
                ed.SetTab(tab);
                ed.TestFakeItems(KlocekWear.ItemsPerSlot);
                ed.PickItem(2);
                yield return new WaitForSeconds(1.2f);
                WrCheck(ed.VisibleTiles == KlocekWear.ItemsPerSlot + 1, $"fake catalogue: {ed.VisibleTiles} tiles shown");
                Shot(dir, "kafelki22_" + (tab == WardrobeEditor.Tab.Torso ? "tulow" : "buty"));
                yield return null;
                yield return null;
            }
            // Hover over the last tile (bottom right): it must not leave the panel.
            ed.TestPointer = ed.TileCenter(KlocekWear.ItemsPerSlot);
            yield return new WaitForSeconds(0.5f);
            Shot(dir, "kafelki22_hover_ostatni");
            yield return null;
            yield return null;
            ed.TestPointer = new Vector2(-10f, -10f);
            ed.SetTab(WardrobeEditor.Tab.Legs);
            ed.TestFakeItems(9);
            ed.PickItem(1);
            yield return new WaitForSeconds(1.2f);
            WrCheck(ed.VisibleTiles == 10, $"fake 9 wearables: {ed.VisibleTiles} tiles shown");
            Shot(dir, "kafelki10_spodnie");
            yield return null;
            yield return null;
            ed.TestFakeItems(-1);
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator WardrobeTiles(string dir, WardrobeEditor ed)
        {
            string[] names = { "", "glowa", "tulow", "spodnie", "buty" };
            ed.TestFakeItems(-1); // the real catalogue first (-szafafake21 shows 21 per slot from the start)
            ed.TestPointer = new Vector2(-10f, -10f);
            foreach (var tab in new[] { WardrobeEditor.Tab.Head, WardrobeEditor.Tab.Torso, WardrobeEditor.Tab.Legs, WardrobeEditor.Tab.Feet })
            {
                ed.SetTab(tab);
                ed.PickItem(0);
                yield return new WaitForSeconds(1.0f);
                Shot(dir, "kafelki_" + names[(int)tab]);
                yield return null; // the shot is taken at the end of the frame
                yield return null;
            }
            WrCheck(ed.TileCount == KlocekWear.ItemsPerSlot + 1, $"{ed.TileCount} tiles per slot (Brak + {KlocekWear.ItemsPerSlot})");
            yield return WardrobeFakeTiles(dir, ed);

            // Nothing re-renders at rest.
            ed.SetTab(WardrobeEditor.Tab.Torso);
            ed.PickItem(0);
            yield return new WaitForSeconds(0.8f);
            int r0 = ed.ThumbRenders;
            yield return new WaitForSeconds(0.6f);
            WrCheck(ed.ThumbRenders == r0, $"no thumbnail renders at rest ({ed.ThumbRenders - r0} in 0.6 s)");

            // Hover tile 3: mid-way, then settled.
            const int a = 3, b = 4;
            ed.TestPointer = ed.TileCenter(a);
            yield return new WaitForSeconds(0.07f);
            float mid = ed.TileHover(a);
            Shot(dir, "kafelki_hover_w_trakcie");
            yield return null;
            WrCheck(mid > 0.05f && mid < 0.97f, $"tile {a} mid-way after 0.07 s (hover {mid:0.00}, scale {ed.TileScale(a):0.000}, yaw {ed.TileYaw(a):0.0})");
            yield return new WaitForSeconds(0.5f);
            WrCheck(Mathf.Abs(ed.TileScale(a) - WardrobeEditor.HoverScale) < 0.001f && Mathf.Abs(ed.TileYaw(a) - WardrobeEditor.HoverYaw) < 0.05f,
                $"tile {a} hovered: scale {ed.TileScale(a):0.000}, yaw {ed.TileYaw(a):0.00} (target {WardrobeEditor.HoverScale}, {WardrobeEditor.HoverYaw})");
            WrCheck(ed.TileHover(0) == 0f && ed.TileHover(b) == 0f, "the other tiles stay at rest");
            Shot(dir, "kafelki_hover");
            yield return null;
            r0 = ed.ThumbRenders;
            yield return new WaitForSeconds(0.4f);
            WrCheck(ed.ThumbRenders == r0, $"hovered tile settled: no more renders ({ed.ThumbRenders - r0} in 0.4 s)");

            // Reversal: to tile b and back half-way; per-frame steps stay small (no jumps).
            float maxStep = 0f;
            float prevA = ed.TileHover(a), prevB = ed.TileHover(b);
            ed.TestPointer = ed.TileCenter(b);
            for (int f = 0; f < 50; f++)
            {
                if (f == 6) ed.TestPointer = ed.TileCenter(a);
                if (f == 12) ed.TestPointer = ed.TileCenter(b);
                yield return null;
                float dt = Mathf.Max(Time.unscaledDeltaTime, 1f / 240f);
                maxStep = Mathf.Max(maxStep, Mathf.Abs(ed.TileHover(a) - prevA) / dt, Mathf.Abs(ed.TileHover(b) - prevB) / dt);
                prevA = ed.TileHover(a);
                prevB = ed.TileHover(b);
            }
            WrCheck(maxStep < 20f, $"smooth through reversals (max speed {maxStep:0.0} /s)");

            // Leave: everything back to scale 1, angle 0.
            ed.TestPointer = new Vector2(-10f, -10f);
            yield return new WaitForSeconds(0.08f);
            Shot(dir, "kafelki_powrot_w_trakcie");
            yield return null;
            yield return new WaitForSeconds(0.6f);
            bool rest = true;
            for (int i = 0; i < ed.TileCount; i++)
                rest &= ed.TileScale(i) == 1f && ed.TileYaw(i) == 0f;
            WrCheck(rest, $"after the cursor left: all tiles back to scale 1, angle 0 (tile {b}: {ed.TileScale(b):0.0000}, {ed.TileYaw(b):0.000})");
            Shot(dir, "kafelki_po_hover");
            yield return null;

            // Tiles keep their own colours: a colour change re-renders nothing (a palette drag stays cheap).
            ed.PickItem(1);
            yield return new WaitForSeconds(0.3f);
            r0 = ed.ThumbRenders;
            ed.PickColor(3);
            yield return new WaitForSeconds(0.3f);
            int n = ed.ThumbRenders - r0;
            WrCheck(n == 0, $"colour change re-rendered no tiles ({n} renders)");
            Shot(dir, "kafelki_kolor");
            yield return null;

            // "Brak" hover (the crossed-out icon turns too) and the video of a sweep over the tiles.
            _wrRec = true;
            StartCoroutine(WardrobeRecord(Path.Combine(dir, "video_kafelki")));
            ed.TestPointer = ed.TileCenter(0);
            yield return new WaitForSeconds(0.5f);
            Shot(dir, "kafelki_brak_hover");
            yield return null;
            foreach (var tab in new[] { WardrobeEditor.Tab.Head, WardrobeEditor.Tab.Feet })
            {
                ed.SetTab(tab);
                yield return new WaitForSeconds(0.4f);
                for (int i = 1; i < ed.VisibleTiles; i++)
                {
                    Vector2 from = ed.TileCenter(i - 1), to = ed.TileCenter(i);
                    for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
                    {
                        ed.TestPointer = Vector2.Lerp(from, to, t * t * (3f - 2f * t));
                        yield return null;
                    }
                    yield return new WaitForSeconds(0.12f);
                }
                ed.TestPointer = new Vector2(-10f, -10f);
                yield return new WaitForSeconds(0.6f);
            }
            _wrRec = false;
            yield return null;
            ed.PickItem(0);
            ed.TestPointer = null;
        }
    }
}
