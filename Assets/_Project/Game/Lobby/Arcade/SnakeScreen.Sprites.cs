using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>Snake, food and bonus pixel art (one 7x7 cell per grid square).</summary>
    public sealed partial class SnakeScreen
    {
        public const int Cell = 7, GridX = 16, GridY = 10;

        private static readonly Color32 Outline = new(8, 48, 30, 255);
        private static readonly Color32 HeadCol = new(176, 255, 120, 255);
        private static readonly Color32 BodyNear = new(92, 232, 92, 255), BodyFar = new(28, 150, 96, 255);
        private static readonly Color32 Belly = new(18, 110, 64, 255);
        private static readonly Color32 Shine = new(210, 255, 190, 255);

        private static readonly string[] Apple =
        {
            "...23..",
            ".00200.",
            "0010000",
            "0100000",
            "0000000",
            ".00000.",
            "..444..",
        };
        private static readonly string[] Star =
        {
            "...0...",
            "..010..",
            "0011100",
            ".01110.",
            "..111..",
            ".01.10.",
            ".0...0.",
        };

        private static int Px(int cx) => GridX + cx * Cell;
        private static int Py(int cy) => GridY + cy * Cell;

        private void DrawFood(Vector2Int f, float t)
        {
            int bob = (int)(t * 3f) % 2;
            // soft pulse ring
            if ((int)(t * 4f) % 2 == 0)
            {
                var ring = new Color32(90, 20, 36, 255);
                _c.Set(Px(f.x) - 1, Py(f.y) - 1, ring); _c.Set(Px(f.x) + 7, Py(f.y) - 1, ring);
                _c.Set(Px(f.x) - 1, Py(f.y) + 7, ring); _c.Set(Px(f.x) + 7, Py(f.y) + 7, ring);
            }
            _c.Sprite(Apple, Px(f.x), Py(f.y) + bob, new[]
            {
                new Color32(232, 40, 64, 255), new Color32(255, 196, 200, 255), new Color32(120, 72, 30, 255),
                new Color32(90, 225, 80, 255), new Color32(150, 16, 40, 255),
            });
        }

        private void DrawBonus(Vector2Int b, float left, float t)
        {
            if (left < 2f && (int)(t * 10f) % 2 == 0) return;
            float hue = t * 3f;
            var edge = SnakeCanvas.Lerp(new Color32(255, 140, 20, 255), new Color32(255, 60, 30, 255), 0.5f + 0.5f * Mathf.Sin(hue));
            _c.Sprite(Star, Px(b.x), Py(b.y), new[] { edge, new Color32(255, 228, 70, 255) });
            // sparkles turning around the star
            int k = (int)(t * 8f) % 4;
            var sp = new Color32(255, 255, 220, 255);
            int x = Px(b.x), y = Py(b.y);
            if (k == 0) { _c.Set(x - 2, y + 8, sp); _c.Set(x + 8, y - 2, sp); }
            if (k == 1) { _c.Set(x + 3, y + 9, sp); _c.Set(x + 3, y - 3, sp); }
            if (k == 2) { _c.Set(x + 8, y + 8, sp); _c.Set(x - 2, y - 2, sp); }
            if (k == 3) { _c.Set(x - 3, y + 3, sp); _c.Set(x + 9, y + 3, sp); }
        }

        private static bool Adjacent(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;

        /// <summary>
        /// The snake as one outlined tube through its cells. Between two server steps it glides: the head is drawn
        /// <paramref name="k"/> of the way from Body[1] to Body[0], the tail end from <paramref name="tailFrom"/> to the
        /// last cell (k = 1: exactly on the cells). The body cells in between do not move, so their scales stay put.
        /// </summary>
        private void DrawSnake(List<Vector2Int> body, int dir, bool crashed, float t, float dim, float k, Vector2Int tailFrom)
        {
            int n = body.Count;
            if (n == 0) return;
            bool flash = crashed && (int)(t * 6f) % 2 == 0;
            if (n < 2 || !Adjacent(body[0], body[1])) k = 1f;
            bool tailGlide = k < 1f && Adjacent(tailFrom, body[n - 1]);
            // Path in pixels (cell origins): head, the body cells, the tail end.
            _path.Clear();
            _path.Add(Lerp(body.Count > 1 ? body[1] : body[0], body[0], k));
            for (int i = 1; i < n; i++) _path.Add(Pix(body[i]));
            if (tailGlide) _path.Add(Lerp(tailFrom, body[n - 1], k));
            int m = _path.Count;
            var line = Scale(crashed ? new Color32(50, 0, 0, 255) : Outline, dim);
            // Outline: every piece as a full 7 px wide band; then the fill 1 px inside it, so joints stay seamless.
            for (int j = m - 1; j >= 1; j--) Band(_path[j], _path[j - 1], 0, line);
            if (m == 1) Band(_path[0], _path[0], 0, line);
            for (int j = m - 1; j >= 1; j--)
            {
                float along = n <= 2 ? 0f : Mathf.Clamp01((j - 1f + k) / (n - 2f));
                Color32 fill = SnakeCanvas.Lerp(BodyNear, BodyFar, along);
                if (crashed) fill = flash ? new Color32(255, 70, 60, 255) : new Color32(120, 24, 24, 255);
                Band(_path[j], _path[j - 1], 1, Scale(fill, dim));
            }
            if (!crashed)
                for (int i = 1; i < n - 1; i++)
                {
                    // scale pattern fixed to the cell: a darker diamond on every other cell, a light glint on the rest
                    int x = Px(body[i].x), y = Py(body[i].y);
                    if (((body[i].x + body[i].y) & 1) == 0) { _c.Rect(x + 3, y + 2, 1, 3, Scale(Belly, dim)); _c.Rect(x + 2, y + 3, 3, 1, Scale(Belly, dim)); }
                    else _c.Set(x + 2, y + 4, Scale(Shine, dim));
                }
            // Head on top (lighter, outlined), eyes looking ahead.
            var h = _path[0];
            Color32 head = crashed ? (flash ? new Color32(255, 70, 60, 255) : new Color32(120, 24, 24, 255)) : HeadCol;
            _c.Rect(h.x, h.y, Cell, Cell, line);
            _c.Rect(h.x + 1, h.y + 1, Cell - 2, Cell - 2, Scale(head, dim));
            if (m > 1)
            {
                // the head blends into the neck: no outline on the side it comes from
                var nk = _path[1];
                var d = new Vector2Int(System.Math.Sign(nk.x - h.x), System.Math.Sign(nk.y - h.y));
                if (d.x != 0) _c.Rect(d.x > 0 ? h.x + Cell - 1 : h.x, h.y + 1, 1, Cell - 2, Scale(head, dim));
                if (d.y != 0) _c.Rect(h.x + 1, d.y > 0 ? h.y + Cell - 1 : h.y, Cell - 2, 1, Scale(head, dim));
            }
            DrawHead(h.x, h.y, dir, crashed, t, dim);
        }

        private readonly List<Vector2Int> _path = new();

        private static Vector2Int Pix(Vector2Int c) => new(Px(c.x), Py(c.y));

        private static Vector2Int Lerp(Vector2Int from, Vector2Int to, float k)
        {
            Vector2 a = Pix(from), b = Pix(to);
            Vector2 p = Vector2.Lerp(a, b, k);
            return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
        }

        /// <summary>Rectangle swept by a 7x7 cell moving from pixel origin a to b (axis aligned), shrunk by <paramref name="inset"/>.</summary>
        private void Band(Vector2Int a, Vector2Int b, int inset, Color32 c)
        {
            int x0 = Mathf.Min(a.x, b.x) + inset, y0 = Mathf.Min(a.y, b.y) + inset;
            int x1 = Mathf.Max(a.x, b.x) + Cell - 1 - inset, y1 = Mathf.Max(a.y, b.y) + Cell - 1 - inset;
            _c.Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1, c);
        }

        private void DrawHead(int x, int y, int dir, bool crashed, float t, float dim)
        {
            // forward / side unit vectors in pixels
            Vector2Int f = dir switch { 0 => Vector2Int.up, 1 => Vector2Int.right, 2 => Vector2Int.down, _ => Vector2Int.left };
            Vector2Int s = new Vector2Int(f.y, -f.x);
            // local (fwd 0..6 from the back, side -3..3) -> pixel
            Vector2Int P(int fw, int sd) => new Vector2Int(x + 3 + (fw - 3) * f.x + sd * s.x, y + 3 + (fw - 3) * f.y + sd * s.y);
            var white = Scale(new Color32(255, 255, 255, 255), dim);
            var black = new Color32(0, 0, 0, 255);
            foreach (int sg in new[] { -1, 1 })
            {
                if (crashed)
                {
                    // X eyes (3x3 cross)
                    foreach (var (a, b) in new[] { (2, 1), (3, 2), (4, 3), (4, 1), (2, 3) })
                    {
                        var px = P(a, b * sg);
                        _c.Set(px.x, px.y, black);
                    }
                    continue;
                }
                for (int a = 3; a <= 4; a++)
                for (int b = 1; b <= 2; b++)
                {
                    var px = P(a, b * sg);
                    _c.Set(px.x, px.y, white);
                }
                var pupil = P(4, 2 * sg); // pupils look ahead
                _c.Set(pupil.x, pupil.y, black);
            }
            // nostrils + flicking tongue
            if (!crashed && (int)(t * 2.5f) % 3 == 0)
            {
                var red = Scale(new Color32(255, 40, 70, 255), dim);
                var a1 = P(7, 0); var a2 = P(8, 0); var a3 = P(9, -1); var a4 = P(9, 1);
                _c.Set(a1.x, a1.y, red); _c.Set(a2.x, a2.y, red); _c.Set(a3.x, a3.y, red); _c.Set(a4.x, a4.y, red);
            }
        }

        private static Color32 Scale(Color32 c, float k) => k >= 0.999f ? c : new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
    }
}
