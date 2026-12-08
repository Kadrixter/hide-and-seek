using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>The body of each of the group on top of its walk: the picking, the heave, the plank, the lamp, the signs, the startle.</summary>
    public sealed partial class BreakInDirector
    {
        CharacterPose HiderPose(Hider h, CharacterPose cur)
        {
            float t = Mathf.Max(0f, _t);
            int n = _cast.Count;
            // the bot under the killer: the whole body is the kill's from the leap on
            if (h.Bot && t >= BreakInTimeline.Leap) return BlockyCharacterActions.PounceVictimPose(t - BreakInTimeline.Leap);
            var root = h.P.transform;
            Vector3 R(Vector3 world) => root.InverseTransformPoint(world);
            var p = cur;

            // the head on what they look at (gestures and the startle take it over below)
            float look = t < h.WalkStart ? 0.9f : 0.35f;
            p.Head = Quaternion.Slerp(p.Head, BreakInPoses.LookRot(p, R(h.Focus)), look);

            if (h.Picker) p = Picker(h, p, t, R);
            if (h.Lifter && t > BreakInTimeline.Grab - 0.55f && t < BreakInTimeline.HeaveTop + 0.9f)
            {
                float ready = CineKit.S(t, BreakInTimeline.Grab - 0.3f, BreakInTimeline.Grab) * (1f - CineKit.S(t, BreakInTimeline.HeaveTop + 0.25f, BreakInTimeline.HeaveTop + 0.85f));
                float hold = CineKit.S(t, BreakInTimeline.Grab - 0.2f, BreakInTimeline.Grab + 0.05f) * (1f - CineKit.S(t, BreakInTimeline.HeaveTop - 0.02f, BreakInTimeline.HeaveTop + 0.22f));
                float bar = BreakInTimeline.Bar(t, n);
                float gy = Mathf.Min(bar + 0.055f, BreakInTimeline.ArmsTop + 0.05f);
                Vector3 gr = R(_g.Local(new Vector3(h.Lift.x + 0.24f, gy, ExitGate.CurtainZ - 0.045f)));
                Vector3 gl = R(_g.Local(new Vector3(h.Lift.x - 0.24f, gy, ExitGate.CurtainZ - 0.045f)));
                float strain = t > BreakInTimeline.Heave && t < BreakInTimeline.HeaveTop ? 1f : 0f;
                p = BreakInPoses.Heave(p, ready, bar, hold, gr, gl, strain);
            }
            if (h.Propper)
            {
                PlankTimes(out _, out _, out float grab, out _, out _);
                float w = CineKit.S(t, grab - 0.2f, grab + 0.05f) * (1f - CineKit.S(t, BreakInTimeline.Settle(n) + 0.15f, BreakInTimeline.Settle(n) + 0.45f));
                if (w > 0f)
                {
                    PlankAt(t, out var foot, out var top);
                    Vector3 wf = _g.Local(foot), wt = _g.Local(top);
                    float slide = CineKit.S(t, BreakInTimeline.WedgeAt(n), BreakInTimeline.WedgeEnd(n));
                    Vector3 hr = Vector3.Lerp(wf, wt, Mathf.Lerp(0.47f, 0.55f, slide)), hl = Vector3.Lerp(wf, wt, Mathf.Lerp(0.66f, 0.72f, slide));
                    p = BreakInPoses.Carry(p, R(hr), R(hl), w, R(Vector3.Lerp(wf, wt, slide > 0f ? 0.95f : 0.6f)));
                }
            }
            p = Lamp(h, p, t);
            p = Gesture(h, p, t);
            if (t >= h.WalkStart && t < (h.Bot ? BreakInTimeline.Hear : h.StartleAt))
            {
                float amount = (t - h.WalkStart) * h.Speed >= h.PathLen ? 0.85f : 0.45f;
                p = BreakInPoses.LookAround(p, t, h.Phase, amount * CineKit.S(t, h.WalkStart, h.WalkStart + 0.8f));
            }
            if (h.Bot) p = BotPose(h, p, t, R);
            if (t >= h.StartleAt)
            {
                // eyes on the kill, the jump, then frozen with the hands up; running: a look back over the shoulder
                float stare = 1f - CineKit.S(t, h.RunAt, h.RunAt + 0.3f);
                p.Head = Quaternion.Slerp(p.Head, BreakInPoses.LookRot(p, R(h.Focus)), 0.85f * stare);
                // (one in three throws the arms up, the others flinch and freeze with the hands half way)
                int kind = h.Index % 3;
                p = BreakInPoses.Startle(p, t - h.StartleAt, kind == 0 ? 1f : kind == 1 ? 0.15f : 0.5f);
                p = BreakInPoses.Horror(p, CineKit.S(t, h.StartleAt + (kind == 0 ? 0.7f : 0.3f), h.StartleAt + (kind == 0 ? 1.15f : 0.7f)) * stare, h.Index + 1, t + h.Phase);
                float u = t - h.RunAt - 0.5f - (h.Index % 3) * 0.22f;
                float back = h.Index % 2 == 0 ? CineKit.S(u, 0f, 0.18f) * (1f - CineKit.S(u, 0.45f, 0.7f)) : 0f;
                if (back > 0f)
                {
                    float sgn = h.Index % 4 == 0 ? 1f : -1f;
                    p.Torso = p.Torso * Quaternion.Euler(0f, 24f * sgn * back, 0f);
                    p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(4f, 72f * sgn, 0f), back);
                }
            }
            return p;
        }

        /// <summary>
        /// The bot left behind by the gate: his lamp dies, the hand goes up to it and taps it till it comes back; then
        /// something behind him - the head snaps round (the body follows, BreakInDirector.Motion.cs).
        /// </summary>
        CharacterPose BotPose(Hider h, CharacterPose p, float t, System.Func<Vector3, Vector3> R)
        {
            float tap = CineKit.S(t, BreakInTimeline.LampDies + 0.55f, BreakInTimeline.LampDies + 0.9f) * (1f - CineKit.S(t, BreakInTimeline.LampBack + 0.12f, BreakInTimeline.LampBack + 0.45f));
            if (tap > 0f) p = BreakInPoses.LampClick(p, tap * (0.84f + 0.16f * Mathf.Abs(Mathf.Sin(t * 9f))));
            float hear = CineKit.S(t, BreakInTimeline.Hear, BreakInTimeline.Hear + 0.14f);
            if (hear > 0f)
            {
                p.Head = Quaternion.Slerp(p.Head, BreakInPoses.LookRot(p, R(h.Focus)), hear);
                p.Torso = p.Torso * Quaternion.Euler(-6f * hear, 0f, 0f);
            }
            return p;
        }

        /// <summary>The lock picker: a half squat at the rail, the wrench and the rake in the lock, the click, the padlock into the pocket.</summary>
        CharacterPose Picker(Hider h, CharacterPose p, float t, System.Func<Vector3, Vector3> R)
        {
            float kneel = CineKit.S(t, 0.1f, 0.55f) * (1f - CineKit.S(t, BreakInTimeline.LockOut - 0.1f, BreakInTimeline.LockOut + 0.15f));
            h.Kneeling = kneel > 0.5f;
            if (kneel <= 0f) return p;
            p = BreakInPoses.Kneel(p, kneel);
            float picks = CineKit.S(t, 0.42f, BreakInTimeline.PickStart) * (1f - CineKit.S(t, BreakInTimeline.PickEnd + 0.05f, BreakInTimeline.PickEnd + 0.2f));
            float u = t - BreakInTimeline.PickStart;
            float rake = Mathf.Sin(u * 13f) * 0.7f + Mathf.Sin(u * 29f) * 0.3f;
            _props.PlacePicks(u < 0f ? 0f : rake, Mathf.Clamp01(u / 2f), out var wg, out var pg);
            var a = p;
            // the left fist on the wrench (holding the tension), the right on the rake, the head down over them
            a.SolveArm(1, R(wg) + new Vector3(0f, 0f, -0.01f), new Vector3(-1f, -0.8f, -0.2f));
            a.SolveArm(0, R(pg) + new Vector3(0f, 0f, -0.012f), new Vector3(1f, -0.6f, -0.2f));
            CharacterPose.LerpArm(ref p, a, 0, picks);
            CharacterPose.LerpArm(ref p, a, 1, picks);
            // the click: the right hand takes the open padlock off and drops it in the coat pocket
            float take = CineKit.S(t, BreakInTimeline.PickEnd + 0.1f, BreakInTimeline.PickEnd + 0.25f);
            if (take > 0f)
            {
                float out1 = CineKit.S(t, BreakInTimeline.PickEnd + 0.3f, BreakInTimeline.LockOut - 0.05f);
                Vector3 lockAt = _g.Local(BreakInProps.LockPos);
                Vector3 pocket = root(h).TransformPoint(new Vector3(0.24f, 0.62f, 0.05f));
                Vector3 hand = Vector3.Lerp(lockAt + _g.LocalDir(new Vector3(0f, 0.01f, -0.02f)), pocket, out1);
                var b = p;
                b.SolveArm(0, R(hand), new Vector3(1f, -0.6f, -0.4f));
                CharacterPose.LerpArm(ref p, b, 0, take * (1f - CineKit.S(t, BreakInTimeline.LockOut - 0.1f, BreakInTimeline.LockOut)));
            }
            return p;
        }

        static Transform root(Hider h) => h.P.transform;

        /// <summary>The click of the shoulder lamp (left hand to the right shoulder), the light comes on.</summary>
        CharacterPose Lamp(Hider h, CharacterPose p, float t)
        {
            float k = CineKit.S(t, h.LampAt - 0.4f, h.LampAt - 0.05f) * (1f - CineKit.S(t, h.LampAt + 0.1f, h.LampAt + 0.45f));
            return BreakInPoses.LampClick(p, k);
        }

        CharacterPose Gesture(Hider h, CharacterPose p, float t)
        {
            // the picker waves the others in once the shutter sits on the plank
            if (h.Picker && _cast.Count > 1)
            {
                float b = CineKit.S(t, 5.95f, 6.15f) * (1f - CineKit.S(t, 6.7f, 6.95f));
                if (b > 0f) p = BreakInPoses.Beckon(p, t, b);
            }
            if (h.Gesture == GNone || t < h.GestureAt - 0.3f || t > h.GestureAt + h.GestureLen + 0.3f || t >= h.StartleAt) return p;
            float k = CineKit.S(t, h.GestureAt - 0.25f, h.GestureAt) * (1f - CineKit.S(t, h.GestureAt + h.GestureLen - 0.05f, h.GestureAt + h.GestureLen + 0.25f));
            switch (h.Gesture)
            {
                case GBeckon: return BreakInPoses.Beckon(p, t, k);
                case GShh: return BreakInPoses.Shh(p, k);
                case GShrug: return BreakInPoses.Shrug(p, k);
                case GPoint:
                    // the direction is in gate space: into the body's frame
                    Vector3 d = h.P.transform.InverseTransformDirection(_g.LocalDir(h.GestureDir));
                    return BreakInPoses.Point(p, d.x < 0f ? 1 : 0, d, k);
            }
            return p;
        }
    }
}
