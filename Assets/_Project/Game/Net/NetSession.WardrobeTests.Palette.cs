using System.Collections;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testszafa, the colour palette of a wearable: the colour square opens the popup, a ready colour from the grid,
    /// the exact HSV pick dragged through the editor's own input path (WardrobeEditor.TestPointer / TestPress: one
    /// drag = one undo step, the character does not turn), autosave throttled while dragging, Esc closing only the
    /// palette, the picked colour landing in "ostatnio użyte", screenshots of every state.
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator WardrobePalette(string dir, WardrobeEditor ed, NetPlayer me)
        {
            ed.SetTab(WardrobeEditor.Tab.Torso);
            ed.PickItem(WearSlot.Torso, 1);
            ed.TestPointer = new Vector2(-10f, -10f);
            ed.TestPress = false;
            yield return new WaitForSeconds(0.8f);
            Shot(dir, "kolor_sekcja");
            yield return null;
            yield return null;

            // Open.
            ed.OpenPalette();
            yield return new WaitForSeconds(0.4f);
            WrCheck(ed.PaletteOpen && WardrobeEditor.IsOpen, "palette opened");
            WrCheck(ed.PaletteSize >= 70, $"{ed.PaletteSize} ready colours in the grid");
            Shot(dir, "paleta_otwarta");
            yield return null;
            yield return null;

            // A ready colour from the grid: one undo step, shown on the body (working look).
            int undo0 = ed.UndoCount;
            int cell = 2 * WardrobeEditor.PaletteCols + 11; // vivid blue
            ed.PickPaletteCell(cell);
            yield return new WaitForSeconds(0.3f);
            Color32 got = ed.Working.Colors[(int)WearSlot.Torso], want = ed.PaletteColor(cell);
            WrCheck(got.r == want.r && got.g == want.g && got.b == want.b, $"grid colour on the wearable (#{ColorUtility.ToHtmlStringRGB(got)})");
            WrCheck(ed.UndoCount == undo0 + 1, $"grid click = one undo step ({ed.UndoCount - undo0})");
            Shot(dir, "paleta_siatka");
            yield return null;
            yield return null;
            var afterGrid = got;

            // Exact pick: drag on the hue bar, then across the square (through the real input path).
            yield return new WaitForSeconds(WardrobeEditor.SaveDelay + 0.2f);
            int undo1 = ed.UndoCount, saves1 = ed.SaveCount;
            float yaw0 = ed.Yaw, tDrag = Time.unscaledTime;
            ed.TestPointer = ed.PaletteHuePoint(0.15f);
            yield return null;
            ed.TestPress = true;
            for (int f = 0; f <= 30; f++)
            {
                ed.TestPointer = ed.PaletteHuePoint(Mathf.Lerp(0.15f, 0.83f, f / 30f));
                yield return null;
            }
            ed.TestPress = false;
            yield return null;
            ed.TestPointer = ed.PaletteSvPoint(0.2f, 0.95f);
            yield return null;
            ed.TestPress = true;
            for (int f = 0; f <= 60; f++)
            {
                ed.TestPointer = ed.PaletteSvPoint(Mathf.Lerp(0.2f, 0.8f, f / 60f), Mathf.Lerp(0.95f, 0.6f, f / 60f));
                yield return null;
            }
            float dragTime = Time.unscaledTime - tDrag;
            Shot(dir, "paleta_hsv_przeciaganie");
            yield return null;
            ed.TestPress = false;
            yield return null;
            int dragSaves = ed.SaveCount - saves1;
            got = ed.Working.Colors[(int)WearSlot.Torso];
            Color32 hsv = Color.HSVToRGB(0.83f, 0.8f, 0.6f);
            WrCheck(Mathf.Abs(got.r - hsv.r) < 8 && Mathf.Abs(got.g - hsv.g) < 8 && Mathf.Abs(got.b - hsv.b) < 8,
                $"HSV drag picked #{ColorUtility.ToHtmlStringRGB(got)} (want ~#{ColorUtility.ToHtmlStringRGB(hsv)})");
            WrCheck(ed.UndoCount == undo1 + 2, $"two drags = two undo steps ({ed.UndoCount - undo1})");
            WrCheck(Mathf.Abs(Mathf.DeltaAngle(ed.Yaw, yaw0)) < 0.01f, $"dragging in the palette does not turn the character ({ed.Yaw - yaw0:0.0} deg)");
            float maxSaves = dragTime / WardrobeEditor.SaveDelay + 2f;
            WrCheck(dragSaves >= 1 && dragSaves <= maxSaves, $"autosave throttled while dragging ({dragSaves} saves in {dragTime:0.00} s)");
            yield return new WaitForSeconds(0.2f);
            Shot(dir, "paleta_hsv");
            yield return null;
            yield return null;

            // Exact pick through the test hook too (one step).
            ed.TestPointer = new Vector2(-10f, -10f);
            int undo2 = ed.UndoCount;
            ed.SetPaletteHsv(0.08f, 0.7f, 0.85f);
            WrCheck(ed.UndoCount == undo2 + 1, "SetPaletteHsv = one undo step");
            var final = ed.Working.Colors[(int)WearSlot.Torso];

            // Esc closes only the palette.
            WardrobeEditor.EscPressed();
            yield return null;
            WrCheck(!ed.PaletteOpen && WardrobeEditor.IsOpen, "Esc closed the palette, the editor stays open");
            WrCheck(ed.RecentColors.Count > 0 && Same32(ed.RecentColors[0], final), "the picked colour is first in 'ostatnio użyte'");
            yield return new WaitForSeconds(WardrobeEditor.SaveDelay + 0.3f);
            var file = KlocekLookStore.Load();
            WrCheck(file != null && Same32(file.Colors[(int)WearSlot.Torso], final), "palette colour saved by itself");
            Shot(dir, "kolor_po_palecie");
            yield return null;
            yield return null;

            // Undo walks back one drag / click at a time.
            ed.Undo();
            ed.Undo();
            ed.Undo();
            got = ed.Working.Colors[(int)WearSlot.Torso];
            WrCheck(Same32(got, afterGrid), $"3x undo = back to the grid colour (#{ColorUtility.ToHtmlStringRGB(got)})");
            ed.Redo();
            ed.Redo();
            ed.Redo();
            WrCheck(Same32(ed.Working.Colors[(int)WearSlot.Torso], final), "3x redo = the last colour again");

            // Reopen and close with the button (X / GOTOWE call the same).
            ed.OpenPalette();
            yield return new WaitForSeconds(0.3f);
            ed.ClosePalette();
            yield return null;
            WrCheck(!ed.PaletteOpen, "palette closed with GOTOWE");
            ed.TestPress = null;
            ed.TestPointer = null;
        }

        private static bool Same32(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;
    }
}
