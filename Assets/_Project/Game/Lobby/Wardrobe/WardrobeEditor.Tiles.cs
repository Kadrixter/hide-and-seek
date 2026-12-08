using HideAndSeek.Characters;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, the wearable tiles: every tile shows the wearable itself (a 3D thumbnail from
    /// <see cref="WardrobeThumbs"/>, always in the item's own colour) with a small caption; "Brak" is a crossed-out
    /// box. Under the cursor a tile smoothly grows ~12 % and turns 35 degrees to the left, and smoothly comes back
    /// when the cursor leaves; each tile springs on its own (SmoothDamp, so a reversal mid-way stays smooth) and is
    /// re-rendered only while it moves or when its colour / slot changes.
    /// </summary>
    public partial class WardrobeEditor
    {
        public const float HoverScale = 1.12f, HoverYaw = 35f;
        private const float HoverTime = 0.075f; // SmoothDamp time: settles in ~0.2 s

        private sealed class Tile
        {
            public CardParts Card;
            public RectTransform Art;      // RawImage (thumbnail) or the "Brak" icon: what the hover animates
            public RawImage Image;
            public RenderTexture Rt;
            public float Hover, HoverVel, Rendered = -1f;
            public bool Dirty = true;
        }

        private WardrobeThumbs _thumbs;
        private readonly Tile[] _tiles = new Tile[KlocekWear.ItemsPerSlot + 1];
        private string _tilesKey;
        private RectTransform _testCursor;

        /// <summary>Tests: a cursor position (screen pixels) used instead of the mouse; null = the real mouse.</summary>
        public Vector2? TestPointer;

        public int TileCount => _tiles.Length;
        /// <summary>Hover progress of a tile, 0 = at rest .. 1 = fully hovered.</summary>
        public float TileHover(int i) => _tiles[i] != null ? _tiles[i].Hover : 0f;
        public float TileScale(int i) => Mathf.LerpUnclamped(1f, HoverScale, TileHover(i));
        public float TileYaw(int i) => HoverYaw * TileHover(i);
        public int ThumbRenders => _thumbs != null ? _thumbs.Renders : 0;

        /// <summary>Screen position of the middle of a tile (tests move <see cref="TestPointer"/> there).</summary>
        public Vector2 TileCenter(int i)
        {
            var rt = _tiles[i].Card.Bg.rectTransform;
            return RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
        }

        private void BuildTiles(RectTransform page, float x0, float y0, int cols, float w, float h, float gap)
        {
            _thumbs ??= new WardrobeThumbs(transform);
            for (int i = 0; i < _tiles.Length; i++)
            {
                int item = i;
                var t = new Tile();
                t.Card = Card(page, null, x0 + (i % cols) * (w + gap), y0 + (i / cols) * (h + gap), w, h, () => PickItem(item));
                var bg = t.Card.Bg.transform;
                const float caption = 30f;
                float art = Mathf.Min(w - 6f, h - caption - 4f);
                if (i == 0)
                {
                    var icon = UiKit.Rect("NoneIcon", bg);
                    icon.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4f - art * 0.5f), new Vector2(art, art));
                    var pic = UiKit.Image("Sign", icon, new Color(0.93f, 0.42f, 0.4f, 0.95f));
                    pic.sprite = WardrobeNoneIcon.Get();
                    pic.raycastTarget = false;
                    pic.rectTransform.Stretch(art * 0.06f);
                    t.Art = icon;
                }
                else
                {
                    var go = new GameObject("Thumb", typeof(RectTransform));
                    go.transform.SetParent(bg, false);
                    t.Image = go.AddComponent<RawImage>();
                    t.Image.raycastTarget = false;
                    t.Rt = _thumbs.NewTarget("WardrobeThumb_" + i);
                    t.Image.texture = t.Rt;
                    t.Art = t.Image.rectTransform;
                    t.Art.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -2f - art * 0.5f), new Vector2(art, art));
                }
                t.Card.Label = UiKit.Label("Caption", bg, "", 15, TextAnchor.MiddleCenter, UiKit.TextDim, FontStyle.Bold);
                t.Card.Label.font = UiFonts.SemiBold;
                t.Card.Label.resizeTextForBestFit = true;
                t.Card.Label.resizeTextMinSize = 10;
                t.Card.Label.resizeTextMaxSize = 15;
                t.Card.Label.raycastTarget = false;
                t.Card.Label.verticalOverflow = VerticalWrapMode.Truncate; // best fit shrinks long names into the strip
                t.Card.Label.lineSpacing = 0.85f;
                t.Card.Label.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 2f), new Vector2(-8f, caption));
                _tiles[i] = t;
            }
            _tilesKey = null;
        }

        private void DestroyTiles()
        {
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (_tiles[i]?.Rt != null)
                {
                    _tiles[i].Rt.Release();
                    Destroy(_tiles[i].Rt);
                }
                _tiles[i] = null;
            }
            _thumbs?.Dispose();
            _thumbs = null;
        }

        /// <summary>Hover springs + thumbnail renders (only tiles that moved or whose look changed).</summary>
        private void TickTiles()
        {
            if (_thumbs == null || _tiles[0] == null || _work == null) return;
            bool shown = _wearPage != null && _wearPage.gameObject.activeInHierarchy;
            var slot = CurrentSlot;
            Color32 skin = SkinTone;
            // Tiles keep the colour of their own item whatever is worn or picked (only the skin tone, bare legs, matters).
            string key = (int)slot + ":" + ColorUtility.ToHtmlStringRGB(skin);
            if (key != _tilesKey)
            {
                _tilesKey = key;
                foreach (var t in _tiles) t.Dirty = true;
            }

            Vector2 pointer = TestPointer ?? (Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1f, -1f));
            ShowTestCursor();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < _tiles.Length; i++)
            {
                var t = _tiles[i];
                if (i > KlocekWear.ItemCount(slot)) continue;
                bool over = shown && RectTransformUtility.RectangleContainsScreenPoint(t.Card.Bg.rectTransform, pointer, null);
                float target = over ? 1f : 0f;
                t.Hover = Mathf.SmoothDamp(t.Hover, target, ref t.HoverVel, HoverTime, Mathf.Infinity, dt);
                if (Mathf.Abs(t.Hover - target) < 0.0005f && Mathf.Abs(t.HoverVel) < 0.01f)
                {
                    t.Hover = target;
                    t.HoverVel = 0f;
                }
                if (t.Image == null)
                {
                    // "Brak": the icon itself grows and turns.
                    t.Art.localScale = Vector3.one * TileScale(i);
                    t.Art.localRotation = Quaternion.Euler(0f, TileYaw(i), 0f);
                    continue;
                }
                if (!shown || (!t.Dirty && Mathf.Abs(t.Hover - t.Rendered) < 0.0005f)) continue;
                _thumbs.Render(t.Rt, slot, i, KlocekWear.DefaultColor(slot, i), skin, TileScale(i), TileYaw(i));
                t.Rendered = t.Hover;
                t.Dirty = false;
            }
        }

        /// <summary>Tests: a small marker where the simulated cursor is (screenshots / video show no system cursor).</summary>
        private void ShowTestCursor()
        {
            if (_canvas == null) return;
            if (_testCursor == null && TestPointer.HasValue)
            {
                var img = UiKit.Image("TestCursor", _canvas.transform, Color.white);
                img.raycastTarget = false;
                _testCursor = img.rectTransform;
                _testCursor.anchorMin = _testCursor.anchorMax = _testCursor.pivot = new Vector2(0.5f, 0.5f);
                _testCursor.sizeDelta = new Vector2(16f, 16f);
                _testCursor.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var edge = UiStyle.SquareBorder("Edge", _testCursor, Color.black);
                edge.raycastTarget = false;
            }
            if (_testCursor == null) return;
            bool on = TestPointer.HasValue && TestPointer.Value.x >= 0f;
            _testCursor.gameObject.SetActive(on);
            if (on)
            {
                _testCursor.SetAsLastSibling();
                _testCursor.position = TestPointer.Value;
            }
        }

        private void ShowTiles(WearSlot slot)
        {
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (_tiles[i] == null) continue;
                _tiles[i].Card.Bg.gameObject.SetActive(i <= KlocekWear.ItemCount(slot)); // slots with fewer wearables show fewer tiles
                _tiles[i].Card.Label.text = KlocekWear.ItemName(slot, i);
                _tiles[i].Dirty = true;
            }
        }
    }
}
