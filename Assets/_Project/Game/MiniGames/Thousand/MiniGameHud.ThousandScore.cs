using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.MiniGames.Thousand;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// TYSIĄC on the HUD: the musik shown to everybody once the bidding is won (until the first card), the score table
    /// after every deal (role, points made, the change, the total) and the final table of the match between games (every
    /// deal's changes per player and the totals, the winner on top).
    /// </summary>
    public sealed partial class MiniGameHud
    {
        GameObject _thScore;
        Text _thScoreTitle;
        readonly Text[] _thCols = new Text[5];
        bool _thScoreLobby;
        int _thScoreKey = -1;
        GameObject _thMusik;
        Text _thMusikTitle;
        readonly RawImage[] _thMusikCards = new RawImage[3];
        int _thMusikKey = -1;

        /// <summary>The score table after a deal / at the end is up (tests).</summary>
        public static bool ThousandScoreShown { get; private set; }
        public static bool ThousandFinalShown { get; private set; }
        /// <summary>Cards of the musik shown on the HUD (tests).</summary>
        public static int ThousandMusikShown { get; private set; }

        const float ColW = 150f, RowH = 31f;

        void BuildThousandScore(Transform root)
        {
            var panel = UiStyle.Panel("ThousandScore", root, new Color(0.05f, 0.055f, 0.06f, 0.93f));
            _thScore = panel.gameObject;
            _thScoreTitle = UiKit.Label("Title", panel.transform, "", 28, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
            _thScoreTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(-30, 40));
            _thScoreTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            for (int i = 0; i < _thCols.Length; i++)
            {
                var c = UiKit.Label("Col" + i, panel.transform, "", 22, i == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperCenter, UiKit.Text);
                c.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20f + i * ColW, -66f), new Vector2(ColW, 600f));
                c.lineSpacing = 1.12f;
                c.supportRichText = true;
                c.horizontalOverflow = HorizontalWrapMode.Overflow;
                _thCols[i] = c;
            }
            _thScore.SetActive(false);
        }

        /// <summary>The deal's table (<paramref name="lobby"/> false) or the final one between games; null = off.</summary>
        void ShowThousandScore(PanTable t, bool lobby)
        {
            bool on = t != null;
            ThousandScoreShown = on && !lobby;
            ThousandFinalShown = on && lobby;
            if (!on)
            {
                _thScoreLobby = false;
                if (_thScore != null && _thScore.activeSelf) _thScore.SetActive(false);
                return;
            }
            if (_thScore == null) BuildThousandScore(_canvas.transform);
            _thScoreLobby = lobby;
            if (!_thScore.activeSelf) _thScore.SetActive(true);
            var s = t.Thousand;
            int key = s.Seq * 2 + (lobby ? 1 : 0);
            if (key == _thScoreKey) return;
            _thScoreKey = key;
            int me = t.ThousandLocal;
            int rows = lobby ? FillFinal(t, me) : FillDeal(t, me);
            float h = 66f + rows * RowH * 1.12f + 24f;
            // Wide enough for the title (2 players: only 3 columns); the columns centred in it.
            float cols = _thUsedCols * ColW, w = Mathf.Max(40f + cols, _thScoreTitle.preferredWidth + 60f);
            for (int i = 0; i < _thCols.Length; i++) _thCols[i].rectTransform.anchoredPosition = new Vector2((w - cols) * 0.5f + i * ColW, -66f);
            var rt = (RectTransform)_thScore.transform;
            if (lobby) rt.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 466f), new Vector2(w, h));
            else rt.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(w, h));
        }

        int _thUsedCols = 5;

        static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

        int FillDeal(PanTable t, int me)
        {
            var s = t.Thousand;
            bool made = s.Declarer >= 0 && s.DealDelta[s.Declarer] > 0;
            string verb = s.Declarer == me ? (made ? "ugrywasz" : "nie ugrywasz") : $"{t.ThNick(s.Declarer)} {(made ? "ugrywa" : "nie ugrywa")}";
            _thScoreTitle.text = s.Declarer >= 0 ? $"Rozdanie {s.DealNo}: {verb} {s.Bid}" : $"Rozdanie {s.DealNo}";
            _thScoreTitle.color = made ? Good : Bad;
            var c = new System.Text.StringBuilder[5];
            for (int i = 0; i < 5; i++) c[i] = new System.Text.StringBuilder();
            c[0].Append("<b>Gracz</b>\n"); c[1].Append("<b>Rola</b>\n"); c[2].Append("<b>Punkty</b>\n"); c[3].Append("<b>Za rozdanie</b>\n"); c[4].Append("<b>Razem</b>\n");
            for (int p = 0; p < s.N; p++)
            {
                bool sat = s.Sits(p);
                c[0].Append(Who(t, p, me)).Append('\n');
                c[1].Append(!sat ? "rozdaje" : p == s.Declarer ? $"gra {s.Bid}" : "broni").Append('\n');
                string meld = sat && s.Melds[p] != 0 ? $" (m. {ThousandCards.MeldSum(s.Melds[p])})" : "";
                c[2].Append(sat ? s.DealPoints[p] + meld : "-").Append('\n');
                c[3].Append(sat ? Colored(s.DealDelta[p]) : "pauza").Append('\n');
                c[4].Append("<b>").Append(s.Score[p]).Append("</b>\n");
            }
            for (int i = 0; i < 5; i++) _thCols[i].text = c[i].ToString();
            _thUsedCols = 5;
            return s.N + 1;
        }

        static string Colored(int v) => v > 0 ? $"<color=#73F280>{Signed(v)}</color>" : v < 0 ? $"<color=#FF5A48>{v}</color>" : "0";

        int FillFinal(PanTable t, int me)
        {
            var s = t.Thousand;
            string win = s.Winner >= 0 ? Who(t, s.Winner, me) : "";
            _thScoreTitle.text = win.Length > 0 ? (s.Winner == me ? $"Koniec gry - wygrywasz ({s.Score[s.Winner]} pkt)" : $"Koniec gry - wygrywa {win} ({s.Score[s.Winner]} pkt)") : "Koniec gry";
            _thScoreTitle.color = Gold;
            var rows = s.HistoryRows(PanState.Seats);
            int first = Mathf.Max(0, rows.Count - 10);
            var c = new System.Text.StringBuilder[5];
            for (int i = 0; i < 5; i++) c[i] = new System.Text.StringBuilder();
            c[0].Append("<b>Rozdanie</b>\n");
            for (int p = 0; p < s.N && p < 4; p++) c[p + 1].Append("<b>").Append(Who(t, p, me)).Append("</b>\n");
            if (first > 0) { c[0].Append("...\n"); for (int p = 0; p < s.N && p < 4; p++) c[p + 1].Append('\n'); }
            for (int r = first; r < rows.Count; r++)
            {
                c[0].Append(r + 1).Append('\n');
                for (int p = 0; p < s.N && p < 4; p++)
                {
                    int seat = s.Seat[p], v = seat >= 0 ? rows[r][seat] : int.MinValue;
                    c[p + 1].Append(v == int.MinValue ? "-" : Colored(v)).Append('\n');
                }
            }
            c[0].Append("<b>Razem</b>\n");
            for (int p = 0; p < s.N && p < 4; p++) c[p + 1].Append(p == s.Winner ? $"<b><color=#FFD95A>{s.Score[p]}</color></b>\n" : $"<b>{s.Score[p]}</b>\n");
            for (int i = 0; i < 5; i++) _thCols[i].text = i <= s.N ? c[i].ToString() : "";
            _thUsedCols = 1 + Mathf.Max(1, s.N);
            return rows.Count - first + 2 + (first > 0 ? 1 : 0);
        }

        // ================================================================ the musik for everybody

        void BuildThousandMusik(Transform root)
        {
            var panel = UiStyle.Panel("ThousandMusik", root, new Color(0.05f, 0.055f, 0.06f, 0.85f));
            panel.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 90f), new Vector2(352f, 226f));
            _thMusik = panel.gameObject;
            _thMusikTitle = UiKit.Label("Title", panel.transform, "", 22, TextAnchor.MiddleCenter, UiKit.Text, FontStyle.Bold);
            _thMusikTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -19), new Vector2(-16, 30));
            for (int i = 0; i < _thMusikCards.Length; i++)
            {
                var go = new GameObject("Card" + i, typeof(RectTransform));
                go.transform.SetParent(panel.transform, false);
                var img = go.AddComponent<RawImage>();
                img.texture = PanCardArt.Atlas;
                img.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((i - 1) * 108f, 14f), new Vector2(100f, 147f));
                img.AddOutline(2f, 0.6f);
                img.raycastTarget = false;
                _thMusikCards[i] = img;
            }
            _thMusik.SetActive(false);
        }

        void ShowThousandMusik(PanTable t)
        {
            var s = t?.Thousand;
            int mask = s != null ? s.MusikShownMask : 0;
            ThousandMusikShown = mask != 0 ? ThousandCards.Bits(mask) : 0;
            bool on = mask != 0;
            if (!on)
            {
                if (_thMusik != null && _thMusik.activeSelf) _thMusik.SetActive(false);
                return;
            }
            if (_thMusik == null) BuildThousandMusik(_canvas.transform);
            if (!_thMusik.activeSelf) _thMusik.SetActive(true);
            int key = s.Match * 1000 + s.DealNo;
            if (key == _thMusikKey) return;
            _thMusikKey = key;
            int me = t.ThousandLocal;
            _thMusikTitle.text = s.Declarer == me ? "Musik - bierzesz go ty" : $"Musik - bierze {t.ThNick(s.Declarer)}";
            var cards = ThousandCards.Sorted(mask);
            float off = cards.Count == 2 ? 0.5f : 0f;
            for (int i = 0; i < _thMusikCards.Length; i++)
            {
                bool has = i < cards.Count;
                _thMusikCards[i].gameObject.SetActive(has);
                if (!has) continue;
                _thMusikCards[i].uvRect = PanCardArt.Uv(cards[i]);
                _thMusikCards[i].rectTransform.anchoredPosition = new Vector2((i - 1 + off) * 108f, 14f);
            }
        }
    }
}
