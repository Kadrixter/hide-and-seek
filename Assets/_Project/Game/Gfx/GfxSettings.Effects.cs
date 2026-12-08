using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Gfx
{
    /// <summary>
    /// Soft shadows and the image effects of the "Efekty obrazu" page, drawn by one pass of <see cref="GfxPost"/>
    /// (shader Hidden/HnsImageFx): vignette, sharpening, tone mapping of the highlights with an exposure, film grain.
    /// All of them off by default (the game looks as it always did); only Ultra turns the subtle vignette on. The tone
    /// mapping only rolls the brightest parts (lamps, LEDs) off: everything darker than the knee stays as it is, so
    /// the dark maps are not lifted.
    /// </summary>
    public static partial class GfxSettings
    {
        /// <summary>Soft shadow edges (with shadows "średnia" and up; "niska" is always hard).</summary>
        public static bool SoftShadows { get => Prefs.GetInt("hns.gfx.soft", Def.Soft ? 1 : 0) != 0; set => SetI("hns.gfx.soft", value ? 1 : 0); }
        /// <summary>0 off, 1 subtle, 2 strong.</summary>
        public static int Vignette { get => Mathf.Clamp(Prefs.GetInt("hns.gfx.vignette", Def.Vignette), 0, 2); set => SetI("hns.gfx.vignette", Mathf.Clamp(value, 0, 2)); }
        /// <summary>0 off, 1 light, 2 strong.</summary>
        public static int Sharpen { get => Mathf.Clamp(Prefs.GetInt("hns.gfx.sharpen", 0), 0, 2); set => SetI("hns.gfx.sharpen", Mathf.Clamp(value, 0, 2)); }
        /// <summary>0 off, 1 fine, 2 strong.</summary>
        public static int Grain { get => Mathf.Clamp(Prefs.GetInt("hns.gfx.grain", 0), 0, 2); set => SetI("hns.gfx.grain", Mathf.Clamp(value, 0, 2)); }
        /// <summary>Highlight roll-off (lamps no longer clip to flat white).</summary>
        public static bool Tonemap { get => Prefs.GetInt("hns.gfx.tonemap", 0) != 0; set => SetI("hns.gfx.tonemap", value ? 1 : 0); }
        /// <summary>Exposure in EV (-1..+1, steps of 0.25); applied with or without the tone mapping.</summary>
        public static float Exposure
        {
            get => Mathf.Clamp(Prefs.GetFloat("hns.gfx.exposure", 0f), -1f, 1f);
            set { Prefs.SetFloat("hns.gfx.exposure", Mathf.Clamp(Mathf.Round(value * 4f) / 4f, -1f, 1f)); Apply(); }
        }

        public static readonly float[] ExposureSteps = { -1f, -0.75f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 1f };

        /// <summary>Test override (-testgfxfx): every effect at once (null = saved values).</summary>
        public static bool? TestFxOff;

        public static int EffectiveVignette => TestFxOff == true ? 0 : Vignette;
        public static int EffectiveSharpen => TestFxOff == true ? 0 : Sharpen;
        public static int EffectiveGrain => TestFxOff == true ? 0 : Grain;
        public static bool EffectiveTonemap => TestFxOff != true && Tonemap;
        public static float EffectiveExposure => TestFxOff == true ? 0f : Exposure;

        /// <summary>True when the image effect pass has anything to do (otherwise it costs nothing).</summary>
        public static bool EffectsOn => EffectiveVignette > 0 || EffectiveSharpen > 0 || EffectiveGrain > 0 || EffectiveTonemap || Mathf.Abs(EffectiveExposure) > 0.01f;

        public static string LevelName(int v, bool feminine = false) => v switch
        {
            0 => feminine ? "wyłączona" : "wyłączone",
            1 => feminine ? "delikatna" : "delikatne",
            _ => feminine ? "mocna" : "mocne",
        };

        public static string ExposureName(float ev) => Mathf.Abs(ev) < 0.01f ? "0 EV" : $"{ev:+0.##;-0.##} EV";

        private static string EffectsSummary() =>
            $"vignette {Vignette}, sharpen {Sharpen}, grain {Grain}, tonemap {Tonemap}, exposure {Exposure:+0.##;-0.##;0}";
    }
}
