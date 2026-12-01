using System.Collections.Generic;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>The lamps (a real light for the first ten, a faint beam for all), the shot lights, the props, the sounds.</summary>
    public sealed partial class BreakInDirector
    {
        Light _key, _fill, _overhead, _groupFill, _gateFill, _camFill, _lockFill;
        static Mesh _coneMesh;
        Material _coneMat;
        float _nextStep, _nextRun;
        /// <summary>The lens last frame (the beams hide when it is inside them).</summary>
        Vector3 _camPos;

        void BuildLamps()
        {
            _coneMat = new Material(FxUtil.Unlit) { name = "BI_Beam", color = new Color(1f, 0.93f, 0.78f, 1f) };
            foreach (var h in _cast)
            {
                h.Lamp = ShoulderLamp.Attach(h.P.Body);
                if (h.Lamp == null) continue;
                if (h.Local) h.Lamp.SetFirstPerson(true); // not in front of the own eyes while in first person
                var lt = h.Lamp.transform;
                if (h.Index < 10 || h.Local)
                {
                    var l = new GameObject("BI_LampLight").AddComponent<Light>();
                    l.transform.SetParent(lt, false);
                    l.transform.localPosition = new Vector3(0f, 0f, 0.08f);
                    l.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
                    l.type = LightType.Spot;
                    l.spotAngle = 52f;
                    l.innerSpotAngle = 22f;
                    l.range = 13f;
                    l.color = new Color(1f, 0.93f, 0.8f);
                    l.intensity = 0f;
                    l.shadows = h.Index < 2 ? LightShadows.Soft : LightShadows.None;
                    l.enabled = false;
                    h.Beam = l;
                }
                var cone = new GameObject("BI_Beam");
                cone.layer = h.P.gameObject.layer;
                cone.transform.SetParent(lt, false);
                cone.transform.localPosition = new Vector3(0f, 0f, 0.08f);
                cone.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
                cone.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
                cone.transform.localScale = Vector3.one;
                var r = cone.AddComponent<MeshRenderer>();
                r.sharedMaterial = _coneMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.enabled = false;
                h.Cone = r;
            }
        }

        /// <summary>
        /// The beam in the dusty air: three open cones along +Z (4 m) nested inside each other, each faint and fading to
        /// nothing at its end, so the middle is denser than the edge (one cone alone reads as a flat grey triangle).
        /// </summary>
        static Mesh ConeMesh()
        {
            if (_coneMesh != null) return _coneMesh;
            const int seg = 20, rings = 7;
            float[] widths = { 0.38f, 0.7f, 1.05f };
            float[] alphas = { 0.014f, 0.009f, 0.005f };
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tri = new List<int>();
            for (int layer = 0; layer < widths.Length; layer++)
            {
                int o = v.Count;
                for (int r = 0; r <= rings; r++)
                {
                    float k = r / (float)rings;
                    float rad = Mathf.Lerp(0.03f, widths[layer], k), z = 4f * k;
                    float a = alphas[layer] * Mathf.Pow(1f - k, 1.4f) * Mathf.Min(1f, k * 6f + 0.2f);
                    for (int sIdx = 0; sIdx < seg; sIdx++)
                    {
                        float ang = sIdx * Mathf.PI * 2f / seg;
                        v.Add(new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, z));
                        c.Add(new Color(1f, 1f, 1f, a));
                    }
                }
                for (int r = 0; r < rings; r++)
                    for (int sIdx = 0; sIdx < seg; sIdx++)
                    {
                        int a0 = o + r * seg + sIdx, a1 = o + r * seg + (sIdx + 1) % seg, b0 = a0 + seg, b1 = a1 + seg;
                        tri.Add(a0); tri.Add(b0); tri.Add(a1);
                        tri.Add(a1); tri.Add(b0); tri.Add(b1);
                    }
            }
            _coneMesh = new Mesh { name = "BI_BeamCone" };
            _coneMesh.SetVertices(v);
            _coneMesh.SetColors(c);
            _coneMesh.SetTriangles(tri, 0);
            _coneMesh.RecalculateBounds();
            return _coneMesh;
        }

        void UpdateLamps(float t)
        {
            foreach (var h in _cast)
            {
                if (h.Lamp == null) continue;
                float u = t - h.LampAt;
                // on with the click, a stutter of the old batteries
                bool on = u >= 0f && !(u > 0.06f && u < 0.13f) && !(u > 0.2f && u < 0.24f);
                bool gone = t > BreakInTimeline.ShotL0 + 0.3f; // the group ran off: their lamps out of the picture
                h.Lamp.SetOn(on && !gone);
                if (h.Beam != null)
                {
                    h.Beam.enabled = on && !gone;
                    h.Beam.intensity = on ? 2.1f * Mathf.Min(1f, u / 0.05f) : 0f;
                }
                if (h.Cone != null)
                {
                    // not when the lens is in (or right at the edge of) the beam: its inside would fill the screen
                    Vector3 lens = h.Cone.transform.position, axis = h.Cone.transform.forward;
                    Vector3 toCam = _camPos - lens;
                    float along = Vector3.Dot(toCam, axis);
                    bool inBeam = along > -0.3f && along < 4.6f && (toCam - axis * along).magnitude < 0.3f + 0.32f * Mathf.Max(0f, along);
                    h.Cone.enabled = on && !gone && !inBeam && !(h.Local && t < BreakInTimeline.FirstPersonEnd);
                }
            }
        }

        Light NewLight(string n, LightType type, Color c, float range, float angle, LightShadows shadows)
        {
            var l = new GameObject(n).AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = type;
            l.color = c;
            l.range = range;
            if (type == LightType.Spot) l.spotAngle = angle;
            l.shadows = shadows;
            l.intensity = 0f;
            return l;
        }

        void BuildLights()
        {
            _key = NewLight("BI_Key", LightType.Spot, new Color(0.78f, 0.86f, 1f), 9f, 55f, LightShadows.Soft);
            _fill = NewLight("BI_Fill", LightType.Point, new Color(0.55f, 0.6f, 0.75f), 5f, 0f, LightShadows.None);
            _overhead = NewLight("BI_Overhead", LightType.Spot, new Color(0.92f, 0.95f, 1f), 8f, 95f, LightShadows.Soft);
            _overhead.transform.SetPositionAndRotation(_g.Local(new Vector3(-0.6f, 2.95f, 2.4f)),
                Quaternion.LookRotation(_g.Local(new Vector3(-0.4f, 0.6f, 0f)) - _g.Local(new Vector3(-0.6f, 2.95f, 2.4f))));
            _groupFill = NewLight("BI_GroupFill", LightType.Point, new Color(0.5f, 0.57f, 0.75f), 9f, 0f, LightShadows.None);
            // the arrival's light on the shutter (the same place and colour: no jump at the cut), and a little warm
            // bounce from the van's headlamps on the lock and the hands
            _gateFill = NewLight("BI_GateFill", LightType.Point, new Color(0.75f, 0.8f, 1f), 9f, 0f, LightShadows.None);
            _gateFill.transform.position = _g.Local(new Vector3(-4.2f, 1.4f, -1.6f));
            _lockFill = NewLight("BI_LockFill", LightType.Point, new Color(1f, 0.84f, 0.62f), 3.2f, 0f, LightShadows.None);
            _lockFill.transform.position = _g.Local(new Vector3(-2.2f, 1.6f, -1.9f));
            _camFill = NewLight("BI_CamFill", LightType.Point, new Color(0.62f, 0.66f, 0.8f), 12f, 0f, LightShadows.None);
        }

        void UpdateLights(float t)
        {
            int shot = ShotOf(t);
            float tau = BreakInTimeline.Tau(t);
            // a dim cold fill riding over the group inside (the lamps do the rest)
            _groupFill.transform.position = GroupCentre(true) + Vector3.up * 3.2f;
            _groupFill.intensity = shot >= 1 && shot <= 7 && shot != 4 && shot != 5 ? 0.45f : 0f;
            if (shot >= 10) _groupFill.intensity = 0f;
            _gateFill.intensity = shot == 0 || shot >= 10 ? 0.8f : 0f;
            _lockFill.intensity = shot == 0 ? 0.7f * (1f - CineKit.S(t, BreakInTimeline.Grab, BreakInTimeline.HeaveTop)) : 0f;
            // a soft light from the lens side on the group shots (their lamps point at us: faces otherwise black)
            bool group = shot == 2 || shot == 3 || shot == 6 || shot == 7;
            _camFill.intensity = group ? 0.9f : 0f;
            if (group) _camFill.transform.position = _cam.transform.position + Vector3.up * 1.2f + (GroupCentre(true) - _cam.transform.position).normalized * 1.5f;
            Vector3 chest = _killer.transform.position + Vector3.up * 1.2f;
            Vector3 keyFrom = chest, keyAt = chest;
            float key = 0f;
            if (shot == 4 || shot == 5)
            {
                // the killer: only a hard cold edge from the street side, the rest of him in the dark
                keyFrom = _g.Local(new Vector3(_plankX - _side * 1.4f, 2.4f, 1.6f));
                key = shot == 4 ? 1.5f : 1.4f;
            }
            else if (shot >= 8)
            {
                keyFrom = tau < IntroTimeline.ShotC ? _g.Local(new Vector3(ExitGate.BoxPos.x + 1.6f, 2.4f, 2.6f)) : LaughCamPos + Vector3.up * 1.6f;
                if (tau >= IntroTimeline.ShotB && tau < IntroTimeline.ShotC)
                {
                    keyFrom = _g.Local(new Vector3(ExitGate.BoxPos.x - 0.9f, 2.3f, 1.5f));
                    keyAt = Vector3.Lerp(_g.KnobWorld, chest, 0.5f);
                }
                key = shot >= 10 ? 0f : tau < IntroTimeline.ShotD ? (tau < IntroTimeline.ShotC ? 1.4f : 1.8f) : 0.5f;
            }
            _key.transform.SetPositionAndRotation(keyFrom, Quaternion.LookRotation(keyAt - keyFrom + Vector3.down * 0.01f));
            _key.intensity = key;
            _fill.transform.position = chest + _g.LocalDir(new Vector3(-0.8f, 0.4f, 1.4f));
            _fill.intensity = shot >= 8 && shot < 10 ? 0.45f : 0f;
            float flick = 1f;
            if (t > BreakInTimeline.Impact && t < BreakInTimeline.Impact + 0.9f)
                flick = Mathf.PerlinNoise(t * 23f, 0.3f) > 0.45f ? 1.25f : 0.08f;
            _overhead.intensity = (shot >= 5 && shot < 10 ? 1.5f : 0f) * flick;
            // the box lamp: green while the gate works, red and blinking from the click of the lever
            if (tau >= IntroTimeline.PullEnd) _g.SetLamp(true, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 6f)));
        }

        // ================================================================ props and the gate

        void UpdateProps(float t)
        {
            int n = _cast.Count;
            _g.SetOpen(BreakInTimeline.Open(t, n));
            float tau = BreakInTimeline.Tau(t);
            _g.SetLever(tau > 0f ? IntroTimeline.Lever(tau) : 0f);
            _g.SetBroken(tau >= IntroTimeline.Snap);
            if (t < BreakInTimeline.Impact) _g.StreetLightOverride = 1f;
            else if (_g.StreetLightOverride >= 0f) _g.StreetLightOverride = -1f;
            _props.ShowPicks(t > BreakInTimeline.PickStart - 0.2f && t < BreakInTimeline.PickEnd + 0.15f);
            float pop = CineKit.S(t, BreakInTimeline.PickEnd, BreakInTimeline.PickEnd + 0.05f);
            if (t < BreakInTimeline.PickEnd + 0.22f || _cast.Count == 0) _props.SetLock(pop, false);
            else if (t < BreakInTimeline.LockOut - 0.05f)
            {
                var picker = _cast[0].P.Body;
                _props.HoldLock(picker.ElbowRight.TransformPoint(CharacterPose.HandLocal + new Vector3(0f, -0.03f, 0f)), picker.ElbowRight.rotation);
            }
            else _props.SetLock(1f, true);
            PlankAt(t, out var foot, out var top);
            _props.SetPlank(_g.Local(foot), _g.Local(top));
        }

        // ================================================================ sounds and moments

        void Events(float from, float to)
        {
            bool At(float x) => from < x && to >= x && to - x < 0.5f;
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
            // creeping up: a few quiet recorded steps (the synthesised creep only without the footstep library)
            if (CineSounds.Footstep(false) != null)
            {
                foreach (float s in new[] { 15.3f, 15.75f, 16.2f, 16.9f, 17.35f })
                    if (At(s)) Snd(VanSounds.Step, 0.3f, s);
            }
            else
            {
                if (At(15.3f)) Snd(BreakInSounds.Creep, 0.45f, 15.3f);
                if (At(16.9f)) Snd(BreakInSounds.Creep, 0.55f, 16.9f);
            }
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
            // everybody running off: recorded running steps, two or three feet at a time, fading out
            float sc = BreakInTimeline.Scatter + 0.05f;
            if (CineSounds.Footstep(true) == null) { if (At(sc)) Snd(BreakInSounds.Run, 0.75f, sc); }
            else if (to >= sc && to < sc + 2.4f && to >= _nextRun)
            {
                _nextRun = to + 0.09f + 0.05f * Mathf.PerlinNoise(to * 4f, 0.3f);
                float fade = 1f - (to - sc) / 2.4f;
                Snd(CineSounds.Footstep(true), (0.3f + 0.2f * Mathf.PerlinNoise(to * 7f, 0.5f)) * fade, to);
            }
            if (At(BreakInTimeline.ShotL0 + 0.15f)) Snd(VanSounds.Step, 0.35f, BreakInTimeline.ShotL0 + 0.15f);
            if (At(BreakInTimeline.ShotL0 + 0.6f)) Snd(VanSounds.Step, 0.35f, BreakInTimeline.ShotL0 + 0.6f);
            // the old intro's lever and laugh
            float L(float tau) => BreakInTimeline.LeverBase + tau;
            if (At(L(IntroTimeline.PullEnd))) Snd(CineSounds.Clack, 0.95f, L(IntroTimeline.PullEnd));
            if (At(L(IntroTimeline.Snap - CineSounds.SnapCrackInClip))) Snd(CineSounds.Snap, 1f, L(IntroTimeline.Snap - CineSounds.SnapCrackInClip));
            if (At(L(IntroTimeline.Snap))) StubSnapFx.Play(_g.StubWorld, _g.LocalDir(new Vector3(-0.55f, 0.35f, 0.75f)));
            if (At(L(IntroTimeline.LaughStart))) Snd(CineSounds.Laugh(_laughVariant), 1f, L(IntroTimeline.LaughStart));
        }

        void Snd(AudioClip c, float vol, float at)
        {
            CineSounds.Play(c, vol);
            CineRecorder.LogSound(c, vol, at);
        }
    }
}
