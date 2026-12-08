using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// Fidget part of <see cref="CharacterBuildMenu.RecordWardrobe"/>: the plain standing idle (reference values), then
    /// every Klocek 2.0 fidget, both sides where it matters, bare-headed (checked against the bare head) and with a
    /// hat on (checked against the hat zone; the scratch must turn into the forward stretch). Two sheets: rows =
    /// fidgets, columns = moments, seen from 3/4 front and from the side.
    /// </summary>
    public static partial class CharacterBuildMenu
    {
        static void RunFidgets()
        {
            var ch = SpawnKlocek(out var anim, out var dresser, out var dummies);
            var acts = ch.Actions;
            var look = dresser.Look;

            // Reference: the animator's own standing idle, nothing on top.
            var idle = new WardProbe();
            for (float t = 0f; t < 4f; t += RecDt) { WardTick(ch, anim, dresser); ProbeFrame(ch, true, idle, $"idle t={t:0.00}"); }
            idle.Pass(out string irep);
            wardReport.Append($"=== Stanie bez niczego (odniesienie, animator bazowy)\n{irep}");

            var runs = new List<(int kind, bool hat, bool right)>();
            for (int k = 0; k < BlockyCharacterActions.KlocekFidgetKinds; k++)
            {
                runs.Add((k, false, true));
                if (k == 3 || k == 4) runs.Add((k, false, false));
                if (k == 1 || k == 6) runs.Add((k, true, true));
            }
            const int cols = 5;
            var sheetA = new Texture2D(cols * WTile, runs.Count * WTileH, TextureFormat.RGBA32, false);
            var sheetB = new Texture2D(cols * WTile, runs.Count * WTileH, TextureFormat.RGBA32, false);
            wardReport.Append("=== Fidgety (bez czapki: sprawdzane z gola glowa; z czapka: strefa czapki)\n");
            for (int r = 0; r < runs.Count; r++)
            {
                var (kind, hat, right) = runs[r];
                look.Items[(int)WearSlot.Head] = (byte)(hat ? 1 : 0);
                dummies.SetActive(hat);
                for (float t = 0f; t < 2.2f; t += RecDt) WardTick(ch, anim, dresser);
                acts.PlayKlocekFidget(kind, right);
                int played = acts.KlocekFidget;
                float len = acts.KlocekFidgetLength;
                // Feet: the animator's standing pose (which tips the shoes by itself, see the reference) except in the scuff.
                var pr = new WardProbe { FeetInfo = kind != 3 };
                int shot = 0;
                for (float t = 0f; t < len + 0.4f; t += RecDt)
                {
                    WardTick(ch, anim, dresser);
                    ProbeFrame(ch, hat, pr, $"fidget {kind}{(hat ? " czapka" : "")}{(right ? "" : " lewa")} t={t:0.00}", t > 0.4f && t < len - 0.4f);
                    if (shot < cols && t >= len * (0.15f + 0.175f * shot))
                    {
                        int row = runs.Count - 1 - r;
                        Orbit(new Vector3(0f, 1.05f, 0f), 30f, 3.3f, 0.35f, 34f);
                        Blit(sheetA, Render(recCam, WTile, WTileH), shot * WTile, row * WTileH);
                        Orbit(new Vector3(0f, 1.05f, 0f), 95f, 3.3f, 0.35f, 34f);
                        Blit(sheetB, Render(recCam, WTile, WTileH), shot * WTile, row * WTileH);
                        shot++;
                    }
                }
                bool ok = pr.Pass(out string rep);
                if (hat && kind == 1 && played != 7) { ok = false; rep += "    <-- FAIL: z czapka drapanie sie nie zamienilo\n"; }
                wardAllOk &= ok;
                wardReport.Append($"-- fidget {kind} (gra {played}){(hat ? " z czapka" : "")}{(right ? "" : " strona lewa")}, {len:0.0} s: {(ok ? "PASS" : "FAIL")}\n{rep}");
                pr.ResetTrack();
            }
            SaveSheet(sheetA, "fidgets_34");
            SaveSheet(sheetB, "fidgets_bok");
            Kill(ch);
        }
    }
}
