using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Networking;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Anonymous play statistics for the owner's stats server (Raspberry Pi behind a Cloudflare tunnel): once at start,
    /// then a beat every minute (and at once when the room changes) and a best-effort goodbye at quit. Sends the nick,
    /// the Steam name / id when Steam is up, the game version and, as host (Steam players also as members), the room: name,
    /// kind (steam / lan), phase and the nicks inside. The server tells players apart by their public IP. Never in the
    /// editor, never in test runs (any "-test..." switch, -autostart) and never with -nostats. The menu shows
    /// <see cref="Connected"/> next to the Steam status.
    /// </summary>
    public static class StatsReporter
    {
        /// <summary>Address of the stats server (override: -statsurl URL). Empty = reporting is off.</summary>
        public const string DefaultUrl = "https://stats.kaczeploty.pl";

        [Serializable]
        private class Room
        {
            public string id, name, host, kind, phase;
            public string[] players;
        }

        [Serializable]
        private class Ping
        {
            public string @event, sid, nick, steamId, steamName, version, kind;
            public Room room;
        }

        private static readonly string Sid = Guid.NewGuid().ToString("N").Substring(0, 16);
        private static string _url;
        private static bool _inited, _enabled, _started;
        private static float _next, _lastOk = -1000f, _firstAt;
        private static string _lastKey = "";

        public static bool Enabled { get { Init(); return _enabled; } }
        /// <summary>The server answered within the last 3 minutes.</summary>
        public static bool Connected => _enabled && Time.unscaledTime - _lastOk < 180f;

        private static void Init()
        {
            if (_inited) return;
            _inited = true;
            var args = Environment.GetCommandLineArgs();
            _url = DefaultUrl;
            bool explicitUrl = false, off = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "-statsurl" && i + 1 < args.Length) { _url = args[i + 1]; explicitUrl = true; }
                if (a == "-nostats" || a == "-autostart" || a.StartsWith("-test", StringComparison.Ordinal)) off = true;
            }
            if (off && !explicitUrl) _url = ""; // test runs never report, unless -statsurl is given on purpose
            _enabled = !Application.isEditor && !string.IsNullOrEmpty(_url);
            if (_enabled) _url = _url.TrimEnd('/') + "/api/ping";
            _firstAt = Time.unscaledTime + 3f;
        }

        /// <summary>Called every frame by <see cref="NetSession"/>.</summary>
        public static void Tick(NetSession session)
        {
            Init();
            if (!_enabled || Time.unscaledTime < _firstAt) return;
            var room = BuildRoom(session);
            string key = room == null ? "" : room.id + "|" + room.phase + "|" + (room.players != null ? room.players.Length : 0);
            if (!_started)
            {
                _started = true;
                session.StartCoroutine(Send(Make("start", room)));
                _next = Time.unscaledTime + 60f;
                _lastKey = key;
                return;
            }
            bool changed = key != _lastKey && Time.unscaledTime > _next - 50f; // not more than every 10 s
            if (Time.unscaledTime >= _next || changed)
            {
                _next = Time.unscaledTime + 60f;
                _lastKey = key;
                session.StartCoroutine(Send(Make("beat", room)));
            }
        }

        /// <summary>Best effort at quit (short synchronous request).</summary>
        public static void Quit(NetSession session)
        {
            if (!_enabled || !_started) return;
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(_url);
                req.Method = "POST";
                req.Timeout = 1200;
                req.ContentType = "application/json";
                byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(Make("quit", null)));
                req.ContentLength = body.Length;
                using (var s = req.GetRequestStream()) s.Write(body, 0, body.Length);
                req.GetResponse().Close();
            }
            catch { /* the server drops us after 150 s anyway */ }
        }

        private static Ping Make(string ev, Room room)
        {
            return new Ping
            {
                @event = ev,
                sid = Sid,
                nick = LocalProfile.Nick,
                steamId = SteamService.Ready ? SteamService.MySteamId.ToString() : "",
                steamName = SteamService.Ready ? SteamService.PersonaName : "",
                version = Application.version,
                kind = room != null ? room.kind : "menu",
                room = room,
            };
        }

        private static Room BuildRoom(NetSession s)
        {
            var m = s.Manager;
            if (m == null || !m.IsListening) return null;
            bool steam = s.UsingSteam;
            string id = steam && SteamService.CurrentLobby.HasValue ? "steam:" + SteamService.CurrentLobby.Value.Id.Value : null;
            var r = new Room { kind = steam ? "steam" : "lan" };
            var mm = MatchManager.Instance;
            if (m.IsServer)
            {
                r.id = id ?? "lan:" + LocalProfile.Nick + ":" + s.Port;
                r.name = s.ServerName;
                r.host = LocalProfile.Nick;
                r.phase = mm != null ? mm.Phase.Value.ToString() : "";
                var list = new List<string>();
                foreach (var p in NetPlayer.All) if (p != null) list.Add(p.Nick);
                r.players = list.ToArray();
            }
            else
            {
                if (id == null) return new Room { id = "", kind = "lan" }; // LAN client: only "in a room"
                r.id = id;
            }
            return r;
        }

        private static IEnumerator Send(Ping ping)
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(ping));
            using (var req = new UnityWebRequest(_url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(body);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) _lastOk = Time.unscaledTime;
            }
        }
    }
}
