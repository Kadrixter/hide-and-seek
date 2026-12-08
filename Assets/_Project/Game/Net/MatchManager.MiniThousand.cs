using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.MiniGames.Thousand;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Card table referee (server), TYSIĄC (7.12): before the deal the players at the card table choose the game
    /// (<see cref="PanState.Mode"/>: PAN or TYSIĄC). With TYSIĄC chosen and 2-4 players seated and ready, a match to
    /// 1000 starts (<see cref="ThousandGame"/>); the card table counts as playing until it ends (seats are kept, a player
    /// who sits down meanwhile watches). The public state goes out in <see cref="ThousandNet"/>, every hand only to its
    /// owner (<see cref="NetPlayer.ThousandHandRpc"/>). The clock as in PAN: 30 s per move (-panturn), then the server
    /// moves (<see cref="ThousandGame.AutoMove"/>); three such moves in a row, getting up or a lost connection = the
    /// player drops out (the deal starts again without him; one player left wins). Moves: MatchManager.MiniThousandMoves.cs.
    /// Test switches (server): -tysiacdo N (the goal instead of 1000), -tysiacpauza S (seconds of the deal's score table).
    /// </summary>
    public partial class MatchManager
    {
        public readonly NetworkVariable<FixedString4096Bytes> ThousandNet = new();
        private readonly ThousandGame _th = new();
        private readonly ThousandState _ths = new();
        private readonly int[] _thTimeouts = new int[ThousandGame.Max];
        private readonly System.Collections.Generic.List<string> _thHistory = new();
        private bool _thOn;
        private double _thHoldUntil, _thNextDealAt;
        /// <summary>Extra time on the first move of a deal (the deal animation).</summary>
        const float ThousandDealSeconds = 2.8f;
        /// <summary>A finished trick stays on the table this long before the next lead.</summary>
        const float ThousandTrickHold = 1.4f;

        public ThousandGame ThousandServerGame => _th;
        public bool ThousandRunning => _thOn;

        static int ThArgNum(string name, int def, int min)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int v) && v >= min ? v : def;
        }

        static int ThousandGoal => ThArgNum("-tysiacdo", 1000, 50);
        static float ThousandPause => ThArgNum("-tysiacpauza", 8, 2);

        /// <summary>Between games: a seated player picks the game of the card table (everybody's "gotowy" is cleared).</summary>
        public void ServerPanMode(NetPlayer pl, byte mode)
        {
            if (pl == null || !IsServer || mode > PanState.ModeThousand) return;
            if (_pan.SeatOf(pl.NetworkObjectId) < 0 || _pan.Phase == PanState.Playing || _pan.Mode == mode) return;
            _pan.Mode = mode;
            _pan.Ready = 0;
            _pan.Note = "";
            PublishPan();
            Debug.Log($"[Thousand] {pl.Nick} picks {(mode == PanState.ModeThousand ? "TYSIĄC" : "PAN")}");
        }

        /// <summary>TryStartPan with TYSIĄC chosen and everybody ready: 2-4 players start a match.</summary>
        private void TryStartThousand()
        {
            if (_pan.Seated > ThousandGame.Max)
            {
                _pan.Ready = 0;
                _pan.Note = "Tysiąc: najwyżej 4 graczy przy stole";
                PublishPan();
                return;
            }
            var seats = new System.Collections.Generic.List<int>();
            for (int s = 0; s < PanState.Seats; s++) if (_pan.Seat[s] != PanState.Nobody) seats.Add(s);
            _th.StartMatch(seats, ThousandGoal, _panRnd);
            _thHistory.Clear();
            _thOn = true;
            _ths.Match++;
            _ths.Note = "";
            System.Array.Clear(_thTimeouts, 0, _thTimeouts.Length);
            _pan.Phase = PanState.Playing;
            _pan.Dealt = 0;
            _pan.Ready = 0;
            _pan.Turn = _pan.Pan = -1;
            _pan.Note = "";
            _pan.Act = PanState.ActNone;
            PublishPan();
            Debug.Log($"[Thousand] match {_ths.Match}: {_th.N} players (seats {string.Join(",", seats)}), goal {_th.Goal}");
            ThousandDeal(true, "");
        }

        private void ThousandDeal(bool advance, string note)
        {
            _th.NewDeal(_panRnd, advance);
            _thHoldUntil = 0;
            System.Array.Clear(_thTimeouts, 0, _thTimeouts.Length);
            PublishThousand(note, PanTurnSeconds + ThousandDealSeconds);
            int first = _th.NextActive(_th.Dealer);
            Debug.Log($"[Thousand] deal {_th.DealNo}: {_th.N} players, dealer {ThNick(_th.Dealer)}{(_th.N == 4 ? " (sits out)" : "")}, opens at 100: {ThNick(first)}");
        }

        string ThNick(int p) => p >= 0 && p < _th.N ? NickOf(_pan.Seat[_th.Seat[p]]) : "";

        NetPlayer ThPlayer(int p) => p >= 0 && p < _th.N && _pan.Seat[_th.Seat[p]] != PanState.Nobody ? NetPlayer.Find(_pan.Seat[_th.Seat[p]]) : null;

        /// <summary>The match player index of a NetPlayer (-1 = not in the match).</summary>
        int ThPlayerOf(NetPlayer pl)
        {
            if (!_thOn || pl == null) return -1;
            return _th.PlayerOfSeat(_pan.SeatOf(pl.NetworkObjectId));
        }

        /// <summary>Public state out + every player's own hand (only his). <paramref name="turnSeconds"/> = the clock of the player to move.</summary>
        private void PublishThousand(string note, float turnSeconds = -1f)
        {
            if (turnSeconds < 0f) turnSeconds = PanTurnSeconds;
            _ths.Seq++;
            _ths.From(_th);
            _ths.HoldUntil = _thHoldUntil;
            _ths.TurnEnds = _th.Turn >= 0 ? System.Math.Max(Now, _thHoldUntil) + turnSeconds : 0;
            _ths.Act = _th.LastAct;
            _ths.ActPlayer = _th.LastActor;
            _ths.ActCard = _th.LastAct == ThousandGame.ActPlay || _th.LastAct == ThousandGame.ActMeld ? _th.LastCard : _th.LastAct == ThousandGame.ActMusik ? _th.LastCard : -1;
            _ths.Note = note ?? "";
            _ths.History = string.Join(";", _thHistory);
            string enc = _ths.Encode();
            try { ThousandNet.Value = new FixedString4096Bytes(enc); }
            catch (System.ArgumentException)
            {
                // Never expected (a match of ~40 deals would be needed): drop the oldest history first.
                while (_thHistory.Count > 1 && System.Text.Encoding.UTF8.GetByteCount(enc) > 4000)
                {
                    _thHistory.RemoveAt(0);
                    _ths.History = string.Join(";", _thHistory);
                    enc = _ths.Encode();
                }
                ThousandNet.Value = new FixedString4096Bytes(enc);
            }
            for (int p = 0; p < _th.N; p++)
            {
                var pl = ThPlayer(p);
                if (pl != null) pl.ThousandHandRpc(_th.Hand[p], _ths.Seq);
            }
            // Seated players outside the match (they sat down after it started) hold nothing.
            for (int s = 0; s < PanState.Seats; s++)
            {
                if (_pan.Seat[s] == PanState.Nobody || _th.PlayerOfSeat(s) >= 0) continue;
                var pl = NetPlayer.Find(_pan.Seat[s]);
                if (pl != null) pl.ThousandHandRpc(0, _ths.Seq);
            }
        }

        /// <summary>After a deal: the history row ("seat:delta"), the score table pause or the end of the match.</summary>
        private void ThousandDealDone()
        {
            var sb = new System.Text.StringBuilder();
            for (int p = 0; p < _th.N; p++)
            {
                if (!_th.Sits(p)) continue;
                if (sb.Length > 0) sb.Append('/');
                sb.Append(_th.Seat[p]).Append(':').Append(_th.DealDelta[p]);
            }
            _thHistory.Add(sb.ToString());
            string decl = ThNick(_th.Declarer);
            bool made = _th.DealDelta[_th.Declarer] > 0;
            string note = $"{decl} {(made ? "ugrywa" : "nie ugrywa")} {_th.Bid} ({_th.DealPoints[_th.Declarer]} pkt)";
            Debug.Log($"[Thousand] deal {_th.DealNo} over: {note}; scores {ThScores()}");
            if (_th.Phase == ThousandGame.MatchOver)
            {
                EndThousand(note);
                return;
            }
            _thNextDealAt = Now + ThousandPause;
            PublishThousand(note);
        }

        string ThScores()
        {
            var sb = new System.Text.StringBuilder();
            for (int p = 0; p < _th.N; p++) sb.Append(p > 0 ? ", " : "").Append(ThNick(p)).Append(' ').Append(_th.Score[p]);
            return sb.ToString();
        }

        /// <summary>The match is over: the final table stays published, the card table goes back to "between games".</summary>
        private void EndThousand(string note)
        {
            _thOn = false;
            string win = _th.Winner >= 0 ? ThNick(_th.Winner) : "";
            PublishThousand(string.IsNullOrEmpty(win) ? note : $"Tysiąc wygrywa {win} ({_th.Score[_th.Winner]} pkt)");
            _pan.Phase = PanState.Over;
            _pan.Ready = 0;
            _pan.Turn = _pan.Pan = -1;
            _pan.Note = string.IsNullOrEmpty(win) ? "Tysiąc: koniec gry" : $"Tysiąc: wygrywa {win}";
            PublishPan();
            Debug.Log($"[Thousand] match {_ths.Match} over: winner {win}; scores {ThScores()}");
        }

        /// <summary>A player of the match leaves (got up, lost connection, timed out): drops out of the match.</summary>
        private void ThousandDrop(int p, string note)
        {
            string nick = ThNick(p);
            bool over = _th.Remove(p, _panRnd);
            for (int i = p; i < ThousandGame.Max - 1; i++) _thTimeouts[i] = _thTimeouts[i + 1];
            Debug.Log($"[Thousand] {nick} drops out: {note}; {(over ? "match over" : $"{_th.N} players go on, deal {_th.DealNo}")}");
            if (over)
            {
                EndThousand($"{nick} {note}");
                return;
            }
            _thHoldUntil = 0;
            System.Array.Clear(_thTimeouts, 0, _thTimeouts.Length);
            PublishThousand($"{nick} {note} - reszta gra dalej, nowe rozdanie", PanTurnSeconds + ThousandDealSeconds);
        }

        /// <summary>PanSeatLeft hook: a seat is freed while a match runs.</summary>
        private void ThousandSeatLeft(int seat, bool disconnected)
        {
            if (!_thOn) return;
            int p = _th.PlayerOfSeat(seat);
            if (p < 0) return;
            ThousandDrop(p, disconnected ? "traci połączenie i odpada" : "wstaje od stołu i odpada");
        }

        /// <summary>ResetPan hook: no match any more.</summary>
        private void ResetThousand()
        {
            bool had = _thOn || _th.Phase != ThousandGame.None;
            _thOn = false;
            _th.Clear();
            _thHistory.Clear();
            if (had) PublishThousand("");
        }

        /// <summary>Per server frame (PanServerTick): the next deal after the score table, the clock.</summary>
        private void ThousandServerTick()
        {
            if (!_thOn) return;
            if (_th.Phase == ThousandGame.DealOver)
            {
                if (Now >= _thNextDealAt) ThousandDeal(true, "");
                return;
            }
            if (!_th.Running || _th.Turn < 0 || Now < _ths.TurnEnds) return;
            int p = _th.Turn;
            if (++_thTimeouts[p] >= PanAfkLimit)
            {
                ThousandDrop(p, "- trzy razy minął czas: odpada");
                return;
            }
            string nick = ThNick(p);
            byte phase = _th.Phase;
            string what = _th.AutoMove(p);
            Debug.Log($"[Thousand] {nick} (time, {_thTimeouts[p]} in a row): {what}");
            AfterThousandMove($"{nick} - koniec czasu: {what}", phase);
        }

        /// <summary>Test hook (server): a player's hand.</summary>
        public int ThousandHandOf(int p) => p >= 0 && p < _th.N ? _th.Hand[p] : 0;
    }
}
