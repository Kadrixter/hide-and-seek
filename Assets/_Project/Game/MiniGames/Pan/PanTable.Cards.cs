using System.Collections.Generic;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// Cards on the card table (every peer): the pile in the middle (face up, a little scattered), the deck between
    /// games, a fan of backs in each seated player's hand (the count only), and the flights - the deal round the table,
    /// a card laid from the hand onto the pile (the right hand reaches with it), cards taken from the pile into the hand.
    /// A late join or a jump in the state shows everything at once.
    /// </summary>
    public sealed partial class PanTable
    {
        sealed class Fly
        {
            public Transform T;
            public Vector3 A, B;
            public Quaternion RA, RB;
            public float Start, Dur, Arc;
            public System.Action Done;
        }

        const int FanMax = 12;
        const float DealStep = 0.065f, DealFly = 0.3f;

        readonly List<Transform> _pileObj = new();
        readonly List<int> _pileIds = new();
        readonly List<Transform>[] _fan = new List<Transform>[PanState.Seats];
        readonly Transform[] _fanRoot = new Transform[PanState.Seats];
        readonly int[] _shown = new int[PanState.Seats];
        readonly float[] _hold = new float[PanState.Seats];
        readonly float[] _reachAt = { -9f, -9f, -9f, -9f, -9f, -9f };
        readonly Vector3[] _reachTo = new Vector3[PanState.Seats];
        readonly List<Fly> _flying = new();
        readonly List<Transform> _deck = new();
        int _deckLeft = PanCards.Count;
        readonly List<int> _dealTo = new();
        float _dealStart = -1f;
        int _dealNext;

        /// <summary>Cards in flight (tests).</summary>
        public int Flying => _flying.Count;

        void InitCards()
        {
            var deck = new GameObject("Deck") { layer = gameObject.layer }.transform;
            deck.SetParent(Model.Cards, false);
            deck.localPosition = new Vector3(0f, PanTableModel.SurfaceY, 0f);
            deck.localRotation = Quaternion.Euler(0f, 18f, 0f);
            for (int i = 0; i < PanCards.Count; i++)
            {
                var c = Model.Card(PanCardArt.Back, deck);
                c.localPosition = new Vector3(Mathf.Sin(i * 2.3f) * 0.0012f, 0.0008f + i * 0.0009f, Mathf.Cos(i * 1.7f) * 0.0012f);
                c.localRotation = Quaternion.Euler(-90f, 0f, 0f); // back up
                _deck.Add(c);
            }
            for (int s = 0; s < PanState.Seats; s++)
            {
                _fan[s] = new List<Transform>();
                _fanRoot[s] = new GameObject("Fan" + s) { layer = gameObject.layer }.transform;
                _fanRoot[s].SetParent(Model.Cards, false);
            }
        }

        Vector3 DeckTop => _deck.Count > 0 ? _deck[Mathf.Clamp(_deckLeft - 1, 0, _deck.Count - 1)].position + Vector3.up * 0.002f : Centre;

        /// <summary>Pile slot i of card c (local): a little scattered round the middle, face up.</summary>
        static void PileSlot(int i, int card, out Vector3 pos, out Quaternion rot)
        {
            uint h = (uint)(i * 7919 + card * 104729 + 17);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            float jx = ((h & 0xFF) / 255f - 0.5f) * 0.06f, jz = (((h >> 8) & 0xFF) / 255f - 0.5f) * 0.06f;
            float yaw = (((h >> 16) & 0xFF) / 255f - 0.5f) * 50f + i * 23f;
            pos = new Vector3(jx, PanTableModel.SurfaceY + 0.0012f + i * 0.0008f, jz);
            rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
        }

        void ApplyState(PanState old, bool first)
        {
            var s = State;
            bool newDeal = !first && s.Round != old.Round && s.Act == PanState.ActDeal && s.Phase == PanState.Playing;
            if (first || (s.Round != old.Round && !newDeal) || (s.Phase == PanState.Waiting && old.Phase != PanState.Waiting))
            {
                SyncAll();
                return;
            }
            if (newDeal)
            {
                StartDeal();
                return;
            }
            // Pile difference: what was taken off the top, what was laid on it.
            int p = 0;
            while (p < _pileIds.Count && p < s.PileCount && _pileIds[p] == s.PileCard(p)) p++;
            bool take = s.Act == PanState.ActTake && s.ActSeat >= 0;
            bool play = s.Act == PanState.ActPlay && s.ActSeat >= 0;
            for (int i = _pileObj.Count - 1; i >= p; i--)
            {
                var t = _pileObj[i];
                _pileObj.RemoveAt(i);
                _pileIds.RemoveAt(i);
                if (take) FlyTo(t, HoldPoint(s.ActSeat), transform.rotation * Quaternion.Euler(0f, SeatAngle(s.ActSeat) + 180f, 0f), 0.38f, (_pileObj.Count - i) * 0.07f, 0.12f, () => Destroy(t.gameObject));
                else Destroy(t.gameObject);
            }
            if (take) PanSounds.Flick(this);
            for (int i = p; i < s.PileCount; i++)
            {
                int card = s.PileCard(i);
                var t = Model.Card(card, Model.Cards);
                PileSlot(i, card, out var lp, out var lr);
                _pileObj.Add(t);
                _pileIds.Add(card);
                if (play)
                {
                    t.position = HoldPoint(s.ActSeat) + Vector3.up * 0.04f;
                    t.rotation = transform.rotation * Quaternion.Euler(0f, SeatAngle(s.ActSeat) + 180f, 0f) * Quaternion.Euler(20f, 0f, 0f);
                    float delay = (i - p) * 0.09f + 0.12f;
                    var tt = t;
                    FlyTo(t, transform.TransformPoint(lp), transform.rotation * lr, 0.34f, delay, 0.1f, () =>
                    {
                        tt.localPosition = lp;
                        tt.localRotation = lr;
                        PanSounds.Slap(this);
                    });
                }
                else
                {
                    t.localPosition = lp;
                    t.localRotation = lr;
                }
            }
            if ((play || take) && s.ActSeat >= 0)
            {
                _reachAt[s.ActSeat] = Time.time;
                // A short toss over the rail, not all the way to the pile (that made the player rise and plunge the head over the middle).
                _reachTo[s.ActSeat] = SeatWorld(s.ActSeat, new Vector3(0.06f, PanTableModel.SurfaceY + 0.09f, PanTableModel.StoolR - PanTableModel.R + 0.2f));
            }
            if (_dealStart < 0f) for (int i = 0; i < PanState.Seats; i++) _shown[i] = s.Count[i];
            if (s.Phase == PanState.Over && old.Phase == PanState.Playing) MiniGameSounds.Win(this);
        }

        /// <summary>Everything at once (join, jump): pile, counts, deck.</summary>
        void SyncAll()
        {
            foreach (var f in _flying) if (f.T != null && !_pileObj.Contains(f.T)) Destroy(f.T.gameObject);
            _flying.Clear();
            _dealStart = -1f;
            foreach (var t in _pileObj) if (t != null) Destroy(t.gameObject);
            _pileObj.Clear();
            _pileIds.Clear();
            for (int i = 0; i < State.PileCount; i++)
            {
                int card = State.PileCard(i);
                var t = Model.Card(card, Model.Cards);
                PileSlot(i, card, out var lp, out var lr);
                t.localPosition = lp;
                t.localRotation = lr;
                _pileObj.Add(t);
                _pileIds.Add(card);
            }
            for (int i = 0; i < PanState.Seats; i++) _shown[i] = State.Count[i];
            _deckLeft = State.Phase == PanState.Playing ? 0 : State.Phase == PanState.Waiting ? PanCards.Count : 0;
        }

        void StartDeal()
        {
            SyncAll();
            foreach (var t in _pileObj) if (t != null) Destroy(t.gameObject);
            _pileObj.Clear();
            _pileIds.Clear();
            _deckLeft = PanCards.Count;
            for (int i = 0; i < PanState.Seats; i++) _shown[i] = 0;
            _dealTo.Clear();
            var order = new List<int>();
            for (int k = 0; k < PanState.Seats; k++)
            {
                int seat = (State.ActSeat + k + PanState.Seats) % PanState.Seats;
                if (State.InGame(seat)) order.Add(seat);
            }
            if (order.Count == 0) { SyncAll(); return; }
            for (int i = 0; i < PanCards.Count; i++) _dealTo.Add(order[i % order.Count]);
            _dealStart = Time.time + 0.35f;
            _dealNext = 0;
            PanSounds.Shuffle(this);
        }

        void FlyTo(Transform t, Vector3 to, Quaternion rot, float dur, float delay, float arc, System.Action done)
        {
            _flying.Add(new Fly { T = t, A = t.position, B = to, RA = t.rotation, RB = rot, Start = Time.time + delay, Dur = dur, Arc = arc, Done = done });
        }

        void TickCards(float dt)
        {
            // Deal: one card after another from the deck to each player's hand.
            if (_dealStart >= 0f)
            {
                while (_dealNext < _dealTo.Count && Time.time >= _dealStart + _dealNext * DealStep)
                {
                    int seat = _dealTo[_dealNext++];
                    _deckLeft = PanCards.Count - _dealNext;
                    var t = Model.Card(PanCardArt.Back, Model.Cards);
                    t.position = DeckTop;
                    t.rotation = transform.rotation * Quaternion.Euler(-90f, 18f, 0f);
                    var tt = t;
                    int ss = seat;
                    FlyTo(t, HoldPoint(seat), transform.rotation * Quaternion.Euler(0f, SeatAngle(seat) + 180f, 0f), DealFly, 0f, 0.08f, () =>
                    {
                        Destroy(tt.gameObject);
                        _shown[ss] = Mathf.Min(_shown[ss] + 1, State.Count[ss]);
                    });
                    if (_dealNext % 3 == 1) PanSounds.Flick(this, 0.5f);
                }
                if (_dealNext >= _dealTo.Count && Time.time > _dealStart + _dealTo.Count * DealStep + DealFly + 0.1f)
                {
                    _dealStart = -1f;
                    for (int i = 0; i < PanState.Seats; i++) _shown[i] = State.Count[i];
                }
            }
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                var f = _flying[i];
                if (f.T == null) { _flying.RemoveAt(i); continue; }
                float k = (Time.time - f.Start) / f.Dur;
                if (k < 0f) continue;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
                f.T.position = Vector3.Lerp(f.A, f.B, e) + Vector3.up * (f.Arc * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k)));
                f.T.rotation = Quaternion.Slerp(f.RA, f.RB, e);
                if (k >= 1f)
                {
                    _flying.RemoveAt(i);
                    f.Done?.Invoke();
                }
            }
            for (int i = 0; i < _deck.Count; i++)
            {
                bool on = i < _deckLeft;
                if (_deck[i].gameObject.activeSelf != on) _deck[i].gameObject.SetActive(on);
            }
            UpdateFans(dt);
        }

        void UpdateFans(float dt)
        {
            int me = LocalSeat;
            for (int s = 0; s < PanState.Seats; s++)
            {
                bool seated = State.Seat[s] != PanState.Nobody && NetPlayer.Find(State.Seat[s]) != null;
                int count = seated ? _shown[s] : 0;
                _hold[s] = Mathf.MoveTowards(_hold[s], count > 0 ? 1f : 0f, dt * 2.5f);
                int n = s == me ? 0 : Mathf.Min(count, FanMax);
                var list = _fan[s];
                while (list.Count < n) list.Add(Model.Card(PanCardArt.Back, _fanRoot[s]));
                while (list.Count > n)
                {
                    Destroy(list[list.Count - 1].gameObject);
                    list.RemoveAt(list.Count - 1);
                }
                if (n == 0) continue;
                var root = _fanRoot[s];
                // Just above the (big, blocky) fist, leaning back a little towards the player's face.
                var seatRot = transform.rotation * Quaternion.Euler(0f, SeatAngle(s) + 180f, 0f);
                root.SetPositionAndRotation(HoldPoint(s) + Vector3.up * 0.055f + seatRot * new Vector3(0f, 0f, 0.035f), seatRot * Quaternion.Euler(22f, 0f, 0f));
                float step = Mathf.Min(10f, 70f / Mathf.Max(1, n));
                for (int i = 0; i < n; i++)
                {
                    float ang = ((n - 1) * 0.5f - i) * step;
                    var r = Quaternion.Euler(0f, 0f, ang);
                    list[i].localRotation = r;
                    list[i].localPosition = r * new Vector3(0f, PanCardArt.H * 0.42f, 0f) + new Vector3(0f, 0f, -i * 0.0011f);
                }
            }
        }

        float HoldWeight(int seat) => _hold[seat];

        /// <summary>Right hand out to the pile and back (0.75 s) after the seat laid or took cards.</summary>
        float ReachWeight(int seat, out Vector3 target)
        {
            target = _reachTo[seat];
            float t = (Time.time - _reachAt[seat]) / 0.75f;
            return t >= 0f && t < 1f ? Mathf.Sin(Mathf.PI * t) : 0f;
        }
    }
}
