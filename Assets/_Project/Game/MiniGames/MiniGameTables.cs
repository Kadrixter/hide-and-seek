using HideAndSeek.Game.Net;
using UnityEngine;
using PanTable = HideAndSeek.Game.MiniGames.Pan.PanTable;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// Builds the chess and tic-tac-toe tables and the pool table in the lobby at runtime (MatchManager calls
    /// <see cref="Ensure"/> every lobby frame): at the anchors "MiniGameSpot_Chess" / "MiniGameSpot_TicTacToe" /
    /// "MiniGameSpot_Pool" left by the lobby builder, or at the fallback spots of <see cref="MiniGameSpots"/>. The object
    /// lives in the lobby scene, so it goes with it.
    /// </summary>
    public sealed class MiniGameTables : MonoBehaviour
    {
        static MiniGameTables _inst;
        ChessTable _chess;
        TttTable _ttt;
        PoolTable _pool;
        PanTable _pan;

        public static ChessTable Chess => _inst != null ? _inst._chess : null;
        public static TttTable Ttt => _inst != null ? _inst._ttt : null;
        public static PoolTable Pool => _inst != null ? _inst._pool : null;
        public static PanTable Pan => _inst != null ? _inst._pan : null;

        public static MiniTable Get(int game) => game == MatchManager.GameChess ? Chess : game == MatchManager.GameTtt ? Ttt
            : game == MatchManager.GamePool ? Pool : game == MatchManager.GamePan ? Pan : (MiniTable)null;

        static MiniTable[] All => new MiniTable[] { _inst._chess, _inst._ttt, _inst._pool, _inst._pan };

        public static void Ensure()
        {
            if (_inst != null) return;
            var go = new GameObject("MiniGameTables");
            _inst = go.AddComponent<MiniGameTables>();
            _inst.Build();
        }

        void OnDestroy()
        {
            if (_inst == this) _inst = null;
        }

        void Build()
        {
            var template = FindTemplate();
            MiniGameSpots.Resolve(MiniGameSpots.ChessName, out var cp, out var cr, out bool cf);
            MiniGameSpots.Resolve(MiniGameSpots.TttName, out var tp, out var tr, out bool tf);
            MiniGameSpots.Resolve(MiniGameSpots.PoolName, out var pp, out var pr, out bool pf);
            MiniGameSpots.Resolve(MiniGameSpots.PanName, out var np, out var nr, out bool nf);
            _chess = ChessTable.Create(transform, cp, cr, template);
            _ttt = TttTable.Create(transform, tp, tr, template);
            _pool = PoolTable.Create(transform, pp, pr, template);
            _pan = PanTable.Create(transform, np, nr, template);
            MiniGameLocal.Ensure(); // HUD (also the spectator line) and the seated player's input
            Debug.Log($"[MiniGames] tables built: chess {cp} ({(cf ? "fallback" : "anchor")}), ttt {tp} ({(tf ? "fallback" : "anchor")}), pool {pp} ({(pf ? "fallback" : "anchor")}), pan {np} ({(nf ? "fallback" : "anchor")})");
        }

        /// <summary>A Standard material of the lobby to clone (same shader variants as the room), else a new Standard.</summary>
        static Material FindTemplate()
        {
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var m = r.sharedMaterial;
                if (m != null && m.shader != null && m.shader.name == "Standard" && !m.IsKeywordEnabled("_ALPHABLEND_ON")) return m;
            }
            return new Material(Shader.Find("Standard"));
        }

        /// <summary>The table and seat the local player sits at, from the replicated states.</summary>
        public static MiniTable LocalTable(out int seat)
        {
            seat = -1;
            var me = NetPlayer.Local;
            if (me == null || _inst == null) return null;
            foreach (MiniTable t in All)
            {
                if (t == null) continue;
                int s = t.SeatOf(me.NetworkObjectId);
                if (s >= 0) { seat = s; return t; }
            }
            return null;
        }

        /// <summary>Nearest free seat in front of the player for the "E" prompt.</summary>
        public static bool TryPrompt(Vector3 eye, Vector3 fwd, System.Func<Vector3, Transform, bool> inView, out int game, out int seat, out Vector3 aim, out string text, out float dist)
        {
            game = seat = -1; aim = default; text = null; dist = float.MaxValue;
            if (_inst == null) return false;
            foreach (MiniTable t in All)
            {
                if (t == null) continue;
                Vector3 c = t.PromptTarget(eye);
                if (!t.PromptNear(eye) || !inView(c, t.transform)) continue;
                for (int s = 0; s < t.Places; s++)
                {
                    if (t.SeatPlayer(s) != ulong.MaxValue) continue;
                    float d = t.JoinDistance(eye, s);
                    if (d >= dist || d > 2.2f) continue;
                    dist = d;
                    game = t.Game;
                    seat = s;
                    aim = c + Vector3.up * 0.25f;
                    text = t is PoolTable || t is PanTable ? $"E  {t.JoinVerb} - {t.Title}" : $"E  {t.JoinVerb} - {t.Title} ({t.SeatName(s)})";
                }
            }
            return game >= 0;
        }
    }
}
