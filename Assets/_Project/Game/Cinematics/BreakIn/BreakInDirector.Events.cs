using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>The sounds and the one-off moments of the film, each at its time on the clock (the kill's: BreakInDirector.Kill.cs).</summary>
    public sealed partial class BreakInDirector
    {
        float _nextStep, _nextRun, _evFrom, _evTo;

        /// <summary>The clock went over <paramref name="x"/> this frame (not after a jump of the clock: a late start plays no backlog).</summary>
        bool At(float x) => _evFrom < x && _evTo >= x && _evTo - x < 0.5f;

        void Events(float from, float to)
        {
            _evFrom = from;
            _evTo = to;
            int n = _cast.Count;
            if (At(BreakInTimeline.PickStart)) Snd(BreakInSounds.Picking, 0.75f, BreakInTimeline.PickStart);
            if (At(BreakInTimeline.PickEnd)) Snd(BreakInSounds.LockOpen, 1f, BreakInTimeline.PickEnd);
            if (At(BreakInTimeline.PickEnd + 0.3f)) Snd(BreakInSounds.Jingle, 0.6f, BreakInTimeline.PickEnd + 0.3f);
            PlankTimes(out _, out _, out float grab, out _, out _);
            if (At(grab)) Snd(BreakInSounds.Knock, 0.55f, grab);
            if (At(BreakInTimeline.Heave)) Snd(VanSounds.ShutterLift, 0.95f, BreakInTimeline.Heave);
            if (At(BreakInTimeline.HeaveTop)) Snd(CineSounds.Rattle, 0.3f, BreakInTimeline.HeaveTop);
            if (At(BreakInTimeline.WedgeAt(n) + 0.12f)) Snd(BreakInSounds.Wedge, 0.85f, BreakInTimeline.WedgeAt(n) + 0.12f);
            if (At(BreakInTimeline.Settle(n))) Snd(BreakInSounds.Settle, 0.9f, BreakInTimeline.Settle(n));
            if (At(9.2f)) Snd(CineSounds.Drone, 0.35f, 9.2f);
            int clicks = 0;
            foreach (var h in _cast)
                if (At(h.LampAt) && clicks++ < 3) Snd(BreakInSounds.LampClick, 0.45f, h.LampAt);
            if (to > 6.4f && to < 13.2f && to >= _nextStep)
            {
                _nextStep = to + 0.16f + 0.12f * Mathf.PerlinNoise(to * 3f, 0.7f);
                Snd(VanSounds.Step, 0.12f + 0.08f * Mathf.PerlinNoise(to * 5f, 0.1f), to);
            }
            KillEvents();
            // everybody running off: recorded running steps, two or three feet at a time, fading out
            float sc = BreakInTimeline.Scatter + 0.05f;
            if (n > 1)
            {
                if (CineSounds.Footstep(true) == null) { if (At(sc)) Snd(BreakInSounds.Run, 0.75f, sc); }
                else if (to >= sc && to < sc + 2.6f && to >= _nextRun)
                {
                    _nextRun = to + 0.09f + 0.05f * Mathf.PerlinNoise(to * 4f, 0.3f);
                    float fade = 1f - (to - sc) / 2.6f;
                    Snd(CineSounds.Footstep(true), (0.3f + 0.2f * Mathf.PerlinNoise(to * 7f, 0.5f)) * fade, to);
                }
            }
            // the killer's steps: off the body to the plank, then along the shut gate to the box
            for (float s = PlankWalk + 0.3f; s < PlankArrive; s += 0.48f)
                if (At(s)) Snd(VanSounds.Step, 0.32f, s);
            if (At(BreakInTimeline.Kick)) { Snd(BreakInSounds.Kick, 1f, BreakInTimeline.Kick); Snd(BreakInSounds.Clatter, 0.8f, BreakInTimeline.Kick); }
            if (At(BreakInTimeline.DropStart)) Snd(CineSounds.Rattle, 0.7f, BreakInTimeline.DropStart);
            if (At(BreakInTimeline.Impact - CineSounds.SlamHitInClip)) Snd(CineSounds.Slam, 1f, BreakInTimeline.Impact - CineSounds.SlamHitInClip);
            if (At(BreakInTimeline.Impact))
            {
                // the van outside: its lamps would shine through the shut shutter (lights have no walls)
                if (_van != null) { _van.Head = false; _van.Tail = false; _van.Brake = false; }
                CineFx.DustBurst(_g.Local(new Vector3(0f, 0f, 0.15f)), _g.LocalDir(Vector3.right), _g.LocalDir(Vector3.forward), ExitGate.HalfW);
                CineFx.ImpactSparks(_g);
                CineFx.FlickerLamps(_g.transform.position, 30f, 0.9f);
                CineFx.Flash(transform, _g.Local(new Vector3(0f, 0.4f, 0.6f)), new Color(1f, 0.85f, 0.65f), 6f, 2.2f, 0.18f);
            }
            if (At(BreakInTimeline.Impact + 0.12f)) Snd(CineSounds.Buzz, 0.3f, BreakInTimeline.Impact + 0.12f);
            for (float s = BoxWalk + 0.3f; s < ArriveAt - 0.1f; s += 0.46f)
                if (At(s)) Snd(VanSounds.Step, 0.35f, s);
            // the old intro's lever and laugh
            float L(float tau) => BreakInTimeline.LeverBase + tau;
            if (At(L(IntroTimeline.PullEnd))) Snd(CineSounds.Clack, 0.95f, L(IntroTimeline.PullEnd));
            if (At(L(IntroTimeline.Snap - CineSounds.SnapCrackInClip))) Snd(CineSounds.Snap, 1f, L(IntroTimeline.Snap - CineSounds.SnapCrackInClip));
            if (At(L(IntroTimeline.Snap))) StubSnapFx.Play(_g.StubWorld, _g.LocalDir(new Vector3(-0.55f, 0.35f, 0.75f)));
            if (At(L(IntroTimeline.LaughStart))) Snd(CineSounds.Laugh(_laughVariant), 1f, L(IntroTimeline.LaughStart));
        }

        void Snd(AudioClip c, float vol, float at)
        {
            if (c == null) return;
            CineSounds.Play(c, vol);
            CineRecorder.LogSound(c, vol, at);
        }
    }
}
