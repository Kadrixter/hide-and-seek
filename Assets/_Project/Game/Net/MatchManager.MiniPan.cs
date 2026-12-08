using HideAndSeek.Game.MiniGames;
using HideAndSeek.Game.MiniGames.Pan;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Card table referee (server): PAN for 2-6 players (<see cref="PanGame"/>). A player takes a free seat with E,
    /// presses "Gotowy"; the cards are dealt once at least two sit and everybody seated is ready. 30 s per move - then
    /// the server takes three for the player (or lays the lowest card when there is nothing to take); the third such
    /// move in a row drops the player out (away from the keyboard). Getting up
    /// during a game = dropping out (the cards go out of play). The public state goes out in <see cref="PanNet"/>,
    /// every hand only to its owner (<see cref="NetPlayer.PanHandRpc"/>).
    /// </summary>
    public partial class MatchManager
    {
        public const byte GamePan = 3;
        /// <summary>Seconds per move (30; tests may shorten it with -panturn N, at least 3).</summary>
        public static float PanTurnSeconds
        {
            get
            {
                if (_panTurnSec > 0f) return _panTurnSec;
                _panTurnSec = 30f;
                var a = System.Environment.GetCommandLineArgs();
                int i = System.Array.IndexOf(a, "-panturn");
                if (i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) && v >= 3f)
                    _panTurnSec = v;
                return _panTurnSec;
            }
        }
        static float _panTurnSec = -1f;
        /// <summary>Extra time on the first move for the deal animation.</summary>
        const float PanDealSeconds = 2.4f;

        public readonly NetworkVariable<FixedString512Bytes> PanNet = new();
        private readonly PanState _pan = new();
        private readonly PanGame _panGame = new();
        private readonly System.Random _panRnd = new();
        private int _panFirstSeat;
        /// <summary>Moves in a row the server made for each seat (clock ran out); at <see cref="PanAfkLimit"/> the player drops out.</summary>
        private readonly int[] _panTimeouts = new int[PanState.Seats];
        const int PanAfkLimit = 3;

        public PanState PanServerState => _pan;
        public PanGame PanServerGame => _panGame;

        private void PublishPan()
        {
            _pan.Seq++;
            for (int s = 0; s < PanState.Seats; s++) _pan.Count[s] = PanCards.Bits(_panGame.Hand[s]);
            _pan.Pile = PanState.CardsText(_panGame.Pile);
            _pan.Left = _panGame.Left;
            _pan.Aside = PanAsideText();
            string enc = _pan.Encode();
            try { PanNet.Value = new FixedString512Bytes(enc); }
            catch (System.ArgumentException)
            {
                _pan.Note = "";
                PanNet.Value = new FixedString512Bytes(_pan.Encode());
            }
            // Every seated player gets his own hand (only his: the RPC goes to the owner of that NetPlayer).
            for (int s = 0; s < PanState.Seats; s++)
            {
                var pl = _pan.Seat[s] == PanState.Nobody ? null : NetPlayer.Find(_pan.Seat[s]);
                if (pl != null) pl.PanHandRpc(_panGame.Hand[s], _pan.Seq);
            }
        }

        private void ResetPan(bool clearSeats)
        {
            if (clearSeats)
            {
                for (int s = 0; s < PanState.Seats; s++) { _pan.Seat[s] = PanState.Nobody; _pan.Losses[s] = 0; }
                _pan.Ready = 0;
            }
            for (int s = 0; s < PanState.Seats; s++) _panGame.Hand[s] = 0;
            _panGame.Pile.Clear();
            _panGame.Out.Clear();
            _panGame.Active = _panGame.Dealt = _panGame.Left = 0;
            _panGame.Over = false;
            _panGame.ClearAside();
            _panGame.Turn = _panGame.Pan = -1;
            _pan.Phase = PanState.Waiting;
            _pan.Dealt = 0;
            _pan.OutOrder = "";
            _pan.Turn = _pan.Pan = -1;
            _pan.Act = PanState.ActNone;
            _pan.ActSeat = -1;
            _pan.ActCards = 0;
            _pan.Note = "";
            ResetThousand();
            PublishPan();
        }

        /// <summary>ServerMiniSit, card table branch: a free seat (between games a seated player may move to another one).</summary>
        private bool PanSit(NetPlayer pl, byte seat)
        {
            if (seat >= PanState.Seats || _pan.Seat[seat] != PanState.Nobody) return false;
            int from = _pan.SeatOf(pl.NetworkObjectId);
            if (from >= 0)
            {
                if (_pan.Phase == PanState.Playing) return false;
                _pan.Seat[from] = PanState.Nobody;
                _pan.Losses[from] = 0;
                _pan.Ready &= ~(1 << from);
            }
            _pan.Seat[seat] = pl.NetworkObjectId;
            _pan.Losses[seat] = 0;
            _pan.Ready &= ~(1 << seat);
            _pan.Note = _pan.Phase == PanState.Playing ? $"{pl.Nick} siada i zagra w następnym {(_thOn ? "meczu" : "rozdaniu")}" : "";
            PublishPan();
            Debug.Log($"[Pan] {pl.Nick} sits at seat {seat}");
            return true;
        }

        /// <summary>"Gotowy" on / off (R and the button); starts a game when everybody seated (at least two) is ready.</summary>
        public void ServerPanReady(NetPlayer pl, bool ready)
        {
            if (pl == null || !IsServer) return;
            int seat = _pan.SeatOf(pl.NetworkObjectId);
            if (seat < 0 || _pan.Phase == PanState.Playing) return;
            if (ready) _pan.Ready |= 1 << seat; else _pan.Ready &= ~(1 << seat);
            TryStartPan();
        }

        private void TryStartPan()
        {
            int occ = _pan.Occupied;
            _pan.Ready &= occ;
            if (_pan.Phase != PanState.Playing && _pan.Seated >= 2 && (_pan.Ready & occ) == occ)
            {
                if (_pan.Mode == PanState.ModeThousand) TryStartThousand(); // 7.12: TYSIĄC (MatchManager.MiniThousand.cs)
                else StartPan();
            }
            else PublishPan();
        }

        private void StartPan()
        {
            int occ = _pan.Occupied;
            _panFirstSeat = (_panFirstSeat + 1) % PanState.Seats;
            _panGame.Deal(occ, _panRnd, _panFirstSeat);
            System.Array.Clear(_panTimeouts, 0, _panTimeouts.Length);
            _pan.Phase = PanState.Playing;
            _pan.Round++;
            _pan.Dealt = occ;
            _pan.Ready = 0;
            _pan.OutOrder = "";
            _pan.Pan = -1;
            _pan.Turn = _panGame.Turn;
            _pan.TurnEnds = Now + PanTurnSeconds + PanDealSeconds;
            _pan.Act = PanState.ActDeal;
            _pan.ActSeat = _panFirstSeat;
            _pan.ActCards = 0;
            _pan.Note = "";
            PublishPan();
            if (_panGame.Over) EndPan(false);
            Debug.Log($"[Pan] round {_pan.Round}: {_pan.Seated} players, 9 kier: seat {_panGame.Turn} ({NickOf(_pan.Seat[Mathf.Max(0, _panGame.Turn)])})");
        }

        /// <summary>"Połóż": the selected cards (mask of card ids).</summary>
        public void ServerPanPlay(NetPlayer pl, int mask)
        {
            if (pl == null || _pan.Phase != PanState.Playing) return;
            int seat = _pan.SeatOf(pl.NetworkObjectId);
            if (seat < 0) return;
            if (!_panGame.CanPlay(seat, mask, out string why))
            {
                Debug.Log($"[Pan] {pl.Nick} cannot lay {PanCards.Describe(mask & PanCards.AllMask)}: {why}");
                PublishPan(); // the client's selection gets the true hand back
                return;
            }
            _panTimeouts[seat] = 0;
            bool over = _panGame.Play(seat, mask);
            AfterPanMove(seat, PanState.ActPlay, mask, $"{pl.Nick}: {PanCards.Describe(mask)}", PanAsideNote(pl.Nick) ?? "");
            if (over) EndPan(false);
        }

        /// <summary>"Biorę": the top three of the pile.</summary>
        public void ServerPanTake(NetPlayer pl)
        {
            if (pl == null || _pan.Phase != PanState.Playing) return;
            int seat = _pan.SeatOf(pl.NetworkObjectId);
            if (seat < 0 || !_panGame.CanTake(seat)) return;
            _panTimeouts[seat] = 0;
            int taken = _panGame.Take(seat);
            AfterPanMove(seat, PanState.ActTake, taken, $"{pl.Nick} bierze {PanCards.Bits(taken)}");
        }

        private void AfterPanMove(int seat, byte act, int cards, string log, string note = "")
        {
            _pan.Act = act;
            _pan.ActSeat = seat;
            _pan.ActCards = cards;
            _pan.Turn = _panGame.Turn;
            _pan.TurnEnds = Now + PanTurnSeconds;
            _pan.OutOrder = OutText();
            _pan.Note = note;
            PublishPan();
            Debug.Log($"[Pan] {log} -> pile {_panGame.Pile.Count}, turn {_panGame.Turn}");
        }

        static string OutText(System.Collections.Generic.List<int> seats)
        {
            var sb = new System.Text.StringBuilder();
            foreach (int s in seats) sb.Append((char)('0' + s));
            return sb.ToString();
        }

        private string OutText() => OutText(_panGame.Out);

        private void EndPan(bool byLeaving)
        {
            _pan.Phase = PanState.Over;
            _pan.Pan = _panGame.Pan;
            _pan.Turn = -1;
            _pan.Ready = 0;
            _pan.OutOrder = OutText();
            if (_pan.Pan >= 0) _pan.Losses[_pan.Pan]++;
            string pan = _pan.Pan >= 0 ? NickOf(_pan.Seat[_pan.Pan]) : "";
            if (byLeaving && _pan.Pan >= 0 && string.IsNullOrEmpty(_pan.Note)) _pan.Note = "odejście od stołu";
            PublishPan();
            Debug.Log($"[Pan] round {_pan.Round} over: PAN = seat {_pan.Pan} ({pan}){(byLeaving ? " (walked away)" : "")}, out order {_pan.OutOrder}");
        }

        /// <summary>A player got up / disconnected: drops out of a running game (cards out of play), the seat is freed.</summary>
        private void PanSeatLeft(int seat, bool disconnected)
        {
            if (seat < 0 || seat >= PanState.Seats) return;
            string nick = NickOf(_pan.Seat[seat]);
            if (string.IsNullOrEmpty(nick)) nick = "Gracz";
            ThousandSeatLeft(seat, disconnected); // a TYSIĄC match: drops out of it
            bool ended = false;
            if (_pan.Phase == PanState.Playing && _panGame.IsActive(seat))
            {
                ended = _panGame.Remove(seat);
                _pan.Act = PanState.ActLeave;
                _pan.ActSeat = seat;
                _pan.ActCards = 0;
                _pan.Turn = _panGame.Turn;
                _pan.TurnEnds = Now + PanTurnSeconds;
                _pan.Note = nick + (disconnected ? " - utracono połączenie, odpada" : " wstaje od stołu i odpada");
            }
            _pan.Seat[seat] = PanState.Nobody;
            _pan.Ready &= ~(1 << seat);
            if (ended)
            {
                // The PAN is the one who walked away; his seat is empty now, the losses tally of that seat goes with him.
                EndPan(true);
                _pan.Losses[seat] = 0;
            }
            else _pan.Losses[seat] = 0;
            Debug.Log($"[Pan] {nick} leaves seat {seat}{(disconnected ? " (disconnected)" : "")}");
            if (_pan.Seated == 0) ResetPan(true);
            else if (_pan.Phase != PanState.Playing) TryStartPan();
            else PublishPan();
        }

        private void PanServerTick()
        {
            for (int s = 0; s < PanState.Seats; s++)
            {
                ulong id = _pan.Seat[s];
                if (id != PanState.Nobody && NetPlayer.Find(id) == null) PanSeatLeft(s, true);
            }
            ThousandServerTick();
            if (_pan.Phase != PanState.Playing || _panGame.Turn < 0 || Now < _pan.TurnEnds) return;
            // Out of time: the server moves for the player.
            int seat = _panGame.Turn;
            if (++_panTimeouts[seat] >= PanAfkLimit)
            {
                // Away from the keyboard: after three moves in a row made by the clock the player drops out (cards out of
                // play), so a game can never run on forever with nobody playing.
                string afk = NickOf(_pan.Seat[seat]);
                bool endedAfk = _panGame.Remove(seat);
                _pan.Act = PanState.ActLeave;
                _pan.ActSeat = seat;
                _pan.ActCards = 0;
                _pan.Turn = _panGame.Turn;
                _pan.TurnEnds = Now + PanTurnSeconds;
                _pan.Note = $"{afk} - trzy razy minął czas, odpada";
                Debug.Log($"[Pan] {afk} (seat {seat}) timed out {PanAfkLimit} times in a row: drops out");
                if (endedAfk) EndPan(true); else PublishPan();
                return;
            }
            int before = _panGame.Hand[seat];
            int played = _panGame.AutoMove(seat);
            string nick = NickOf(_pan.Seat[seat]);
            if (played != 0) AfterPanMove(seat, PanState.ActPlay, played, $"{nick} (time): {PanCards.Describe(played)}", PanAsideNote(nick) ?? $"{nick} - koniec czasu, kładzie najniższą");
            else
            {
                int taken = _panGame.Hand[seat] & ~before;
                AfterPanMove(seat, PanState.ActTake, taken, $"{nick} (time) takes {PanCards.Bits(taken)}", $"{nick} - koniec czasu, bierze {PanCards.Bits(taken)}");
            }
            if (_panGame.Over) EndPan(false);
        }

        /// <summary>Test hook (server): the seat's hand.</summary>
        public int PanHandOf(int seat) => seat >= 0 && seat < PanState.Seats ? _panGame.Hand[seat] : 0;
    }
}
