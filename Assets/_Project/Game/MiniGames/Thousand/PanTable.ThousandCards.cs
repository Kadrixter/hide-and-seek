using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Thousand;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// TYSIĄC on the card table (PanTable.Thousand.cs), the cards after the deal: the musik (face down, then shown and
    /// taken by the declarer; 2 players: the other one laid aside), the cards given away, the trick in the middle and the
    /// won tricks stacked in front of their winners.
    /// </summary>
    public sealed partial class PanTable
    {
        // ================================================================ musik, given cards

        void SyncMusik()
        {
            if (_thDealStart >= 0f) return;
            var s = Thousand;
            int shown = s.MusikShownMask;
            if (s.Phase == ThousandGame.Bidding || s.Phase == ThousandGame.ChooseMusik)
            {
                int want = s.MusikHidden + s.Musik2Hidden;
                if (_thMusik.Count != want)
                {
                    foreach (var t in _thMusik) if (t != null) Destroy(t.gameObject);
                    _thMusik.Clear();
                    for (int k = 0; k < want; k++)
                    {
                        var t = Model.Card(PanCardArt.Back, Model.Cards);
                        t.SetPositionAndRotation(MusikSlot(k), transform.rotation * FaceDown(18f + k * 7f));
                        _thMusik.Add(t);
                    }
                }
                return;
            }
            if (shown != 0 && _thMusikDeal != s.Match * 1000 + s.DealNo)
            {
                // Taken: turned face up where it lies (2 players: the chosen one; the other goes aside face down).
                _thMusikDeal = s.Match * 1000 + s.DealNo;
                int chosen = s.N == 2 && s.ActCard == 1 && s.Act == ThousandGame.ActMusik ? 1 : 0;
                foreach (var t in _thMusik) if (t != null) Destroy(t.gameObject);
                _thMusik.Clear();
                var cards = ThousandCards.Sorted(shown);
                for (int i = 0; i < cards.Count; i++)
                {
                    var t = Model.Card(cards[i], Model.Cards);
                    int k = s.N == 2 ? chosen * 2 + i : i;
                    t.SetPositionAndRotation(MusikSlot(k) + Vector3.up * 0.004f, transform.rotation * FaceUp(0f));
                    _thMusik.Add(t);
                }
                if (s.N == 2)
                    for (int i = 0; i < s.OutMusik; i++)
                    {
                        var t = Model.Card(PanCardArt.Back, Model.Cards);
                        t.SetPositionAndRotation(transform.TransformPoint(new Vector3(0.36f, PanTableModel.SurfaceY + 0.0015f + i * 0.001f, -0.3f + i * 0.02f)), transform.rotation * FaceDown(40f + i * 9f));
                        _thAside.Add(t);
                    }
                _thMusikFlyAt = Time.time + 2.6f;
                _thMusikFlown = false;
                PanSounds.Flick(this);
            }
            if (!_thMusikFlown && _thMusikFlyAt > 0f && (Time.time >= _thMusikFlyAt || s.Phase == ThousandGame.Play))
            {
                _thMusikFlown = true;
                int seat = ThSeat(s.Declarer);
                foreach (var t in _thMusik)
                {
                    if (t == null) continue;
                    var tt = t;
                    if (seat >= 0) FlyTo(t, HoldPoint(seat), transform.rotation * Quaternion.Euler(0f, SeatAngle(seat) + 180f, 0f), 0.4f, 0f, 0.1f, () => { if (tt != null) Destroy(tt.gameObject); });
                    else Destroy(t.gameObject);
                }
                _thMusik.Clear();
            }
        }

        /// <summary>The declarer gave a card to each of the two others (backs fly), or laid two aside (2 players).</summary>
        void FlyGiven(ThousandState s)
        {
            int from = ThSeat(s.ActPlayer);
            if (from < 0) return;
            for (int i = 0; i < 2; i++)
            {
                var t = Model.Card(PanCardArt.Back, Model.Cards);
                t.SetPositionAndRotation(HoldPoint(from) + Vector3.up * 0.04f, transform.rotation * Quaternion.Euler(0f, SeatAngle(from) + 180f, 0f));
                var tt = t;
                if (s.N == 2)
                {
                    int k = i;
                    _thAside.Add(t);
                    FlyTo(t, DiscardSlot(from, k), SeatFaceDown(from, 12f * k), 0.35f, i * 0.12f, 0.08f, null);
                }
                else
                {
                    int to = ThSeat(s.NextActive(i == 0 ? s.Declarer : s.NextActive(s.Declarer)));
                    if (to < 0) { Destroy(t.gameObject); continue; }
                    FlyTo(t, HoldPoint(to), transform.rotation * Quaternion.Euler(0f, SeatAngle(to) + 180f, 0f), 0.45f, i * 0.15f, 0.12f, () => { if (tt != null) Destroy(tt.gameObject); });
                }
            }
            _reachAt[from] = Time.time;
            _reachTo[from] = SeatWorld(from, new Vector3(0.06f, PanTableModel.SurfaceY + 0.09f, PanTableModel.StoolR - PanTableModel.R + 0.2f));
            PanSounds.Flick(this);
        }

        // ================================================================ the trick

        void SyncTrick()
        {
            var s = Thousand;
            var want = new List<(int card, int seat)>();
            if (s.TrickCount > 0)
                for (int i = 0; i < s.TrickCount; i++) want.Add((s.TrickCard(i), ThSeat(s.PlayerAt(s.Leader, i))));
            else if (ThNow < s.HoldUntil)
                for (int i = 0; i < s.LastTrick.Length; i++) want.Add((s.LastTrickCard(i), ThSeat(s.PlayerAt(s.LastLeader, i))));
            // Gone from the table: a finished trick goes face down onto its winner's pile.
            for (int i = _thOnTable.Count - 1; i >= 0; i--)
            {
                var e = _thOnTable[i];
                if (want.Exists(w => w.card == e.card)) continue;
                _thOnTable.RemoveAt(i);
                if (e.t == null) continue;
                int win = ThSeat(s.LastWinner);
                bool collected = win >= 0 && s.LastTrick.IndexOf((char)('a' + e.card)) >= 0;
                var tt = e.t;
                if (collected)
                {
                    FlyTo(e.t, StackSlot(win, _thStack[win].Count + 1), SeatFaceDown(win, e.card * 3f % 20f), 0.42f, 0f, 0.1f, () => { if (tt != null) Destroy(tt.gameObject); });
                    PanSounds.Flick(this, 0.6f);
                }
                else Destroy(e.t.gameObject);
            }
            for (int i = 0; i < want.Count; i++)
            {
                var (card, seat) = want[i];
                if (_thOnTable.Exists(e => e.card == card) || seat < 0) continue;
                var t = Model.Card(card, Model.Cards);
                Vector3 to = TrickSlot(seat, i);
                Quaternion rot = SeatFaceUp(seat);
                bool fresh = card == s.ActCard && (s.Act == ThousandGame.ActPlay || s.Act == ThousandGame.ActMeld) && _thOnTable.Count == i;
                if (fresh)
                {
                    t.SetPositionAndRotation(HoldPoint(seat) + Vector3.up * 0.04f, transform.rotation * Quaternion.Euler(0f, SeatAngle(seat) + 180f, 0f) * Quaternion.Euler(20f, 0f, 0f));
                    FlyTo(t, to, rot, 0.32f, 0.08f, 0.1f, () => PanSounds.Slap(this));
                    _reachAt[seat] = Time.time;
                    _reachTo[seat] = SeatWorld(seat, new Vector3(0.06f, PanTableModel.SurfaceY + 0.09f, PanTableModel.StoolR - PanTableModel.R + 0.2f));
                }
                else t.SetPositionAndRotation(to, rot);
                _thOnTable.Add((card, seat, t));
            }
        }

        /// <summary>Face-down piles of won tricks next to each player (one card per trick).</summary>
        void SyncStacks()
        {
            var s = Thousand;
            for (int seat = 0; seat < PanState.Seats; seat++)
            {
                if (_thStack[seat] == null) _thStack[seat] = new List<Transform>();
                int p = s.PlayerOfSeat(seat);
                int n = p >= 0 ? s.Tricks[p] : 0;
                if (p >= 0 && p == s.LastWinner && ThNow < s.HoldUntil + 0.45) n = Mathf.Max(0, n - 1); // the last one is still flying
                var list = _thStack[seat];
                while (list.Count < n)
                {
                    int k = list.Count;
                    var t = Model.Card(PanCardArt.Back, Model.Cards);
                    t.SetPositionAndRotation(StackSlot(seat, k), SeatFaceDown(seat, (k * 37) % 23 - 11));
                    list.Add(t);
                }
                while (list.Count > n)
                {
                    if (list[list.Count - 1] != null) Destroy(list[list.Count - 1].gameObject);
                    list.RemoveAt(list.Count - 1);
                }
            }
        }
    }
}
