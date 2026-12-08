using System.Globalization;
using System.Text;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// What everybody may know about the card table (MatchManager.PanNet, one text): who sits where, who is ready,
    /// how many cards each player holds (never which), the pile (face up, public), whose turn it is and until when, who
    /// is out, the PAN of the last game, losses per seat, and the last action (for the animations). The cards in a
    /// hand go only to their owner (NetPlayer.PanHandRpc).
    /// </summary>
    public sealed class PanState
    {
        public const ulong Nobody = ulong.MaxValue;
        public const byte Waiting = 0, Playing = 1, Over = 2;
        public const byte ActNone = 0, ActDeal = 1, ActPlay = 2, ActTake = 3, ActLeave = 4, ActTimeout = 5;
        public const int Seats = PanGame.Seats;

        public int Seq, Round;
        public byte Phase;
        public readonly ulong[] Seat = new ulong[Seats];
        public readonly int[] Count = new int[Seats];
        public readonly int[] Losses = new int[Seats];
        public int Ready, Dealt, Left;
        public string Pile = "";
        public string OutOrder = "";
        public int Turn = -1, Pan = -1;
        /// <summary>Server time the current turn runs out (MatchManager.Now).</summary>
        public double TurnEnds;
        public byte Act;
        public int ActSeat = -1, ActCards;
        public string Note = "";
        /// <summary>Aces laid aside on the table per seat (card letters, seats split by ','; empty = none).</summary>
        public string Aside = "";
        /// <summary>The game chosen at the table before the deal (7.12): PAN or TYSIĄC (MatchManager.MiniThousand.cs).</summary>
        public byte Mode;
        public const byte ModePan = 0, ModeThousand = 1;

        public int AsideCard(int seat, int i) => AsideText(seat)[i] - 'a';
        public int AsideCount(int seat) => AsideText(seat).Length;

        string AsideText(int seat)
        {
            if (string.IsNullOrEmpty(Aside)) return "";
            var p = Aside.Split(',');
            return seat < p.Length ? p[seat] : "";
        }

        public PanState()
        {
            for (int i = 0; i < Seats; i++) Seat[i] = Nobody;
        }

        public int SeatOf(ulong id)
        {
            if (id == Nobody) return -1;
            for (int i = 0; i < Seats; i++) if (Seat[i] == id) return i;
            return -1;
        }

        public int Seated
        {
            get
            {
                int n = 0;
                foreach (var id in Seat) if (id != Nobody) n++;
                return n;
            }
        }

        public int Occupied
        {
            get
            {
                int m = 0;
                for (int i = 0; i < Seats; i++) if (Seat[i] != Nobody) m |= 1 << i;
                return m;
            }
        }

        public int PileCount => Pile.Length;
        public int PileCard(int i) => Pile[i] - 'a';
        public int Top => Pile.Length > 0 ? PileCard(Pile.Length - 1) : -1;
        public bool InGame(int seat) => (Dealt & (1 << seat)) != 0;
        public bool StillPlaying(int seat) => Phase == Playing && InGame(seat) && Count[seat] > 0 && (Left & (1 << seat)) == 0;

        public static string CardsText(System.Collections.Generic.IEnumerable<int> cards)
        {
            var sb = new StringBuilder();
            foreach (int c in cards) sb.Append((char)('a' + c));
            return sb.ToString();
        }

        public string Encode()
        {
            var sb = new StringBuilder(256);
            var ic = CultureInfo.InvariantCulture;
            sb.Append("P1|").Append(Seq).Append('|').Append(Round).Append('|').Append(Phase).Append('|');
            for (int i = 0; i < Seats; i++) sb.Append(i > 0 ? "," : "").Append(Seat[i] == Nobody ? "-" : Seat[i].ToString(ic));
            sb.Append('|');
            for (int i = 0; i < Seats; i++) sb.Append(i > 0 ? "," : "").Append(Count[i]);
            sb.Append('|');
            for (int i = 0; i < Seats; i++) sb.Append(i > 0 ? "," : "").Append(Losses[i]);
            sb.Append('|').Append(Ready).Append('|').Append(Dealt).Append('|').Append(Left).Append('|').Append(Pile).Append('|').Append(OutOrder);
            sb.Append('|').Append(Turn).Append('|').Append(Pan).Append('|').Append(TurnEnds.ToString("0.00", ic));
            sb.Append('|').Append(Act).Append('|').Append(ActSeat).Append('|').Append(ActCards).Append('|').Append(Note.Replace('|', '/'));
            sb.Append('|').Append(Aside).Append('|').Append(Mode);
            return sb.ToString();
        }

        public static bool TryDecode(string s, PanState into)
        {
            if (string.IsNullOrEmpty(s) || !s.StartsWith("P1|")) return false;
            var f = s.Split('|');
            if (f.Length < 19) return false;
            var ic = CultureInfo.InvariantCulture;
            try
            {
                into.Seq = int.Parse(f[1], ic);
                into.Round = int.Parse(f[2], ic);
                into.Phase = byte.Parse(f[3], ic);
                var ids = f[4].Split(',');
                var counts = f[5].Split(',');
                var losses = f[6].Split(',');
                for (int i = 0; i < Seats; i++)
                {
                    into.Seat[i] = i < ids.Length && ids[i] != "-" ? ulong.Parse(ids[i], ic) : Nobody;
                    into.Count[i] = i < counts.Length ? int.Parse(counts[i], ic) : 0;
                    into.Losses[i] = i < losses.Length ? int.Parse(losses[i], ic) : 0;
                }
                into.Ready = int.Parse(f[7], ic);
                into.Dealt = int.Parse(f[8], ic);
                into.Left = int.Parse(f[9], ic);
                into.Pile = f[10];
                into.OutOrder = f[11];
                into.Turn = int.Parse(f[12], ic);
                into.Pan = int.Parse(f[13], ic);
                into.TurnEnds = double.Parse(f[14], ic);
                into.Act = byte.Parse(f[15], ic);
                into.ActSeat = int.Parse(f[16], ic);
                into.ActCards = int.Parse(f[17], ic);
                into.Note = f[18];
                into.Aside = f.Length > 19 ? f[19] : "";
                into.Mode = f.Length > 20 && byte.TryParse(f[20], NumberStyles.Integer, ic, out byte mode) ? mode : ModePan;
                return true;
            }
            catch (System.FormatException) { return false; }
            catch (System.OverflowException) { return false; }
        }
    }
}
