using HideAndSeek.Characters;
using UnityEngine;
using GameSfx = HideAndSeek.Audio.GameSfx;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The kill (7.12): where the bot is left behind and the killer takes him, the two bodies on the clock of
    /// <see cref="PounceKill"/> from <see cref="BreakInTimeline.Leap"/> (poses: BlockyCharacterActions.Pounce.cs),
    /// the knife in the killer's hand, the blood. Places in gate space.
    /// </summary>
    public sealed partial class BreakInDirector
    {
        /// <summary>The bot (always the last of the cast).</summary>
        Hider _bot;
        Vector3 _blade;
        float _bladeW;
        bool _knife = true;

        /// <summary>Where the bot stops, a few steps inside the gate (free floor between the gate and the bollards).</summary>
        Vector3 KillV => new(_side * 1.3f, 0f, 3.6f);
        /// <summary>The way the killer comes at him, out of his corner: the bot goes down along it, further in.</summary>
        Vector3 KillA { get { Vector3 d = KillV - Lurk; d.y = 0f; return d.normalized; } }
        /// <summary>Where the killer leaps from (the kills' distance in front of the victim).</summary>
        Vector3 KillK => KillV - KillA * ActionTimeline.KnifeAttackDistance;
        /// <summary>Across the kill, to the side that is deeper in the garage.</summary>
        Vector3 KillDeep { get { Vector3 a = KillA; return new Vector3(a.z, 0f, -a.x) * (a.x < 0f ? 1f : -1f); } }
        /// <summary>The chest of the body on the floor, and where the killer kneels on it.</summary>
        Vector3 KillBody => KillV + KillA * 0.87f;
        Vector3 KillMount => KillV + KillA * 0.76f;
        /// <summary>Where the killer stands once he is off the body.</summary>
        Vector3 KillStand => KillK + Quaternion.Euler(0f, YawOf(KillA), 0f) * BlockyCharacterActions.PounceStandLocal;

        /// <summary>The wound (world).</summary>
        Vector3 Wound => _bot != null ? _bot.P.Body.Torso.TransformPoint(BlockyCharacterActions.PounceWoundLocal) : _g.Local(KillBody + Vector3.up * 0.3f);

        /// <summary>The killer's chest as it is this frame (during the kill his body is far off his root).</summary>
        Vector3 KillerChest => _killer.Body.Torso.position + Vector3.up * 0.3f;

        /// <summary>After the killer's pose: the blade where the kill wants it; the knife gone before the lever.</summary>
        void UpdateKnife(float t)
        {
            bool knife = t < BreakInTimeline.ShotL0b - 0.4f; // (put away in the wide shot, before the hand goes for the lever)
            if (knife != _knife)
            {
                _knife = knife;
                _killer.Actions.SetHeldItem(knife ? HideAndSeek.Core.HeldItem.Knife : HideAndSeek.Core.HeldItem.None);
            }
            if (knife && _bladeW > 0f && t >= BreakInTimeline.Leap && t < BreakInTimeline.KillerUp) _killer.Actions.AimHeldProp(_blade, _bladeW);
        }

        /// <summary>The sounds and the blood of the kill (from <see cref="Events"/>).</summary>
        void KillEvents()
        {
            const float leap = BreakInTimeline.Leap;
            // the dead lamp, his fingers on it; quiet steps behind him; the knife; the run-up
            if (At(BreakInTimeline.LampDies)) Snd(CineSounds.Buzz, 0.14f, BreakInTimeline.LampDies);
            foreach (float s in new[] { BreakInTimeline.LampDies + 1.0f, BreakInTimeline.ShotB1 + 0.12f, BreakInTimeline.LampBack - 0.02f })
                if (At(s)) Snd(BreakInSounds.LampClick, s > BreakInTimeline.ShotB1 ? 0.55f : 0.3f, s);
            if (At(BreakInTimeline.ShotB1 - 0.3f)) Snd(CineSounds.Drone, 0.4f, BreakInTimeline.ShotB1 - 0.3f);
            foreach (float s in new[] { BreakInTimeline.ShotB1 + 0.35f, BreakInTimeline.ShotB1 + 0.8f, BreakInTimeline.Hear - 0.3f })
                if (At(s)) Snd(CineSounds.Footstep(false) ?? BreakInSounds.Creep, 0.32f, s);
            if (At(BreakInTimeline.Hear - 0.04f)) Snd(CineSounds.Lib(GameSfx.KnifeDraw), 0.7f, BreakInTimeline.Hear - 0.04f);
            foreach (float s in new[] { BreakInTimeline.Rush + 0.02f, BreakInTimeline.Rush + 0.15f, BreakInTimeline.Rush + 0.28f })
                if (At(s)) Snd(CineSounds.Footstep(true) ?? VanSounds.Step, 0.6f, s);
            // the leap: he sees it coming, they hit the floor
            if (At(leap + 0.06f)) Snd(CineSounds.Whoosh, 0.5f, leap + 0.06f);
            if (At(leap + 0.14f)) Snd(CineSounds.Lib(GameSfx.HiderScream), 0.8f, leap + 0.14f);
            if (At(BreakInTimeline.KillTackle)) Snd(CineSounds.Lib(GameSfx.FistTackle), 1f, BreakInTimeline.KillTackle);
            if (At(BreakInTimeline.KillLand)) Snd(CineSounds.Lib(GameSfx.BodyFall), 0.8f, BreakInTimeline.KillLand);
            // the knife, three times
            var stabs = PounceKill.Stabs;
            for (int i = 0; i < stabs.Length; i++)
            {
                float h = leap + stabs[i];
                bool last = i == stabs.Length - 1;
                if (At(h - 0.1f)) Snd(CineSounds.Lib(GameSfx.KnifeSwing), 0.6f, h - 0.1f);
                if (!At(h)) continue;
                Snd(CineSounds.Lib(GameSfx.KnifeStab), 1f, h);
                Snd(CineSounds.Lib(last ? GameSfx.HiderDeath : i == 0 ? GameSfx.HiderScream : GameSfx.HiderPain), last ? 0.8f : 0.85f, h + 0.03f);
                Vector3 wound = Wound;
                Vector3 up = (Vector3.up + _g.LocalDir(KillDeep * (i % 2 == 0 ? 0.7f : -0.5f) + KillA * 0.3f)).normalized;
                BloodFx.Spray(wound, up, last ? 1.5f : 1.1f);
                if (last) BloodFx.Pool(_g.Local(KillBody + KillA * 0.1f) + Vector3.up * 0.05f, 1.25f, 9f);
            }
            if (At(leap + PounceKill.Release)) Snd(CineSounds.Lib(GameSfx.KnifeSwing), 0.3f, leap + PounceKill.Release);
            // the group: a cry when they see it, another as they break and run
            if (_cast.Count > 1)
            {
                if (At(BreakInTimeline.Startle + 0.2f)) Snd(CineSounds.Lib(GameSfx.HiderScream), 0.32f, BreakInTimeline.Startle + 0.2f);
                if (At(BreakInTimeline.Scatter + 0.1f)) Snd(CineSounds.Lib(GameSfx.HiderScream), 0.38f, BreakInTimeline.Scatter + 0.1f);
            }
            if (At(BreakInTimeline.ShotS - 0.2f)) Snd(CineSounds.Drone, 0.3f, BreakInTimeline.ShotS - 0.2f);
        }
    }
}
