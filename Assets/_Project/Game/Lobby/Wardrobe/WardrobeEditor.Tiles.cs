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
    /// re-rendered only while it moves or when its slot changes. Test switch <c>-szafafake21</c>: the slot shows
    /// <see cref="KlocekWear.ItemsPerSlot"/> tiles, repeating the wearables it really has (layout check only).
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
        /// <summary>Tiles shown for the current slot ("Brak" included).</summary>
        public int VisibleTiles => SlotItems(CurrentSlot) + 1;

        /// <summary>Test switch -szafafake21 given: the editor may fake a fuller catalogue (never without it).</summary>
        public static readonly bool FakeAllowed = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-szafafake21") >= 0;
        private int _fakeItems = -1;

        /// <summary>Tests (only with -szafafake21): show <paramref name="n"/> wearables per slot (repeating the real ones); -1 = the real catalogue.</summary>
        public void TestFakeItems(int n)
        {
            if (!FakeAllowed) return;
            _fakeItems = Mathf.Min(n, KlocekWear.ItemsPerSlot);
            if (_canvas != null && _tab != Tab.Face) ShowTiles(CurrentSlot);
        }

        /// <summary>Wearables shown in a slot.</summary>
        private int SlotItems(WearSlot slot)
        {
            int real = KlocekWear.ItemCount(slot);
            return _fakeItems >= 0 && real > 0 ? _fakeItems : Mathf.Min(real, KlocekWear.ItemsPerSlot);
        }

        /// <summary>The wearable a tile stands for (fake tiles repeat the real ones).</summary>
        private static int TileItem(WearSlot slot, int tile)
        {
            int real = KlocekWear.ItemCount(slot);
            return tile <= real || real <= 0 ? tile : (tile - 1) % real + 1;
        }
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
                t.Card = Card(page, null, x0 + (i % cols) * (w + gap), y0 + (i / cols) * (h + gap), w, h, () => PickItem(TileItem(CurrentSlot, item)));
                var bg = t.Card.Bg.transform;
                const float caption = 38f;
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
                t.Card.Label = UiKit.Label("Caption", bg, "", 17, TextAnchor.MiddleCenter, UiKit.TextDim, FontStyle.Bold);
                t.Card.Label.font = UiFonts.SemiBold;
                t.Card.Label.resizeTextForBestFit = true;
                t.Card.Label.resizeTextMinSize = 12;
                t.Card.Label.resizeTextMaxSize = 17;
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
                if (i > SlotItems(slot))
                {
                    t.Hover = t.HoverVel = 0f; // hidden tiles rest (shown again at scale 1)
                    continue;
                }
                bool over = shown && !PaletteOpen && RectTransformUtility.RectangleContainsScreenPoint(t.Card.Bg.rectTransform, pointer, null);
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
                int item = TileItem(slot, i);
                _thumbs.Render(t.Rt, slot, item, KlocekWear.DefaultColor(slot, item), skin, TileScale(i), TileYaw(i));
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
                _tiles[i].Card.Bg.gameObject.SetActive(i <= SlotItems(slot)); // slots with fewer wearables show fewer tiles
                _tiles[i].Card.Label.text = KlocekWear.ItemName(slot, TileItem(slot, i));
                _tiles[i].Dirty = true;
            }
        }
    }
}
