using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Thousand;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// The card table during a TYSIĄC match (every peer; follows <see cref="MatchManager.ThousandNet"/>): the deal from
    /// the deck (backs into the players' fans, the musik face down in the middle; 2 players: two musiks of 2), the musik
    /// turned face up for everybody once taken and then into the declarer's hand, the two cards given away (backs flying
    /// to the two others; 2 players: laid aside by the declarer), the trick in front of the players (each card flies from
    /// its player's hand), the finished trick staying a moment and then going face down onto the winner's pile. The
    /// dealer who sits a 4-player deal out holds no cards. The fans of backs are PAN's (<see cref="UpdateFans"/>).
    /// </summary>
    public sealed partial class PanTable
    {
        public readonly ThousandState Thousand = new();
        public int ThousandVersion { get; private set; }
        string _thNet;
        bool _thHas;

        readonly List<(int card, int seat, Transform t)> _thOnTable = new();
        readonly List<Transform> _thMusik = new();
        readonly List<Transform> _thAside = new();
        readonly List<Transform>[] _thStack = new List<Transform>[PanState.Seats];
        readonly List<int> _thDealTo = new();
        int _thSeenDeal = -1, _thSeenSeq = -1, _thDealNext, _thMusikDeal = -1;
        float _thDealStart = -1f, _thMusikFlyAt = -1f;
        bool _thMusikFlown;

        /// <summary>A TYSIĄC match is shown on the table now.</summary>
        public bool ThousandOn => State.Mode == PanState.ModeThousand && State.Phase == PanState.Playing && _thHas && Thousand.Active;
        /// <summary>The local player's index in the match (-1 = not in it).</summary>
        public int ThousandLocal => _thHas ? Thousand.PlayerOfSeat(LocalSeat) : -1;
        /// <summary>The table seat of match player p.</summary>
        public int ThSeat(int p) => p >= 0 && p < Thousand.N ? Thousand.Seat[p] : -1;
        public string ThNick(int p) => ThSeat(p) >= 0 ? SeatNick(ThSeat(p)) : "";
        /// <summary>The deal animation is still running (tests wait for it).</summary>
        public bool ThousandDealing => _thDealStart >= 0f;

        /// <summary>The seat whose move it is (poses): PAN's or TYSIĄC's.</summary>
        int TurnSeat => ThousandOn ? ThSeat(Thousand.Turn) : State.Turn;

        double ThNow => MatchManager.Instance != null ? MatchManager.Instance.Now : 0d;

        static Quaternion FaceUp(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
        static Quaternion FaceDown(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f);

        Vector3 TrickSlot(int seat, int i) => SeatWorld(seat, new Vector3(0f, PanTableModel.SurfaceY + 0.002f + i * 0.0007f, PanTableModel.StoolR - PanTableModel.R + 0.27f));
        Quaternion SeatFaceUp(int seat) => transform.rotation * FaceUp(SeatAngle(seat) + 180f);
        Quaternion SeatFaceDown(int seat, float jitter = 0f) => transform.rotation * FaceDown(SeatAngle(seat) + 180f + jitter);
        Vector3 StackSlot(int seat, int k) => SeatWorld(seat, new Vector3(0.24f, PanTableModel.SurfaceY + 0.0015f + k * 0.0011f, PanTableModel.StoolR - PanTableModel.R + 0.13f));
        Vector3 DiscardSlot(int seat, int k) => SeatWorld(seat, new Vector3(-0.24f, PanTableModel.SurfaceY + 0.0015f + k * 0.0011f, PanTableModel.StoolR - PanTableModel.R + 0.13f));

        /// <summary>Musik slot k in the middle (2 players: k 0-1 = musik 1 on the left, 2-3 = musik 2 on the right).</summary>
        Vector3 MusikSlot(int k)
        {
            float x = Thousand.N == 2 ? (k < 2 ? -0.16f + k * 0.05f : 0.11f + (k - 2) * 0.05f) : -0.1f + k * 0.1f;
            return transform.TransformPoint(new Vector3(x, PanTableModel.SurfaceY + 0.0015f + k * 0.0004f, 0.02f));
        }

        void UpdateThousand()
        {
            var mm = MatchManager.Instance;
            if (mm != null)
            {
                string net = mm.ThousandNet.Value.ToString();
                if (net != _thNet)
                {
                    _thNet = net;
                    var ns = new ThousandState();
                    if (ThousandState.TryDecode(net, ns))
                    {
                        Thousand.CopyFrom(ns);
                        _thHas = true;
                        ThousandVersion++;
                    }
                }
            }
            // The hand RPC may arrive before the state that seats this player: only a state at least as new clears it.
            if (ThousandLocal < 0 && ThousandHand.Mask != 0 && _thHas && Thousand.Seq >= ThousandHand.Seq) ThousandHand.Clear();
            if (!ThousandOn)
            {
                if (_thOnTable.Count > 0 || _thMusik.Count > 0 || _thAside.Count > 0 || _thDealStart >= 0f) ClearThousand();
                return;
            }
            var s = Thousand;
            int dealKey = s.Match * 1000 + s.DealNo;
            if (dealKey != _thSeenDeal)
            {
                bool fresh = _thSeenDeal >= 0 || s.Act == ThousandGame.ActDeal;
                _thSeenDeal = dealKey;
                ClearThousand();
                if (fresh && s.Phase == ThousandGame.Bidding) StartThousandDeal();
            }
            if (s.Seq != _thSeenSeq)
            {
                if (_thSeenSeq >= 0 && s.Act == ThousandGame.ActGive && s.ActPlayer >= 0) FlyGiven(s);
                _thSeenSeq = s.Seq;
            }
            TickThousandDeal();
            SyncMusik();
            SyncTrick();
            SyncStacks();
            // Fans: the players' card counts (during the deal they grow card by card).
            for (int seat = 0; seat < PanState.Seats; seat++)
            {
                int p = s.PlayerOfSeat(seat);
                if (_thDealStart < 0f) _shown[seat] = p >= 0 ? s.Count[p] : 0;
            }
            _deckLeft = _thDealStart >= 0f ? _deckLeft : 0;
        }

        void ClearThousand()
        {
            foreach (var e in _thOnTable) if (e.t != null) Destroy(e.t.gameObject);
            _thOnTable.Clear();
            foreach (var t in _thMusik) if (t != null) Destroy(t.gameObject);
            _thMusik.Clear();
            foreach (var t in _thAside) if (t != null) Destroy(t.gameObject);
            _thAside.Clear();
            for (int i = 0; i < PanState.Seats; i++)
            {
                if (_thStack[i] == null) _thStack[i] = new List<Transform>();
                foreach (var t in _thStack[i]) if (t != null) Destroy(t.gameObject);
                _thStack[i].Clear();
                _shown[i] = 0;
            }
            _thDealStart = -1f;
            _thMusikFlyAt = -1f;
            _thMusikFlown = false;
            _deckLeft = 0;
        }

        // ================================================================ the deal

        void StartThousandDeal()
        {
            var s = Thousand;
            _thDealTo.Clear();
            int first = s.NextActive(s.Dealer);
            int per = s.N == 2 ? 10 : 7;
            // Like at a real table: a few cards round, a card into the musik now and then.
            int musik = s.N == 2 ? 4 : 3, put = 0;
            for (int c = 0; c < per; c++)
            {
                for (int i = 0; i < s.InDeal; i++) _thDealTo.Add(ThSeat(s.PlayerAt(first, i)));
                if (put < musik && (c % 2 == 1 || per - c <= musik - put)) _thDealTo.Add(-1 - put++);
            }
            while (put < musik) _thDealTo.Add(-1 - put++);
            _deckLeft = Mathf.Min(PanCards.Count, _thDealTo.Count);
            for (int i = 0; i < PanState.Seats; i++) _shown[i] = 0;
            _thDealStart = Time.time + 0.3f;
            _thDealNext = 0;
            PanSounds.Shuffle(this);
        }

        void TickThousandDeal()
        {
            if (_thDealStart < 0f) return;
            const float step = 0.07f, fly = 0.3f;
            while (_thDealNext < _thDealTo.Count && Time.time >= _thDealStart + _thDealNext * step)
            {
                int to = _thDealTo[_thDealNext++];
                _deckLeft = Mathf.Max(0, _thDealTo.Count - _thDealNext);
                var t = Model.Card(PanCardArt.Back, Model.Cards);
                t.position = DeckTop;
                t.rotation = transform.rotation * Quaternion.Euler(-90f, 18f, 0f);
                var tt = t;
                if (to >= 0)
                {
                    int seat = to;
                    FlyTo(t, HoldPoint(seat), transform.rotation * Quaternion.Euler(0f, SeatAngle(seat) + 180f, 0f), fly, 0f, 0.08f, () =>
                    {
                        if (tt != null) Destroy(tt.gameObject);
                        int p = Thousand.PlayerOfSeat(seat);
                        _shown[seat] = Mathf.Min(_shown[seat] + 1, p >= 0 ? Thousand.Count[p] : 0);
                    });
                }
                else
                {
                    int k = -1 - to;
                    _thMusik.Add(t);
                    FlyTo(t, MusikSlot(k), transform.rotation * FaceDown(18f + k * 7f), fly, 0f, 0.06f, null);
                }
                if (_thDealNext % 3 == 1) PanSounds.Flick(this, 0.5f);
            }
            if (_thDealNext >= _thDealTo.Count && Time.time > _thDealStart + _thDealTo.Count * step + fly + 0.1f) _thDealStart = -1f;
        }
    }
}
