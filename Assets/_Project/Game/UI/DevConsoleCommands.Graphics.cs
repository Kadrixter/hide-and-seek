using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HideAndSeek.Game.Gfx;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// grafika - the "Grafika" settings from the console (<see cref="GfxSettings"/>, saved like the menu does):
    /// <c>grafika</c> lists them, <c>grafika niska|srednia|wysoka|ultra</c> sets a profile, <c>grafika [opcja] [wartość]</c>
    /// one value (e.g. grafika cienie 2, grafika aa fxaa, grafika winieta 1, grafika ekspozycja -0.5).
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static readonly string[] GfxProfiles = { "niska", "srednia", "wysoka", "ultra" };
        private static readonly string[] GfxOptions =
            { "aa", "aniso", "tekstury", "cienie", "miekkie", "zasiegcieni", "swiatla", "poswiata", "styl", "winieta", "ostrosc", "tony", "ekspozycja", "ziarno", "vsync", "fps", "lustro" };
        private static readonly string[] AaArgs = { "off", "fxaa", "smaa", "msaa2", "msaa4", "msaa8", "msaa4smaa", "msaa8smaa" };

        private static void GraphicsCmd(string[] a)
        {
            if (a.Length < 2)
            {
                int pr = GfxSettings.CurrentPreset();
                Out($"profil: <b>{(pr >= 0 ? GfxSettings.Presets[pr].Name : "własny")}</b>; wygładzanie {GfxSettings.AaName(GfxSettings.Aa)}, aniso {GfxSettings.Aniso}x, tekstury {GfxSettings.TextureName(GfxSettings.TextureLevel)}, " +
                    $"cienie {GfxSettings.ShadowName(GfxSettings.Shadows)}{(GfxSettings.SoftShadows ? " miękkie" : "")} {GfxSettings.ShadowDistance:0} m, światła {GfxSettings.PixelLights}");
                Out($"poświata {(GfxSettings.Bloom ? "tak" : "nie")}, styl {GfxSettings.LookName(GfxSettings.Look)}, winieta {GfxSettings.Vignette}, wyostrzanie {GfxSettings.Sharpen}, " +
                    $"tony {(GfxSettings.Tonemap ? "tak" : "nie")}, ekspozycja {GfxSettings.ExposureName(GfxSettings.Exposure)}, ziarno {GfxSettings.Grain}; " +
                    $"vsync {(GfxSettings.VSync ? "tak" : "nie")}, limit {GfxSettings.FpsCap}{(GfxSettings.CmdFps > 0 ? $" (-fps {GfxSettings.CmdFps} ma pierwszeństwo)" : "")}");
                Out("grafika niska|srednia|wysoka|ultra, grafika [opcja] [wartość]: " + string.Join(", ", GfxOptions));
                return;
            }
            string o = Plain(a[1]);
            int profile = System.Array.IndexOf(GfxProfiles, o);
            if (profile >= 0)
            {
                GfxSettings.ApplyPreset(profile);
                Prefs.Save();
                Out("Profil grafiki: " + GfxSettings.Presets[profile].Name);
                return;
            }
            if (a.Length < 3) { Err($"Podaj wartość: grafika {o} [wartość]."); return; }
            string v = Plain(a[2]);
            bool on = v == "1" || v == "tak" || v == "on" || v == "wl";
            float.TryParse(a[2].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float f);
            int n = Mathf.RoundToInt(f);
            switch (o)
            {
                case "aa":
                    int aa = System.Array.IndexOf(AaArgs, v);
                    if (aa < 0) { Err("aa: " + string.Join(" / ", AaArgs)); return; }
                    GfxSettings.Aa = (AaMode)aa;
                    break;
                case "aniso": GfxSettings.Aniso = Mathf.Clamp(n, 0, 16); break;
                case "tekstury": GfxSettings.TextureLevel = Mathf.Clamp(n, 0, 2); break;
                case "cienie": GfxSettings.Shadows = Mathf.Clamp(n, 0, 4); break;
                case "miekkie": GfxSettings.SoftShadows = on; break;
                case "zasiegcieni": GfxSettings.ShadowDistance = Mathf.Clamp(f, 10f, 300f); break;
                case "swiatla": GfxSettings.PixelLights = Mathf.Clamp(n, 0, 16); break;
                case "poswiata": GfxSettings.Bloom = on; break;
                case "styl": GfxSettings.Look = n; break;
                case "winieta": GfxSettings.Vignette = n; break;
                case "ostrosc": GfxSettings.Sharpen = n; break;
                case "tony": GfxSettings.Tonemap = on; break;
                case "ekspozycja": GfxSettings.Exposure = f; break;
                case "ziarno": GfxSettings.Grain = n; break;
                case "vsync": GfxSettings.VSync = on; break;
                case "fps": GfxSettings.FpsCap = Mathf.Max(0, n); break;
                case "lustro": MirrorSettings.Quality = Mathf.Clamp(n, 0, MirrorSettings.High); break;
                default: Err("Nie znam opcji grafiki '" + o + "'. Opcje: " + string.Join(", ", GfxOptions)); return;
            }
            Prefs.Save();
            int p = GfxSettings.CurrentPreset();
            Out($"grafika {o} = {a[2]} (profil: {(p >= 0 ? GfxSettings.Presets[p].Name : "własny")})");
        }

        private static IEnumerable<string> GraphicsArgs(int arg, string a1, out string hint)
        {
            hint = null;
            if (arg == 1) return GfxProfiles.Concat(GfxOptions);
            if (arg != 2) return None;
            switch (a1)
            {
                case "aa": return AaArgs;
                case "aniso": return new[] { "0", "2", "4", "8", "16" };
                case "tekstury": hint = "[0 pełna, 1 połowa, 2 ćwierć]"; return new[] { "0", "1", "2" };
                case "cienie": hint = "[0 wył. .. 4 bardzo wysokie]"; return new[] { "0", "1", "2", "3", "4" };
                case "winieta": case "ostrosc": case "ziarno": hint = "[0 wył., 1 delikatne, 2 mocne]"; return new[] { "0", "1", "2" };
                case "styl": hint = "[0 brak .. 4]"; return new[] { "0", "1", "2", "3", "4" };
                case "ekspozycja": hint = "[EV -1 .. 1]"; return new[] { "-1", "-0.5", "0", "0.5", "1" };
                case "zasiegcieni": hint = "[metry]"; return new[] { "35", "60", "100", "150" };
                case "swiatla": return new[] { "1", "2", "3", "4", "6", "8" };
                case "fps": hint = "[0 = bez limitu]"; return new[] { "0", "30", "60", "120", "144", "240" };
                case "lustro": hint = "[0 wył. .. 3 wysoka]"; return new[] { "0", "1", "2", "3" };
                default: return new[] { "0", "1" };
            }
        }
    }
}
