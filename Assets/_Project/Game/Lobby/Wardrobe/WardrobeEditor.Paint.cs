using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, the Twarz page: a 16x16 pixel canvas of the front of the head with four layers
    /// (<see cref="FaceFrame"/>: eyes open / closed = the whole face, mouth closed / open = drawn over it), brush,
    /// eraser, flood fill, eyedropper, a 24-colour palette + RGB sliders, undo / redo, clearing a layer, copying the
    /// open eyes / closed mouth as the start of the other frame and going back to the skin's face. The layer being
    /// edited is shown on the character (blink / mouth forced); "Podgląd animacji" lets him blink and talk instead.
    /// Drawing starts from the skin's face (<see cref="KlocekFace.AutoFrames"/>) the first time the canvas is touched.
    /// </summary>
    public partial class WardrobeEditor
    {
        public enum PaintTool { Brush, Eraser, Fill, Pick }

        private const int N = KlocekLook.FaceSize, Cell = 26;

        private static readonly string[] LayerNames = { "OCZY OTWARTE", "OCZY ZAMKNIĘTE", "BUZIA ZAMKNIĘTA", "BUZIA OTWARTA" };
        private static readonly string[] ToolNames = { "PĘDZEL", "GUMKA", "WYPEŁNIJ", "PIPETA" };
        private static readonly Color32[] Palette =
        {
            Hex(0x000000), Hex(0x3a2a22), Hex(0x6b4430), Hex(0x9a6a48), Hex(0xc8956c), Hex(0xe8b896), Hex(0xf5d6bc), Hex(0xffffff),
            Hex(0x7f8790), Hex(0x2b4f9e), Hex(0x3f9be0), Hex(0x6fd0ff), Hex(0x2e7d32), Hex(0x7cb342), Hex(0x6b3f1e), Hex(0xd9a441),
            Hex(0xc0392b), Hex(0xff6b6b), Hex(0xe86aa6), Hex(0x7b3fa0), Hex(0xf1c40f), Hex(0xf26b1d), Hex(0x8a1c1c), Hex(0x30201a),
        };

        private static Color32 Hex(int rgb) => KlocekWear.Hex(rgb);

        private FaceFrame _layer = FaceFrame.EyesOpen;
        private PaintTool _tool = PaintTool.Brush;
        private Color32 _paint = new Color32(0, 0, 0, 255);
        private bool _stroking, _animPreview;
        private int _lastPx = -1, _lastPy = -1;

        private RawImage _canvasImg;
        private Texture2D _canvasTex;
        private readonly Color32[] _shown = new Color32[N * N], _texPx = new Color32[N * N], _clean = new Color32[N * N];
        private readonly CardParts[] _layerCards = new CardParts[4], _toolCards = new CardParts[4], _paletteCards = new CardParts[24];
        private CardParts _copyCard, _animCard, _undoCard, _redoCard;
        private Image _paintChip;
        private Slider _r, _g, _b;

        private readonly List<KlocekLook> _undo = new List<KlocekLook>(), _redo = new List<KlocekLook>();
        private int _undoPushes;

        // ================================================================ page

        private void BuildFacePage(RectTransform page)
        {
            for (int i = 0; i < 4; i++)
            {
                int l = i;
                _layerCards[i] = Card(page, LayerNames[i], 30 + i * 166, 112, 158, 56, () => SetLayer((FaceFrame)l), 15);
            }
            var frame = UiKit.Image("CanvasFrame", page, new Color(0f, 0f, 0f, 0.5f));
            frame.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -182), new Vector2(N * Cell + 8, N * Cell + 8));
            _canvasTex = KlocekFace.NewTexture("WardrobeCanvas");
            var ci = UiKit.Rect("Canvas", page);
            ci.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -186), new Vector2(N * Cell, N * Cell));
            _canvasImg = ci.gameObject.AddComponent<RawImage>();
            _canvasImg.texture = _canvasTex;
            // Grid and the hair fringe band (the top 4 rows hide under the hair slab).
            for (int i = 1; i < N; i++)
            {
                var v = UiKit.Image("GridV", ci, new Color(0f, 0f, 0f, i % 4 == 0 ? 0.32f : 0.14f));
                v.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(i * Cell, 0), new Vector2(1, 0));
                v.raycastTarget = false;
                var h = UiKit.Image("GridH", ci, new Color(0f, 0f, 0f, i % 4 == 0 ? 0.32f : 0.14f));
                h.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -i * Cell), new Vector2(0, 1));
                h.raycastTarget = false;
            }
            var fringe = UiKit.Image("Fringe", ci, new Color(0.05f, 0.05f, 0.08f, 0.45f));
            fringe.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 4 * Cell));
            fringe.raycastTarget = false;
            var ft = UiKit.Label("FringeText", fringe.transform, "pod grzywką", 18, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.55f), FontStyle.Normal);
            ft.rectTransform.Stretch();

            float tx = 466, tw = 224;
            for (int i = 0; i < 4; i++)
            {
                int t = i;
                _toolCards[i] = Card(page, ToolNames[i], tx, 186 + i * 56, tw, 50, () => SetTool((PaintTool)t), 18);
            }
            _undoCard = Card(page, "COFNIJ", tx, 420, 108, 50, Undo, 16);
            _redoCard = Card(page, "PONÓW", tx + 116, 420, 108, 50, Redo, 16);
            Card(page, "WYCZYŚĆ WARSTWĘ", tx, 476, tw, 50, ClearLayer, 16);
            _copyCard = Card(page, "KOPIUJ", tx, 532, tw, 50, CopyIntoLayer, 15);
            Card(page, "TWARZ ZE SKINA", tx, 588, tw, 50, FaceFromSkin, 16);

            for (int i = 0; i < Palette.Length; i++)
            {
                int c = i;
                _paletteCards[i] = Card(page, null, 30 + (i % 12) * 55, 650 + (i / 12) * 55, 50, 50, () => SetPaint(Palette[c]));
                var chip = UiKit.Image("Chip", _paletteCards[i].Bg.transform, Palette[i]);
                chip.rectTransform.Stretch(6f);
                chip.raycastTarget = false;
            }
            var chipBg = UiKit.Image("PaintBg", page, new Color(0f, 0f, 0f, 0.5f));
            chipBg.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -766), new Vector2(84, 84));
            _paintChip = UiKit.Image("Paint", chipBg.transform, _paint);
            _paintChip.rectTransform.Stretch(6f);
            _r = Rgb(page, "R", 0, v => { _paint.r = (byte)v; _paintChip.color = _paint; });
            _g = Rgb(page, "G", 1, v => { _paint.g = (byte)v; _paintChip.color = _paint; });
            _b = Rgb(page, "B", 2, v => { _paint.b = (byte)v; _paintChip.color = _paint; });
            _animCard = Card(page, "PODGLĄD ANIMACJI", 30, 870, 300, 50, () => _animPreview = !_animPreview, 16);
            Label(page, "Oczy = cała twarz (gumka = kolor skóry).\nBuzia = nakładka (gumka = przezroczysto).", 346, 864, 350, 64, 16, UiKit.TextDim, TextAnchor.UpperLeft);
            SetPaint(_paint);
        }

        private Slider Rgb(RectTransform page, string name, int row, System.Action<float> set)
        {
            Label(page, name, 132, 766 + row * 28, 30, 28, 18, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            var s = UiKit.Slider("Rgb" + name, page, 0f, 255f, 0f, true, set);
            ((RectTransform)s.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(166, -766 - row * 28), new Vector2(500, 28));
            return s;
        }

        private void RefreshFaceUi()
        {
            for (int i = 0; i < 4; i++) Highlight(_layerCards[i], (int)_layer == i);
            for (int i = 0; i < 4; i++) Highlight(_toolCards[i], (int)_tool == i);
            for (int i = 0; i < Palette.Length; i++) Highlight(_paletteCards[i], Same(Palette[i], _paint));
            Highlight(_animCard, _animPreview);
            _copyCard.Label.text = _layer == FaceFrame.EyesClosed ? "KOPIUJ OCZY OTWARTE" : _layer == FaceFrame.MouthOpen ? "KOPIUJ BUZIĘ ZAMKNIĘTĄ" : "KOPIUJ (brak)";
            _copyCard.Button.interactable = _layer == FaceFrame.EyesClosed || _layer == FaceFrame.MouthOpen;
            _undoCard.Button.interactable = _undo.Count > 0;
            _redoCard.Button.interactable = _redo.Count > 0;
        }

        private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

        public void SetLayer(FaceFrame layer)
        {
            _layer = layer;
            RedrawCanvas();
        }

        public void SetTool(PaintTool tool) => _tool = tool;

        public void SetPaint(Color32 c)
        {
            c.a = 255;
            _paint = c;
            if (_paintChip != null) _paintChip.color = c;
            _r?.SetValueWithoutNotify(c.r);
            _g?.SetValueWithoutNotify(c.g);
            _b?.SetValueWithoutNotify(c.b);
            if (_tool == PaintTool.Eraser || _tool == PaintTool.Pick) _tool = PaintTool.Brush;
        }

        // ================================================================ frames

        private Color32 SkinTone => _me != null && _me.Character != null ? KlocekFace.SkinTone(_me.Character.CustomSkin, _me.Character.SkinIndex) : new Color32(221, 176, 140, 255);

        private Color32[][] Frames => _work.Face ?? (_me != null && _me.Character != null
            ? KlocekFace.AutoFrames(_me.Character.CustomSkin, _me.Character.SkinIndex) : KlocekFace.AutoFrames(null, 0));

        /// <summary>Makes the working look own a drawn face (a copy of the skin's) before the first change.</summary>
        private void EnsureFace()
        {
            if (_work.Face != null) return;
            _work.Face = _me != null && _me.Character != null ? KlocekFace.CopyOfAuto(_me.Character.CustomSkin, _me.Character.SkinIndex) : KlocekFace.CopyOfAuto(null, 0);
        }

        private static bool IsEyes(FaceFrame f) => f == FaceFrame.EyesOpen || f == FaceFrame.EyesClosed;

        /// <summary>Canvas picture: the edited layer in full, the other layer dimmed (eye layer + its mouth, or the face under the mouth).</summary>
        private void RedrawCanvas()
        {
            if (_canvasTex == null || _work == null) return;
            var f = Frames;
            bool eyes = IsEyes(_layer);
            var eyeFrame = f[eyes ? (int)_layer : (int)FaceFrame.EyesOpen];
            var mouthFrame = f[eyes ? (int)FaceFrame.MouthClosed : (int)_layer];
            Color32 skin = SkinTone;
            KlocekFace.Compose(eyeFrame, mouthFrame, skin, _clean);
            for (int i = 0; i < N * N; i++)
            {
                Color32 c = _clean[i];
                bool fromMouth = mouthFrame[i].a >= 128;
                if (eyes && fromMouth) c = Color32.Lerp(c, eyeFrame[i].a >= 128 ? eyeFrame[i] : skin, 0.5f);
                else if (!eyes && !fromMouth) c = Color32.Lerp(c, new Color32(20, 20, 24, 255), 0.45f);
                c.a = 255;
                _shown[i] = c;
            }
            KlocekFace.Upload(_canvasTex, _shown, _texPx);
        }

        private void FaceEdited()
        {
            MarkDirty();
            RedrawCanvas();
            if (_me != null && _me.Character != null) KlocekDresser.For(_me.Character)?.FaceChanged();
        }

        // ================================================================ painting

        private bool CanvasPixel(Vector2 screen, out int x, out int y)
        {
            x = y = -1;
            if (_canvasImg == null || !_canvasImg.isActiveAndEnabled) return false;
            var rt = _canvasImg.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local)) return false;
            Rect r = rt.rect;
            float u = (local.x - r.xMin) / r.width, v = (r.yMax - local.y) / r.height;
            if (u < 0f || u >= 1f || v < 0f || v >= 1f) return false;
            x = Mathf.Clamp((int)(u * N), 0, N - 1);
            y = Mathf.Clamp((int)(v * N), 0, N - 1);
            return true;
        }

        private bool OverCanvas(Vector2 screen) => _tab == Tab.Face && CanvasPixel(screen, out _, out _);

        private void TickPaint()
        {
            var mouse = Mouse.current;
            if (_tab != Tab.Face || mouse == null || _work == null) { _stroking = false; return; }
            Vector2 mp = mouse.position.ReadValue();
            bool inside = CanvasPixel(mp, out int px, out int py);
            if (mouse.leftButton.wasPressedThisFrame && inside)
            {
                ApplyTool(px, py, true);
                _stroking = _tool == PaintTool.Brush || _tool == PaintTool.Eraser;
                _lastPx = px;
                _lastPy = py;
            }
            else if (_stroking && mouse.leftButton.isPressed && inside && (px != _lastPx || py != _lastPy))
            {
                // Line from the last pixel so fast strokes stay connected.
                int dx = Mathf.Abs(px - _lastPx), dy = Mathf.Abs(py - _lastPy), n = Mathf.Max(dx, dy);
                for (int i = 1; i <= n; i++)
                    SetPixel(_layer, Mathf.RoundToInt(Mathf.Lerp(_lastPx, px, i / (float)n)), Mathf.RoundToInt(Mathf.Lerp(_lastPy, py, i / (float)n)), _tool == PaintTool.Eraser);
                _lastPx = px;
                _lastPy = py;
                FaceEdited();
            }
            if (!mouse.leftButton.isPressed) _stroking = false;
        }

        /// <summary>The current tool at pixel (x, y) of the current layer (rows from the top). Also used by tests.</summary>
        public void ApplyTool(int x, int y, bool undoStep)
        {
            if (_tool == PaintTool.Pick)
            {
                SetPaint(_clean[y * N + x]);
                _tool = PaintTool.Brush;
                return;
            }
            if (undoStep) PushUndo();
            EnsureFace();
            if (_tool == PaintTool.Fill) Fill(_layer, x, y);
            else SetPixel(_layer, x, y, _tool == PaintTool.Eraser);
            FaceEdited();
        }

        private void SetPixel(FaceFrame layer, int x, int y, bool erase)
        {
            if (x < 0 || y < 0 || x >= N || y >= N) return;
            EnsureFace();
            _work.Face[(int)layer][y * N + x] = erase ? new Color32(0, 0, 0, 0) : _paint;
        }

        private void Fill(FaceFrame layer, int x, int y)
        {
            var px = _work.Face[(int)layer];
            Color32 from = px[y * N + x];
            Color32 to = _paint;
            bool fromClear = from.a < 128;
            if (!fromClear && Same(from, to)) return;
            var stack = new Stack<int>();
            var seen = new bool[N * N];
            stack.Push(y * N + x);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                if (seen[i]) continue;
                seen[i] = true;
                Color32 c = px[i];
                bool match = fromClear ? c.a < 128 : c.a >= 128 && Same(c, from);
                if (!match) continue;
                px[i] = to;
                int cx = i % N, cy = i / N;
                if (cx > 0) stack.Push(i - 1);
                if (cx < N - 1) stack.Push(i + 1);
                if (cy > 0) stack.Push(i - N);
                if (cy < N - 1) stack.Push(i + N);
            }
        }

        // ================================================================ buttons

        private void PushUndo()
        {
            if (_work == null) return;
            _undo.Add(_work.Clone());
            _undoPushes++;
            if (_undo.Count > 60) _undo.RemoveAt(0);
            _redo.Clear();
        }

        public void Undo()
        {
            if (_undo.Count == 0) return;
            _redo.Add(_work.Clone());
            _work = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            LookChanged();
            RefreshAllTabs();
        }

        public void Redo()
        {
            if (_redo.Count == 0) return;
            _undo.Add(_work.Clone());
            _work = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            LookChanged();
            RefreshAllTabs();
        }

        public void ClearLayer()
        {
            PushUndo();
            EnsureFace();
            var px = _work.Face[(int)_layer];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            FaceEdited();
            Status("Warstwa wyczyszczona");
        }

        /// <summary>Closed eyes start as a copy of the open ones, the open mouth as a copy of the closed one.</summary>
        public void CopyIntoLayer()
        {
            FaceFrame src = _layer == FaceFrame.EyesClosed ? FaceFrame.EyesOpen : _layer == FaceFrame.MouthOpen ? FaceFrame.MouthClosed : _layer;
            if (src == _layer) return;
            PushUndo();
            EnsureFace();
            System.Array.Copy(_work.Face[(int)src], _work.Face[(int)_layer], N * N);
            FaceEdited();
            Status("Skopiowano - teraz popraw różnice");
        }

        private void FaceFromSkin()
        {
            PushUndo();
            _work.Face = null;
            LookChanged();
            RedrawCanvas();
            Status("Twarz ze skina");
        }

        // ================================================================ preview on the body

        private void TickPreview()
        {
            if (_me == null || _me.Character == null || HoldPreview) return;
            var d = KlocekDresser.For(_me.Character, false);
            if (d == null) return;
            if (_tab == Tab.Face && !_animPreview)
            {
                d.ForceEyes = _layer == FaceFrame.EyesClosed ? 1 : 0;
                d.ForceMouth = _layer == FaceFrame.MouthOpen ? 1 : 0;
            }
            else
            {
                d.ForceEyes = -1;
                d.ForceMouth = -1;
                // Animation preview: talks in bursts (1.4 s on, 0.9 s off).
                if (_tab == Tab.Face && Mathf.Repeat(Time.unscaledTime, 2.3f) < 1.4f) d.Talk = Mathf.Max(d.Talk, 0.5f);
            }
        }

        /// <summary>Tests: leave the body's forced eyes / mouth alone (the test sets them itself).</summary>
        public bool HoldPreview { get; set; }

        /// <summary>"Podgląd animacji" on / off (also tests).</summary>
        public void ToggleAnimPreview(bool on) => _animPreview = on;

        /// <summary>Tests: the face as drawn so far (null = the skin's).</summary>
        public Color32[][] WorkingFace => _work != null ? _work.Face : null;

        /// <summary>Tests: paint one pixel of a layer in a colour (makes the face drawn).</summary>
        public void TestPaint(FaceFrame layer, int x, int y, Color32 c)
        {
            if (_work == null) return;
            EnsureFace();
            c.a = 255;
            _work.Face[(int)layer][y * N + x] = c;
            FaceEdited();
        }

        /// <summary>Tests: erase one pixel of a layer.</summary>
        public void TestErase(FaceFrame layer, int x, int y)
        {
            if (_work == null) return;
            EnsureFace();
            _work.Face[(int)layer][y * N + x] = new Color32(0, 0, 0, 0);
            FaceEdited();
        }
    }
}
