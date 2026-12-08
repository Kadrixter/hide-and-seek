using HideAndSeek.Game.MiniGames.Thousand;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Card table referee (server), TYSIĄC moves from the players' RPCs: bid / pas, the musik (2 players), the two
    /// cards away, the final declaration, a card (or a meld). Every move is checked by <see cref="ThousandGame"/>; a
    /// refused one only republishes (the client's HUD gets the true state back).
    /// </summary>
    public partial class MatchManager
    {
        int ThMover(NetPlayer pl)
        {
            int p = ThPlayerOf(pl);
            return p >= 0 && _th.Running && _th.Turn == p ? p : -1;
        }

        void ThRefuse(NetPlayer pl, string what, string why)
        {
            Debug.Log($"[Thousand] {pl?.Nick} cannot {what}: {why}");
            PublishThousand(_ths.Note);
        }

        public void ServerThousandBid(NetPlayer pl, int value)
        {
            if (pl == null || !IsServer) return;
            int p = ThMover(pl);
            if (p < 0 || _th.Phase != ThousandGame.Bidding) { if (_thOn) ThRefuse(pl, $"bid {value}", "not his turn"); return; }
            byte phase = _th.Phase;
            if (value <= 0)
            {
                _th.DoPass(p);
                _thTimeouts[p] = 0;
                AfterThousandMove($"{pl.Nick}: pas", phase);
                return;
            }
            if (!_th.CanBid(p, value, out string why)) { ThRefuse(pl, $"bid {value}", why); return; }
            _th.DoBid(p, value);
            _thTimeouts[p] = 0;
            AfterThousandMove($"{pl.Nick}: {value}", phase);
        }

        public void ServerThousandMusik(NetPlayer pl, int which)
        {
            if (pl == null || !IsServer) return;
            int p = ThMover(pl);
            byte phase = _th.Phase;
            if (p < 0 || !_th.DoChooseMusik(p, which)) { if (_thOn) ThRefuse(pl, $"take musik {which}", "not now"); return; }
            _thTimeouts[p] = 0;
            AfterThousandMove($"{pl.Nick} bierze musik {which + 1}", phase);
        }

        public void ServerThousandGive(NetPlayer pl, int a, int b)
        {
            if (pl == null || !IsServer) return;
            int p = ThMover(pl);
            if (p < 0) { if (_thOn) ThRefuse(pl, "give", "not his turn"); return; }
            if (!_th.CanGive(p, a, b, out string why)) { ThRefuse(pl, "give", why); return; }
            byte phase = _th.Phase;
            _th.DoGive(p, a, b);
            _thTimeouts[p] = 0;
            AfterThousandMove(_th.N == 2 ? $"{pl.Nick} odkłada 2 karty" : $"{pl.Nick} oddaje po karcie: {ThNick(_th.GiveTarget(0))} i {ThNick(_th.GiveTarget(1))}", phase);
        }

        public void ServerThousandRaise(NetPlayer pl, int value)
        {
            if (pl == null || !IsServer) return;
            int p = ThMover(pl);
            if (p < 0) { if (_thOn) ThRefuse(pl, $"declare {value}", "not his turn"); return; }
            if (!_th.CanRaise(p, value, out string why)) { ThRefuse(pl, $"declare {value}", why); return; }
            byte phase = _th.Phase;
            int before = _th.Bid;
            _th.DoRaise(p, value);
            _thTimeouts[p] = 0;
            AfterThousandMove(value > before ? $"{pl.Nick} podwyższa do {value}" : $"{pl.Nick} gra {value}", phase);
        }

        public void ServerThousandPlay(NetPlayer pl, int card, bool meld)
        {
            if (pl == null || !IsServer) return;
            int p = ThMover(pl);
            if (p < 0) { if (_thOn) ThRefuse(pl, "play", "not his turn"); return; }
            if (Now < _thHoldUntil) { ThRefuse(pl, "play", "the last trick is still on the table"); return; }
            if (!_th.CanPlay(p, card, meld, out string why)) { ThRefuse(pl, $"play {(card >= 0 && card < ThousandCards.Count ? ThousandCards.Name(card) : card.ToString())}", why); return; }
            byte phase = _th.Phase;
            _th.PlayCard(p, card, meld);
            _thTimeouts[p] = 0;
            string what = meld ? $"{pl.Nick} melduje {ThousandCards.SuitAdjective(ThousandCards.Suit(card))} ({ThousandCards.MeldValue[ThousandCards.Suit(card)]}) - atut {ThousandCards.SuitName(ThousandCards.Suit(card))}"
                : $"{pl.Nick}: {ThousandCards.Name(card)}";
            AfterThousandMove(what, phase);
        }

        /// <summary>After any move (or the clock's): the trick pause, the deal's end, publish.</summary>
        private void AfterThousandMove(string note, byte phaseBefore)
        {
            if (phaseBefore == ThousandGame.Play && _th.TrickClosed)
            {
                _thHoldUntil = Now + ThousandTrickHold;
                if (_th.LastTrick.Count > 0) note += $" - lewę bierze {ThNick(_th.LastWinner)}";
            }
            if (_th.Phase == ThousandGame.DealOver || _th.Phase == ThousandGame.MatchOver)
            {
                Debug.Log($"[Thousand] {note}");
                ThousandDealDone();
                return;
            }
            PublishThousand(note);
            if (phaseBefore != _th.Phase || _th.Phase != ThousandGame.Play || _th.TrickClosed) Debug.Log($"[Thousand] {note} -> phase {_th.Phase}, turn {ThNick(_th.Turn)}, bid {_th.Bid}");
        }
    }
}
