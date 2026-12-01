using HideAndSeek.Game.UI;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    public sealed partial class VanLobbyDirector
    {
        Light _fill, _rim, _key;
        AudioClip _crankClip;
        AudioSource _engine;
        float _idleLogAt = -1f;

        Vector3 C(Vector3 carPoint) => _van.ToWorld(carPoint);

        void UpdateCamera(float t)
        {
            HideMateHead(t);
            float crank = _pack.Crank;
            Vector3 pos, look;
            float fov, shake = 0f;
            if (t < VanLobbyTimeline.ShotB)
            {
                // A: outside, front left: the old van under the paddock lamp, faces in the windows; the owner walks
                // up to the driver's door and opens it. A slow push in.
                float k = CineKit.S(t, 0f, VanLobbyTimeline.ShotB);
                pos = C(Vector3.Lerp(new Vector3(-4.7f, 1.55f, 4.1f), new Vector3(-3.9f, 1.45f, 3.2f), k));
                look = C(Vector3.Lerp(new Vector3(-0.9f, 1.15f, 0.2f), new Vector3(-1.2f, 1.1f, 0.6f), k));
                fov = 42f;
            }
            else if (t < VanLobbyTimeline.ShotC)
            {
                // B: closer outside at the driver's door: he climbs in, sits, leans out, slams it - the van rocks.
                float k = CineKit.S(t, VanLobbyTimeline.ShotB, VanLobbyTimeline.ShotC);
                pos = C(Vector3.Lerp(new Vector3(-3.0f, 1.3f, 2.45f), new Vector3(-2.75f, 1.25f, 2.2f), k));
                look = C(Vector3.Lerp(new Vector3(-0.95f, 1.18f, 0.7f), new Vector3(-0.8f, 1.12f, 0.72f), k));
                fov = 44f;
                shake = Slam(t) * 0.5f;
            }
            else if (t < VanLobbyTimeline.ShotD)
            {
                // C: low outside on the driver's side: the van still rocking, rust flaking off the sill.
                float k = CineKit.S(t, VanLobbyTimeline.ShotC, VanLobbyTimeline.ShotD);
                pos = C(Vector3.Lerp(new Vector3(-3.1f, 0.48f, 3.2f), new Vector3(-2.8f, 0.5f, 2.9f), k));
                look = C(new Vector3(-0.9f, 0.62f, 0.45f));
                fov = 40f;
                shake = Slam(t) * 0.4f;
            }
            else if (t < VanLobbyTimeline.ShotE)
            {
                // D: the key - his hand comes in, turns it on (the dash lights), then to start.
                float k = CineKit.S(t, VanLobbyTimeline.ShotD, VanLobbyTimeline.ShotE);
                // the front passenger's eyes (its head hidden for the shot): the driver leans to the key and turns
                // it, the dash lights come on, then the starter
                Vector3 key = VanModel.KeyPoint;
                var mate = Passenger();
                if (mate != null)
                {
                    var head = mate.P.Body.Head;
                    pos = head.position + head.rotation * new Vector3(0f, 0.26f, 0.1f);
                }
                else pos = C(new Vector3(0.42f, 1.62f - VanModel.SeatDrop, 0.82f));
                look = C(Vector3.Lerp(key + new Vector3(0.0f, 0.06f, -0.06f), new Vector3(-0.44f, 1.45f - VanModel.SeatDrop, 0.95f), 0.32f));
                fov = 56f;
                shake = _rig.Crank * 0.25f;
            }
            else if (t < VanLobbyTimeline.ShotF(crank))
            {
                // E: from the dash, looking back at everybody while the starter grinds; the lights pulse.
                float k = CineKit.S(t, VanLobbyTimeline.ShotE, VanLobbyTimeline.ShotF(crank));
                // high up at the windscreen's top edge (beside the mirror), down the van over the heads
                pos = C(Vector3.Lerp(new Vector3(0.0f, 1.945f - VanModel.RoofDrop, 0.74f), new Vector3(0.0f, 1.94f - VanModel.RoofDrop, 0.7f), k));
                look = C(new Vector3(0.0f, 1.0f, -2.0f));
                fov = 80f;
                shake = _rig.Crank * 0.35f;
            }
            else if (t < VanLobbyTimeline.ShotG(crank))
            {
                // F: low at the back by the exhaust: it catches - a black puff, the van shudders, tail lamps on.
                pos = C(new Vector3(-2.45f, 0.45f, -1.75f));
                look = C(new Vector3(-0.62f, 0.33f, -2.62f));
                fov = 44f;
                shake = Mathf.Clamp01(1f - (t - VanLobbyTimeline.CatchAt(crank)) * 2f) * 0.5f;
            }
            else
            {
                // G: wide from the front left, headlamps on, a rough idle, one blip of the throttle, fade out.
                float k = CineKit.S(t, VanLobbyTimeline.ShotG(crank), Length);
                pos = C(Vector3.Lerp(new Vector3(-4.4f, 1.15f, 6.6f), new Vector3(-4.9f, 1.3f, 7.3f), k));
                look = C(new Vector3(0f, 0.95f, 0.3f));
                fov = 40f;
            }
            _cam.LookAt(pos, look, fov);
            _cam.ShakeAmount = shake;
            _cam.Bars = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((Length - t) / 0.35f + 0.6f);
            float fadeIn = 1f - Mathf.Clamp01(t / 0.35f);
            float fadeOut = Mathf.Clamp01((t - VanLobbyTimeline.FadeAt(crank)) / (Length - VanLobbyTimeline.FadeAt(crank) - 0.05f));
            _cam.Fade = Mathf.Max(fadeIn, fadeOut);
        }

        Rider _hiddenMate;

        /// <summary>The front passenger (seat 1), whose eyes film the key; its head is hidden during that shot only.</summary>
        Rider Passenger()
        {
            foreach (var r in _riders) if (r.Seat == 1) return r;
            return null;
        }

        void HideMateHead(float t)
        {
            bool want = t >= VanLobbyTimeline.ShotD && t < VanLobbyTimeline.ShotE;
            var mate = Passenger();
            if (mate == null) return;
            if (want && _hiddenMate == null) { mate.P.Body.SetHeadHidden(true); _hiddenMate = mate; }
            else if (!want && _hiddenMate != null) { _hiddenMate.P.Body.SetHeadHidden(false); _hiddenMate = null; }
        }

        /// <summary>Camera kick of the door slam.</summary>
        static float Slam(float t) => t > VanLobbyTimeline.SlamHit ? Mathf.Exp(-(t - VanLobbyTimeline.SlamHit) * 5f) : 0f;

        void BuildLights()
        {
            // a soft warm fill inside the cabin (the dome lamp alone leaves the faces black) and a cold rim outside
            _fill = new GameObject("VanFill").AddComponent<Light>();
            _fill.transform.SetParent(transform, false);
            _fill.type = LightType.Point;
            _fill.range = 4.6f;
            _fill.color = new Color(1f, 0.83f, 0.62f);
            _fill.shadows = LightShadows.None;
            _rim = new GameObject("VanRim").AddComponent<Light>();
            _rim.transform.SetParent(transform, false);
            _rim.type = LightType.Spot;
            _rim.spotAngle = 70f;
            _rim.range = 14f;
            _rim.color = new Color(0.62f, 0.72f, 1f);
            _rim.intensity = 0.9f;
            _rim.shadows = LightShadows.None;
            // a warm key from up front-left for the outside shots (the paddock lamp alone leaves the van black)
            _key = new GameObject("VanKey").AddComponent<Light>();
            _key.transform.SetParent(transform, false);
            _key.type = LightType.Spot;
            _key.spotAngle = 60f;
            _key.range = 16f;
            _key.color = new Color(1f, 0.9f, 0.76f);
            _key.intensity = 1.7f;
            _key.shadows = LightShadows.Soft;
        }

        void UpdateLights(float t)
        {
            bool inside = t >= VanLobbyTimeline.ShotD && t < VanLobbyTimeline.ShotF(_pack.Crank);
            bool keyShot = t >= VanLobbyTimeline.ShotD && t < VanLobbyTimeline.ShotE;
            _fill.transform.position = keyShot ? C(new Vector3(-0.12f, 1.42f, 0.95f)) : C(new Vector3(0.05f, 1.75f - VanModel.RoofDrop, -0.6f));
            float pulse = VanLobbyTimeline.Cranking(_pack.Crank, t) ? 0.45f + 0.55f * Pulse(t) : 1f;
            _fill.intensity = (inside ? 1.1f : 0.25f) * pulse;
            Vector3 rimFrom = C(new Vector3(3.5f, 4.2f, -3.5f));
            _rim.transform.SetPositionAndRotation(rimFrom, Quaternion.LookRotation(C(new Vector3(0f, 1f, 0.5f)) - rimFrom));
            _rim.enabled = !inside;
            Vector3 keyFrom = C(new Vector3(-4.2f, 4.4f, 3.4f));
            _key.transform.SetPositionAndRotation(keyFrom, Quaternion.LookRotation(C(new Vector3(-0.3f, 0.9f, 0.2f)) - keyFrom));
            _key.enabled = !inside;
        }

        /// <summary>One-off moments between the previous and this frame's time.</summary>
        void Events(float from, float to)
        {
            float crank = _pack.Crank;
            bool At(float x) => from < x && to >= x && to - x < 0.5f;
            if (At(0.25f) || At(0.62f) || At(0.98f)) Snd(VanSounds.Step, 0.35f, to);
            if (At(VanLobbyTimeline.DoorOpen - 0.04f)) Snd(VanSounds.Latch, 0.8f, VanLobbyTimeline.DoorOpen - 0.04f);
            if (At(VanLobbyTimeline.DoorOpen + 0.03f)) Snd(VanSounds.Creak, 0.75f, VanLobbyTimeline.DoorOpen + 0.03f);
            if (At(VanLobbyTimeline.StepIn + 0.12f))
            {
                Snd(VanSounds.Squeak, 0.7f, VanLobbyTimeline.StepIn + 0.12f);
                _rig.Kick(new Vector3(-0.85f, 0.5f, 0.9f), new Vector3(0f, -0.55f, 0f));
            }
            if (At(VanLobbyTimeline.Seated - 0.12f))
            {
                Snd(VanSounds.Squeak, 0.45f, VanLobbyTimeline.Seated - 0.12f);
                _rig.Kick(new Vector3(-0.44f, 0.7f, 0.8f), new Vector3(0f, -0.4f, 0f));
            }
            if (At(VanLobbyTimeline.SlamHit - 0.01f))
            {
                Snd(VanSounds.Slam, 1f, VanLobbyTimeline.SlamHit - 0.01f);
                _rig.Kick(new Vector3(-1.0f, 1.0f, 1.0f), new Vector3(1.5f, -0.35f, 0f));
                VanFx.RustFlakes(C(new Vector3(-1.02f, 0.4f, 1.0f)), _van.ToWorldDir(Vector3.left), 26);
                foreach (var r in _riders) if (r != _owner) r.Flinch = 0.8f + 0.2f * (float)_rng.NextDouble();
            }
            if (At(VanLobbyTimeline.KeyOn - 0.3f)) Snd(VanSounds.Jingle, 0.5f, VanLobbyTimeline.KeyOn - 0.3f);
            if (At(VanLobbyTimeline.KeyOn)) Snd(VanSounds.Click, 0.8f, VanLobbyTimeline.KeyOn);
            if (At(VanLobbyTimeline.CrankStart)) Snd(_crankClip, 1f, VanLobbyTimeline.CrankStart);
            if (At(VanLobbyTimeline.CatchAt(crank) + 0.4f) && VanSounds.Cheer != null) Snd(VanSounds.Cheer, 0.6f, VanLobbyTimeline.CatchAt(crank) + 0.4f);
            if (At(VanLobbyTimeline.CatchAt(crank)))
            {
                Snd(VanSounds.Catch, 1f, VanLobbyTimeline.CatchAt(crank));
                _rig.Kick(new Vector3(0f, 0.6f, 1.6f), new Vector3(-0.5f, 0.35f, 0f));
                VanFx.Exhaust(_rig).Burst(1f);
                StartEngine(VanLobbyTimeline.CatchAt(crank) + 1.2f);
                int a = _rng.Next(1, _riders.Count), b = _rng.Next(1, _riders.Count);
                foreach (var r in _riders) if (r != _owner && (r.Seat == a || r.Seat == b || _riders.Count <= 3)) r.Cheer = 1f;
            }
            if (At(VanLobbyTimeline.RevAt(crank)))
            {
                Snd(VanSounds.Rev, 0.9f, VanLobbyTimeline.RevAt(crank));
                VanFx.Exhaust(_rig).Burst(0.7f);
            }
        }

        void Snd(AudioClip c, float vol, float at)
        {
            CineSounds.Play(c, vol);
            CineRecorder.LogSound(c, vol, at);
        }

        // ---------------------------------------------------------------- the idle loop

        void StartEngine(float at)
        {
            if (_engine != null) return;
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = VanSounds.Idle;
            _engine.loop = true;
            _engine.spatialBlend = 0f;
            _engine.volume = 0f;
            _engine.Play();
            _idleLogAt = at;
        }

        void UpdateEngineSound(float t)
        {
            if (_engine == null) return;
            float since = t - VanLobbyTimeline.CatchAt(_pack.Crank);
            _engine.volume = Mathf.Clamp01((since - 0.9f) / 0.4f) * 0.75f * (1f - Mathf.Clamp01((t - VanLobbyTimeline.FadeAt(_pack.Crank)) / 0.6f) * 0.6f);
            _engine.pitch = 1f;
            if (CineRecorder.Logging && _idleLogAt >= 0f && t >= _idleLogAt)
            {
                CineRecorder.LogSound(VanSounds.Idle, 0.7f, _idleLogAt);
                _idleLogAt += VanSounds.Idle.length;
            }
        }

        void StopEngine()
        {
            if (_engine != null) _engine.Stop();
        }
    }

    /// <summary>Black over everything until the loading screen is up (or a few seconds pass, then it fades away).</summary>
    public sealed class CineHoldBlack : MonoBehaviour
    {
        UnityEngine.UI.Image _img;
        float _t, _max, _fade = -1f;

        public static void Show(float maxSeconds)
        {
            var canvas = HideAndSeek.Game.UI.UiKit.CreateCanvas("CineHoldBlack", 418);
            Object.DontDestroyOnLoad(canvas.gameObject);
            var h = canvas.gameObject.AddComponent<CineHoldBlack>();
            h._img = HideAndSeek.Game.UI.UiKit.Image("Black", canvas.transform, Color.black);
            h._img.rectTransform.Stretch();
            h._img.raycastTarget = false;
            h._max = maxSeconds;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_fade < 0f && (HideAndSeek.Game.UI.LoadingScreen.Visible && _t > 0.2f))
            {
                Destroy(gameObject);
                return;
            }
            if (_fade < 0f && _t > _max) _fade = 0f;
            if (_fade >= 0f)
            {
                _fade += Time.unscaledDeltaTime;
                _img.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(_fade / 0.5f));
                if (_fade > 0.5f) Destroy(gameObject);
            }
        }
    }
}
