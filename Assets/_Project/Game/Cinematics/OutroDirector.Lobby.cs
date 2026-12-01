using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using HideAndSeek.Game.UI;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The outro after a getaway (1.12): the same winners' row, title and award cards, but in the lobby's paddock in
    /// front of the minibus they got away in - parked in its box next to the lobby, the driver's door and the sliding
    /// door still open, the headlamps on, the engine ticking as it cools. Two work lamps on tripods switch on one after
    /// the other instead of the garage's tubes. The real players are hidden and held meanwhile (MatchManager.Getaway.cs).
    /// The frame: origin off the van's front left corner, +Z away from it (towards the camera), so the van stands
    /// behind the row seen three-quarter from the front.
    /// </summary>
    public sealed partial class OutroDirector
    {
        /// <summary>Frame origin and its +Z (towards the camera) in the van's space.</summary>
        static readonly Vector3 LobbyOrigin = new(-1.35f, 0f, 3.05f);
        const float LobbyTurn = -38f;

        sealed class WorkLamp
        {
            public Light Light;
            public Material Face;
            public float OnAt;
        }

        readonly List<WorkLamp> _lamps = new();
        readonly List<Renderer> _hiddenR = new();
        readonly List<Canvas> _hiddenC = new();
        Light _lobbyKey, _lobbyRim, _lobbyFill, _lobbyVan, _lobbyWall;
        float _tickAt = 2.2f;

        Transform BuildLobbyFrame()
        {
            var van = LobbyVan.Instance;
            var f = new GameObject("OutroLobbyFrame").transform;
            f.SetParent(transform, false);
            if (van != null)
            {
                f.position = van.ToWorld(LobbyOrigin);
                f.rotation = Quaternion.Euler(0f, van.Yaw + LobbyTurn, 0f);
            }
            else f.SetPositionAndRotation(DriftTrackLayout.VanSpot + new Vector3(-3f, 0f, -1f), Quaternion.Euler(0f, DriftTrackLayout.VanYaw + LobbyTurn, 0f));
            return f;
        }

        void BuildLobbyStage()
        {
            HideRealPlayers();
            var van = LobbyVan.Instance;
            if (van != null)
            {
                // just got back: the doors still open, the lamps on, the engine off and ticking as it cools
                var rig = van.Rig;
                rig.DoorL = VanLobbyTimeline.Open;
                rig.Slide = 1f;
                rig.Head = true;
                rig.Tail = true;
                rig.HeadPower = 0.85f;
                rig.Dome = 0.8f;
                rig.Dash = 0f;
                rig.Rumble = rig.Crank = rig.Speed = 0f;
            }
            var root = CineKit.Node("LobbyStage", transform, Vector3.zero);
            root.SetPositionAndRotation(_gate.position, _gate.rotation);
            var metal = CineKit.Mat("WorkLampMetal", new Color(0.12f, 0.12f, 0.13f), 0.7f, 0.45f);
            var yellow = CineKit.Mat("WorkLampBody", new Color(0.85f, 0.62f, 0.08f), 0.2f, 0.5f);
            int k = 0;
            foreach (float x in new[] { -4.6f, 4.3f })
            {
                Vector3 foot = new(x, 0f, RowZ + 4.6f);
                var stand = CineKit.Node("WorkLamp" + k, root, foot);
                // aim at the middle of the row
                Vector3 to = new Vector3(0f, 1.1f, RowZ + 0.4f) - (foot + Vector3.up * 2.05f);
                stand.localRotation = Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f);
                for (int leg = 0; leg < 3; leg++)
                {
                    float a = leg * 120f + 30f;
                    var l = CineKit.Box("Leg", stand, Vector3.zero, new Vector3(0.025f, 1.0f, 0.025f), metal, 0.004f, null, false);
                    l.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(28f, 0f, 0f);
                    l.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.44f, 0.235f);
                }
                CineKit.Box("Pole", stand, new Vector3(0f, 1.25f, 0f), new Vector3(0.032f, 1.6f, 0.032f), metal, 0.004f, null, false);
                CineKit.Box("Bar", stand, new Vector3(0f, 2.05f, 0f), new Vector3(0.5f, 0.03f, 0.03f), metal, 0.004f, null, false);
                var head = CineKit.Node("Head", stand, new Vector3(0f, 2.05f, 0.06f));
                head.localRotation = Quaternion.Euler(Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, 0f, 0f);
                CineKit.Box("Housing", head, new Vector3(0f, 0f, -0.04f), new Vector3(0.36f, 0.28f, 0.11f), yellow, 0.02f, null, false);
                for (int fin = 0; fin < 5; fin++)
                    CineKit.Box("Fin", head, new Vector3(-0.14f + fin * 0.07f, 0f, -0.11f), new Vector3(0.012f, 0.24f, 0.04f), metal, 0.002f, null, false);
                var lamp = new WorkLamp { Face = CineKit.Glow("WorkLampFace", new Color(1f, 0.97f, 0.9f), 0f), OnAt = OutroTimeline.Lights + k * 0.42f };
                CineKit.Box("Face", head, new Vector3(0f, 0f, 0.018f), new Vector3(0.3f, 0.22f, 0.01f), lamp.Face, 0.002f, null, false);
                lamp.Light = CineKit.Node("WorkLight", head, new Vector3(0f, 0f, 0.08f)).gameObject.AddComponent<Light>();
                lamp.Light.type = LightType.Spot;
                lamp.Light.spotAngle = 72f;
                lamp.Light.range = 14f;
                lamp.Light.color = new Color(1f, 0.96f, 0.9f);
                lamp.Light.shadows = k == 0 ? LightShadows.Soft : LightShadows.None;
                lamp.Light.intensity = 0f;
                _lamps.Add(lamp);
                k++;
            }
            _lobbyKey = NewLight(root, "OutroLobbyKey", LightType.Spot, new Vector3(2.2f, 4.2f, RowZ + 6.5f), new Vector3(0f, 1.0f, RowZ), new Color(1f, 0.93f, 0.84f), 55f, 16f, LightShadows.None);
            _lobbyRim = NewLight(root, "OutroLobbyRim", LightType.Spot, new Vector3(-1.2f, 3.4f, -1.6f), new Vector3(0f, 1.2f, RowZ + 1f), new Color(0.65f, 0.78f, 1f), 80f, 9f, LightShadows.None);
            _lobbyFill = NewLight(root, "OutroLobbyFill", LightType.Point, new Vector3(0f, 2.4f, RowZ + 3.5f), Vector3.zero, new Color(0.7f, 0.75f, 0.9f), 0f, 10f, LightShadows.None);
            // the van behind them and the lobby wall behind it: a warm key on the bodywork, a dim wash on the wall
            _lobbyVan = NewLight(root, "OutroLobbyVan", LightType.Spot, new Vector3(3.6f, 4.6f, RowZ + 2.5f), new Vector3(-0.4f, 1.0f, -2.6f), new Color(1f, 0.86f, 0.7f), 50f, 14f, LightShadows.None);
            _lobbyWall = CineKit.Node("OutroLobbyWall", transform, van != null ? van.ToWorld(new Vector3(-2.2f, 3.4f, -4.6f)) : _gate.position).gameObject.AddComponent<Light>();
            _lobbyWall.type = LightType.Point;
            _lobbyWall.range = 10f;
            _lobbyWall.color = new Color(1f, 0.78f, 0.55f);
            _lobbyWall.shadows = LightShadows.None;
            _lobbyWall.intensity = 0f;
        }

        void UpdateLobbyStage(float t)
        {
            foreach (var l in _lamps)
            {
                float a = t - l.OnAt;
                // an LED work lamp: a hesitant first flash, then on
                float on = a < 0f ? 0f : a < 0.12f ? 0.8f : a < 0.2f ? 0.15f : 1f;
                l.Light.intensity = 2.1f * on;
                CineKit.SetGlow(l.Face, new Color(1f, 0.97f, 0.9f), 3.2f * on);
            }
            float lit = CineKit.S(t, OutroTimeline.Lights + 0.1f, OutroTimeline.Lights + 1.2f);
            _lobbyKey.intensity = 0.9f * lit;
            _lobbyRim.intensity = 1.4f * lit;
            _lobbyFill.intensity = 0.2f + 0.25f * lit;
            _lobbyVan.intensity = 0.35f + 1.25f * lit;
            _lobbyWall.intensity = 0.3f + 0.7f * lit;
            if (t >= _tickAt)
            {
                // the hot engine ticking as it cools (quieter and rarer over time)
                CineSounds.Play(CineSounds.Tick, 0.07f * Mathf.Clamp01(1.4f - t / 20f));
                CineRecorder.LogSound(CineSounds.Tick, 0.07f * Mathf.Clamp01(1.4f - t / 20f), t);
                _tickAt = t + 0.5f + Mathf.PerlinNoise(t * 3f, 0.4f) * 1.6f + t * 0.04f;
            }
        }

        void LobbyEvents(float from, float to)
        {
            bool At(float x) => from < x && to >= x && to - x < 0.6f;
            foreach (var l in _lamps)
                if (At(l.OnAt)) { Snd(CineSounds.Clack, 0.35f, l.OnAt); Snd(CineSounds.Buzz, 0.12f, l.OnAt); }
        }

        void HideRealPlayers()
        {
            foreach (var pl in NetPlayer.All)
            {
                if (pl == null) continue;
                foreach (var r in pl.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) { r.enabled = false; _hiddenR.Add(r); }
                foreach (var c in pl.GetComponentsInChildren<Canvas>(true))
                    if (c.enabled) { c.enabled = false; _hiddenC.Add(c); }
            }
        }

        /// <summary>The lobby outro is over: the players back, the van shut up and dark, the view fades in from black.</summary>
        void EndLobby()
        {
            foreach (var r in _hiddenR) if (r != null) r.enabled = true;
            foreach (var c in _hiddenC) if (c != null) c.enabled = true;
            _hiddenR.Clear();
            _hiddenC.Clear();
            var van = LobbyVan.Instance;
            if (van != null)
            {
                var rig = van.Rig;
                rig.DoorL = rig.DoorR = rig.Slide = 0f;
                rig.Head = rig.Tail = rig.Brake = false;
                rig.HeadPower = 1f;
                rig.Dome = rig.Dash = 0f;
            }
            LobbyOutroCurtain.Hide();
            CineFade.FromBlack(0.7f);
            Debug.Log("[Cine] lobby outro over");
        }
    }

    /// <summary>
    /// Black from the end of the getaway film until the lobby outro has its first frame (over the lobby load; the
    /// loading screen draws above it). Gives up after a while on its own.
    /// </summary>
    public sealed class LobbyOutroCurtain : MonoBehaviour
    {
        static LobbyOutroCurtain _inst;
        UnityEngine.UI.Image _img;
        float _t, _fade = -1f;
        const float MaxWait = 40f;

        public static void Show()
        {
            if (_inst != null) return;
            var canvas = UiKit.CreateCanvas("LobbyOutroCurtain", 417);
            Object.DontDestroyOnLoad(canvas.gameObject);
            _inst = canvas.gameObject.AddComponent<LobbyOutroCurtain>();
            _inst._img = UiKit.Image("Black", canvas.transform, Color.black);
            _inst._img.rectTransform.Stretch();
            _inst._img.raycastTarget = false;
        }

        public static void Hide()
        {
            if (_inst != null) Destroy(_inst.gameObject);
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            var o = OutroDirector.Current;
            if (_fade < 0f && o != null && o.InLobby) { Destroy(gameObject); return; } // its own black takes over
            if (_fade < 0f && _t > MaxWait) _fade = 0f;
            if (_fade >= 0f)
            {
                _fade += Time.unscaledDeltaTime;
                _img.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(_fade / 0.5f));
                if (_fade > 0.5f) Destroy(gameObject);
            }
        }

        void OnDestroy()
        {
            if (_inst == this) _inst = null;
        }
    }
}
