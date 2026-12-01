using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The getaway film's camera and lights. Shots: A the street behind the van (the sprint, the last one out of the
    /// gate), A2 along the van's sliding-door side (diving in, the door slammed), B the key, C from the windscreen
    /// back over the scared faces while it cranks, D between the front seats out through the windscreen into the
    /// dark gate (the killer in the flaring lamps), F wide from across the street (backing out, the killer at the
    /// line), G low on the street (it lurches off and crawls towards us screaming), H inside, out of the left windows
    /// at the driveway falling behind, I high across the street (the van off down it, the killer left at the line).
    /// </summary>
    public sealed partial class GetawayDirector
    {
        Light _fill, _key, _gateFill;
        Vector3 _smoothLook;
        Rider _hiddenHead;

        void UpdateCamera(float t, float dt)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank);
            float c0 = GetawayTimeline.CrankStart + 0.45f, sd = GetawayTimeline.ShotD(crank), sf = GetawayTimeline.ShotF(crank);
            float sg = GetawayTimeline.ShotG(crank), sh = GetawayTimeline.ShotH(crank), si = GetawayTimeline.ShotI(crank);
            Vector3 pos, look, van = _van.transform.position;
            float fov, shake = 0f;
            bool cut = false;
            HideHead(t >= GetawayTimeline.ShotB && t < c0);
            if (t < 1.75f)
            {
                float k = CineKit.S(t, 0f, 1.75f);
                pos = G(Vector3.Lerp(new Vector3(-3.6f, 1.4f, -14.6f), new Vector3(-3.1f, 1.35f, -13.8f), k));
                look = G(new Vector3(1.1f, 1.05f, -4.2f));
                fov = 48f;
                shake = 0.04f;
            }
            else if (t < GetawayTimeline.ShotB)
            {
                cut = Mathf.Abs(t - 1.75f) < 0.06f;
                float k = CineKit.S(t, 1.75f, GetawayTimeline.ShotB);
                pos = G(Vector3.Lerp(new Vector3(3.35f, 1.55f, -10.7f), new Vector3(3.3f, 1.5f, -10.2f), k));
                look = G(new Vector3(2.55f, 1.0f, -3.4f));
                fov = 50f;
                shake = Mathf.Max(0f, 1f - Mathf.Abs(t - GetawayTimeline.SlideShut) * 4f) * 0.5f;
            }
            else if (t < c0)
            {
                // B: the key, in through the driver's window: his hand at the slot, his face over it, the dash lights
                cut = Mathf.Abs(t - GetawayTimeline.ShotB) < 0.06f;
                float kb = CineKit.S(t, GetawayTimeline.ShotB, c0);
                pos = V(Vector3.Lerp(new Vector3(-2.5f, 1.5f, 1.55f), new Vector3(-2.3f, 1.48f, 1.42f), kb));
                look = V(Vector3.Lerp(VanModel.KeyPoint, new Vector3(-0.44f, 1.4f, 0.9f), 0.5f));
                fov = 36f;
                shake = _rig.Crank * 0.25f;
            }
            else if (t < (c0 + sd) * 0.5f)
            {
                // C1: outside, through the left windows: the faces going round, the van shaking with every compression
                cut = Mathf.Abs(t - c0) < 0.06f;
                float k = CineKit.S(t, c0, (c0 + sd) * 0.5f);
                pos = V(Vector3.Lerp(new Vector3(-3.05f, 1.48f, 0.0f), new Vector3(-2.8f, 1.45f, -0.5f), k));
                look = V(new Vector3(0.1f, 1.25f, -0.4f));
                fov = 48f;
                shake = _rig.Crank * 0.2f;
            }
            else if (t < sd)
            {
                // C2: in front of the van, in through the windscreen: him hunched over the key, the others behind
                cut = Mathf.Abs(t - (c0 + sd) * 0.5f) < 0.06f;
                float k = CineKit.S(t, (c0 + sd) * 0.5f, sd);
                pos = V(Vector3.Lerp(new Vector3(0.35f, 1.5f, 3.7f), new Vector3(0.25f, 1.48f, 3.35f), k));
                look = V(new Vector3(-0.1f, 1.25f, 0.1f));
                fov = 46f;
                shake = _rig.Crank * 0.15f;
            }
            else if (t < sf)
            {
                // D: from the dash, out through the cracked windscreen at the dark gate
                cut = Mathf.Abs(t - sd) < 0.06f;
                pos = V(new Vector3(0.06f, 1.44f, 1.02f));
                look = V(new Vector3(0.35f, 1.15f, 9f));
                fov = 64f;
                shake = _rig.Crank * 0.3f + (t > caught ? Mathf.Exp(-(t - caught) * 4f) * 0.55f : 0f);
            }
            else if (t < sg)
            {
                // F: wide from across the street - it backs out, he runs to the line
                cut = Mathf.Abs(t - sf) < 0.06f;
                pos = G(new Vector3(-4.6f, 1.45f, -18.9f));
                Vector3 want = van + Vector3.up * 1.0f;
                if (_killer != null) want = Vector3.Lerp(want, _killer.transform.position + Vector3.up * 1.2f, 0.3f);
                look = Track(want, dt, cut);
                fov = 46f;
            }
            else if (t < sh)
            {
                // G: low on the street, it lurches off and crawls towards us with the engine screaming
                cut = Mathf.Abs(t - sg) < 0.06f;
                float k = CineKit.S(t, sg, sh);
                pos = G(Vector3.Lerp(new Vector3(3.4f, 0.55f, -17.6f), new Vector3(3.6f, 0.6f, -17.9f), k));
                look = Track(_van.ToWorld(new Vector3(0f, 0.8f, 1.2f)), dt, cut);
                fov = 44f;
                shake = 0.06f + (t > GetawayTimeline.FloorIt(crank) ? 0.08f : 0f);
            }
            else if (t < si)
            {
                // H: alongside, riding with it: the faces in the left windows turned back to the garage
                cut = Mathf.Abs(t - sh) < 0.06f;
                float k = CineKit.S(t, sh, si);
                pos = V(Vector3.Lerp(new Vector3(-3.4f, 1.35f, 1.1f), new Vector3(-3.1f, 1.4f, 0.2f), k));
                look = V(new Vector3(0f, 1.3f, -0.6f));
                fov = 50f;
                shake = 0.07f;
            }
            else
            {
                // I: high across the street: the van off down it, him small at the line in the driveway
                cut = Mathf.Abs(t - si) < 0.06f;
                float k = CineKit.S(t, si, Length);
                pos = G(Vector3.Lerp(new Vector3(-9.5f, 3.4f, -22.6f), new Vector3(-9.0f, 3.6f, -22.4f), k));
                Vector3 killer = _killer != null ? _killer.transform.position : G(new Vector3(1.3f, 0f, -5.6f));
                look = Track(Vector3.Lerp(killer, van, 0.55f) + Vector3.up * 1.0f, dt, cut);
                fov = 50f;
            }
            _cam.LookAt(pos, look, fov);
            _cam.ShakeAmount = shake;
            _cam.Bars = Mathf.Clamp01(t / 0.4f);
            float fadeIn = 1f - Mathf.Clamp01(_t / GetawayTimeline.FadeIn);
            float fa = GetawayTimeline.FadeAt(crank);
            float fadeOut = Mathf.Clamp01((t - fa) / (Length - fa - 0.05f));
            _cam.Fade = Mathf.Max(fadeIn, fadeOut);
        }

        /// <summary>A panning look that follows smoothly (snaps on a cut).</summary>
        Vector3 Track(Vector3 want, float dt, bool snap)
        {
            if (snap || _smoothLook == Vector3.zero) _smoothLook = want;
            else _smoothLook = Vector3.Lerp(_smoothLook, want, 1f - Mathf.Exp(-dt * 5f));
            return _smoothLook;
        }

        /// <summary>The front passenger's head is hidden while the camera sits in his place (the key shot).</summary>
        void HideHead(bool want)
        {
            Rider mate = null;
            foreach (var r in _riders) if (r.Seat == 1) mate = r;
            if (mate == null) return;
            if (want && _hiddenHead == null) { mate.P.Body.SetHeadHidden(true); _hiddenHead = mate; }
            else if (!want && _hiddenHead != null) { _hiddenHead.P.Body.SetHeadHidden(false); _hiddenHead = null; }
        }

        // ================================================================ lights

        void BuildLights()
        {
            _fill = NewLight("GetawayFill", LightType.Point, 3.8f, new Color(1f, 0.83f, 0.62f));
            _key = NewLight("GetawayKey", LightType.Point, 10f, new Color(1f, 0.8f, 0.6f));
            _gateFill = NewLight("GetawayGateFill", LightType.Point, 9f, new Color(0.7f, 0.76f, 1f));
            _gateFill.transform.position = G(new Vector3(-2.6f, 2.4f, -7.5f));
            _g.StreetLightOverride = 0.65f;
        }

        Light NewLight(string name, LightType type, float range, Color c)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = type;
            l.range = range;
            l.color = c;
            l.shadows = LightShadows.None;
            l.intensity = 0f;
            return l;
        }

        void UpdateLights(float t)
        {
            float crank = C;
            // the faces in the van: a warm fill inside from the key shot until it pulls away (and in the ride-along)
            bool inside = (t >= GetawayTimeline.ShotB && t < GetawayTimeline.ShotF(crank)) || (t >= GetawayTimeline.ShotH(crank) && t < GetawayTimeline.ShotI(crank));
            bool keyShot = t >= GetawayTimeline.ShotB && t < GetawayTimeline.CrankStart + 0.45f;
            float pulse = GetawayTimeline.Cranking(crank, t) ? 0.4f + 0.6f * Pulse(t) : 1f;
            float c2 = (GetawayTimeline.CrankStart + 0.45f + GetawayTimeline.ShotD(crank)) * 0.5f;
            bool front = t >= c2 && t < GetawayTimeline.ShotD(crank);
            _fill.transform.position = keyShot ? V(new Vector3(-0.1f, 1.45f, 1.0f)) : front ? V(new Vector3(0f, 1.5f, 1.25f)) : V(new Vector3(0.05f, 1.72f - VanModel.RoofDrop, -0.3f));
            _fill.range = front ? 4.6f : 3.8f;
            _fill.intensity = inside ? (keyShot ? 0.8f : front ? 1.7f : 1.1f) * pulse : 0f;
            _fill.enabled = inside;
            // a soft light that rides with the van in the street shots (the street lamps alone leave its side black)
            bool outside = t < 1.75f || t >= GetawayTimeline.ShotF(crank);
            _key.enabled = outside;
            if (outside) _key.transform.position = _van.transform.position + (_cam.transform.position - _van.transform.position).normalized * 3.4f + Vector3.up * 3.6f;
            bool ride = t >= GetawayTimeline.ShotH(crank) && t < GetawayTimeline.ShotI(crank);
            _key.intensity = outside ? (ride ? 1.5f : 0.85f) : 0f;
            if (ride) { _key.enabled = true; _key.transform.position = V(new Vector3(-2.2f, 2.8f, 0.4f)); }
            // the driveway: a cold wash so the runners (and later him at the line) read against the dark
            bool wide = t >= GetawayTimeline.ShotF(crank) && t < GetawayTimeline.ShotG(crank);
            _gateFill.transform.position = wide ? G(new Vector3(0.5f, 3.2f, -10.5f)) : G(new Vector3(-2.6f, 2.4f, -7.5f));
            _gateFill.range = wide ? 13f : 9f;
            _gateFill.intensity = wide ? 1.1f : t < GetawayTimeline.ShotF(crank) ? 0.55f : t >= GetawayTimeline.ShotI(crank) ? 1.0f : 0.45f;
        }
    }
}
