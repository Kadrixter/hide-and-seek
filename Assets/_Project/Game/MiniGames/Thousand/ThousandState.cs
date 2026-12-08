using System.Globalization;
using System.Text;

namespace HideAndSeek.Game.MiniGames.Thousand
{
    /// <summary>
    /// What everybody may know about a TYSIĄC match (MatchManager.ThousandNet, one text): the players (their seats at the
    /// card table), the dealer, the scores, how many cards each holds (never which), the bidding, the musik once taken
    /// (face up for all), the trump, the trick on the table and the last one, tricks won, melds, the last deal's result,
    /// the score history and the last action. The cards in a hand go only to their owner (NetPlayer.ThousandHandRpc);
    /// the cards given away or laid aside are never in here.
    /// </summary>
    public sealed class ThousandState
    {
        public const int Max = ThousandGame.Max;

        public int Seq, Match, DealNo, Goal = 1000, N;
        public byte Phase;
        public readonly int[] Seat = new int[Max];
        public readonly int[] Score = new int[Max];
        public readonly int[] Count = new int[Max];
        public readonly int[] LastBid = new int[Max];
        public readonly int[] Melds = new int[Max];
        public readonly int[] Tricks = new int[Max];
        public readonly int[] DealPoints = new int[Max];
        public readonly int[] DealDelta = new int[Max];
        public bool HasResult;
        public int Dealer = -1, Bid, Declarer = -1, Turn = -1, Trump = -1, Leader = -1, LastLeader = -1, LastWinner = -1, Winner = -1;
        public double TurnEnds, HoldUntil;
        public string Trick = "", LastTrick = "", MusikShown = "", Note = "", History = "";
        /// <summary>Face-down cards in the middle: the musik(s) before they are taken; 2 players: the one laid aside.</summary>
        public int MusikHidden, Musik2Hidden, OutMusik, Discard;
        public byte Act;
        public int ActPlayer = -1, ActCard = -1;

        public bool Active => Phase >= ThousandGame.Bidding && Phase <= ThousandGame.DealOver;
        public bool Sits(int p) => p >= 0 && p < N && (N < 4 || p != Dealer);
        public int InDeal => N >= 3 ? 3 : N;

        public int PlayerOfSeat(int seat)
        {
            if (seat < 0) return -1;
            for (int p = 0; p < N; p++) if (Seat[p] == seat) return p;
            return -1;
        }

        public int NextActive(int p)
        {
            for (int k = 1; k <= N; k++)
            {
                int q = ((p + k) % N + N) % N;
                if (Sits(q)) return q;
            }
            return -1;
        }

        public int PlayerAt(int leader, int i)
        {
            int p = leader;
            for (int k = 0; k < i && p >= 0; k++) p = NextActive(p);
            return p;
        }

        public int TrickCount => Trick.Length;
        public int TrickCard(int i) => Trick[i] - 'a';
        public int LastTrickCard(int i) => LastTrick[i] - 'a';
        public int MusikShownMask => ThousandCards.FromText(MusikShown);

        /// <summary>Fills the public state from the referee's game.</summary>
        public void From(ThousandGame g)
        {
            N = g.N;
            Phase = g.Phase;
            Goal = g.Goal;
            DealNo = g.DealNo;
            for (int p = 0; p < Max; p++)
            {
                bool on = p < g.N;
                Seat[p] = on ? g.Seat[p] : -1;
                Score[p] = on ? g.Score[p] : 0;
                Count[p] = on ? ThousandCards.Bits(g.Hand[p]) : 0;
                LastBid[p] = on ? g.LastBid[p] : -1;
                Melds[p] = on ? g.Melds[p] : 0;
                Tricks[p] = on ? g.Tricks[p] : 0;
                DealPoints[p] = on ? g.DealPoints[p] : 0;
                DealDelta[p] = on ? g.DealDelta[p] : 0;
            }
            HasResult = g.HasResult;
            Dealer = g.Dealer;
            Bid = g.Bid;
            Declarer = g.Declarer;
            Turn = g.Turn;
            Trump = g.Trump;
            Leader = g.Leader;
            LastLeader = g.LastLeader;
            LastWinner = g.LastWinner;
            Winner = g.Winner;
            Trick = ThousandCards.Text(g.Trick);
            LastTrick = ThousandCards.Text(g.LastTrick);
            MusikShown = ThousandCards.Text(g.MusikShown);
            MusikHidden = ThousandCards.Bits(g.Musik);
            Musik2Hidden = ThousandCards.Bits(g.Musik2);
            OutMusik = ThousandCards.Bits(g.OutMusik);
            Discard = ThousandCards.Bits(g.Discard);
        }

        static void Ints(StringBuilder sb, int[] a, int n)
        {
            for (int i = 0; i < n; i++) sb.Append(i > 0 ? "," : "").Append(a[i].ToString(CultureInfo.InvariantCulture));
        }

        static void ReadInts(string s, int[] into)
        {
            var p = s.Split(',');
            for (int i = 0; i < into.Length; i++) into[i] = i < p.Length && p[i].Length > 0 ? int.Parse(p[i], CultureInfo.InvariantCulture) : 0;
        }

        public string Encode()
        {
            var ic = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(512);
            sb.Append("T1|").Append(Seq).Append('|').Append(Match).Append('|').Append(DealNo).Append('|').Append(Goal).Append('|').Append(N).Append('|').Append(Phase).Append('|');
            Ints(sb, Seat, Max); sb.Append('|');
            Ints(sb, Score, Max); sb.Append('|');
            Ints(sb, Count, Max); sb.Append('|');
            Ints(sb, LastBid, Max); sb.Append('|');
            Ints(sb, Melds, Max); sb.Append('|');
            Ints(sb, Tricks, Max); sb.Append('|');
            Ints(sb, DealPoints, Max); sb.Append('|');
            Ints(sb, DealDelta, Max); sb.Append('|');
            sb.Append(HasResult ? 1 : 0).Append('|').Append(Dealer).Append('|').Append(Bid).Append('|').Append(Declarer).Append('|').Append(Turn).Append('|')
              .Append(Trump).Append('|').Append(Leader).Append('|').Append(LastLeader).Append('|').Append(LastWinner).Append('|').Append(Winner).Append('|')
              .Append(TurnEnds.ToString("0.00", ic)).Append('|').Append(HoldUntil.ToString("0.00", ic)).Append('|')
              .Append(Trick).Append('|').Append(LastTrick).Append('|').Append(MusikShown).Append('|')
              .Append(MusikHidden).Append('|').Append(Musik2Hidden).Append('|').Append(OutMusik).Append('|').Append(Discard).Append('|')
              .Append(Act).Append('|').Append(ActPlayer).Append('|').Append(ActCard).Append('|')
              .Append(Note.Replace('|', '/')).Append('|').Append(History.Replace('|', '/'));
            return sb.ToString();
        }

        public static bool TryDecode(string s, ThousandState t)
        {
            if (string.IsNullOrEmpty(s) || !s.StartsWith("T1|")) return false;
            var f = s.Split('|');
            if (f.Length < 39) return false;
            var ic = CultureInfo.InvariantCulture;
            try
            {
                int i = 1;
                t.Seq = int.Parse(f[i++], ic);
                t.Match = int.Parse(f[i++], ic);
                t.DealNo = int.Parse(f[i++], ic);
                t.Goal = int.Parse(f[i++], ic);
                t.N = int.Parse(f[i++], ic);
                t.Phase = byte.Parse(f[i++], ic);
                ReadInts(f[i++], t.Seat);
                ReadInts(f[i++], t.Score);
                ReadInts(f[i++], t.Count);
                ReadInts(f[i++], t.LastBid);
                ReadInts(f[i++], t.Melds);
                ReadInts(f[i++], t.Tricks);
                ReadInts(f[i++], t.DealPoints);
                ReadInts(f[i++], t.DealDelta);
                t.HasResult = f[i++] == "1";
                t.Dealer = int.Parse(f[i++], ic);
                t.Bid = int.Parse(f[i++], ic);
                t.Declarer = int.Parse(f[i++], ic);
                t.Turn = int.Parse(f[i++], ic);
                t.Trump = int.Parse(f[i++], ic);
                t.Leader = int.Parse(f[i++], ic);
                t.LastLeader = int.Parse(f[i++], ic);
                t.LastWinner = int.Parse(f[i++], ic);
                t.Winner = int.Parse(f[i++], ic);
                t.TurnEnds = double.Parse(f[i++], ic);
                t.HoldUntil = double.Parse(f[i++], ic);
                t.Trick = f[i++];
                t.LastTrick = f[i++];
                t.MusikShown = f[i++];
                t.MusikHidden = int.Parse(f[i++], ic);
                t.Musik2Hidden = int.Parse(f[i++], ic);
                t.OutMusik = int.Parse(f[i++], ic);
                t.Discard = int.Parse(f[i++], ic);
                t.Act = byte.Parse(f[i++], ic);
                t.ActPlayer = int.Parse(f[i++], ic);
                t.ActCard = int.Parse(f[i++], ic);
                t.Note = f[i++];
                t.History = f[i++];
                return true;
            }
            catch (System.FormatException) { return false; }
            catch (System.OverflowException) { return false; }
        }

        public void CopyFrom(ThousandState o) => TryDecode(o.Encode(), this);

        /// <summary>
        /// The score history: one entry per finished deal, "seat:delta" pairs ("0:120/2:-40/3:30"; ';' between deals).
        /// Returns per deal the change for each table seat (int.MinValue = not in that deal / sat it out).
        /// </summary>
        public System.Collections.Generic.List<int[]> HistoryRows(int seats)
        {
            var rows = new System.Collections.Generic.List<int[]>();
            if (string.IsNullOrEmpty(History)) return rows;
            foreach (var deal in History.Split(';'))
            {
                if (deal.Length == 0) continue;
                var row = new int[seats];
                for (int i = 0; i < seats; i++) row[i] = int.MinValue;
                foreach (var pair in deal.Split('/'))
                {
                    int c = pair.IndexOf(':');
                    if (c <= 0) continue;
                    if (int.TryParse(pair.Substring(0, c), NumberStyles.Integer, CultureInfo.InvariantCulture, out int seat)
                        && int.TryParse(pair.Substring(c + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int d) && seat >= 0 && seat < seats) row[seat] = d;
                }
                rows.Add(row);
            }
            return rows;
        }
    }
}
