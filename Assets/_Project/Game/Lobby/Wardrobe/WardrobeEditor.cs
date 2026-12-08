using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The lobby wardrobe's look editor (local, full screen): opens when the server lets the local player in
    /// (MatchManager.WardrobeUser), puts him on the mat in front of the open wardrobe and flies the player camera out
    /// in front of him. Tabs Twarz / Głowa / Tułów / Spodnie / Buty (WardrobeEditor.Ui.cs): face drawing
    /// (WardrobeEditor.Paint.cs) and the 13 wearables (3D tiles) + colour of each slot (WardrobeEditor.Wear.cs); the camera
    /// closes in on the part being edited and the body looks at it (<see cref="WardrobeFocus"/>, seen by everybody).
    /// Dragging the mouse over the 3D view turns the character, the wheel zooms. Every change saves itself
    /// (WardrobeEditor.Autosave.cs: the player's file + everybody, throttled, flushed on close); Wyjdź / Esc = leave,
    /// Domyślne = nothing worn, face from the skin. The colour of a wearable comes from a palette popup (WardrobeEditor.Palette.cs).
    /// </summary>
    [DefaultExecutionOrder(135)] // after the player camera / EmoteCamera (130): the camera is placed for rendering only
    public partial class WardrobeEditor : MonoBehaviour
    {
        public static WardrobeEditor Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._open;

        public enum Tab { Face, Head, Torso, Legs, Feet }

        private bool _open, _leaveSent;
        private NetPlayer _me;
        private KlocekLook _work;
        private Tab _tab = Tab.Torso;
        private float _yaw, _zoom = 1f, _openT;
        private bool _dragging, _inputWasDown;
        private Vector2 _lastMouse;
        private Light _keyLight;

        // Camera (moved for rendering only, put back into the eyes after it rendered).
        private Transform _cam;
        private Camera _camera;
        private bool _moved;
        private Vector3 _restPos, _camPos, _camFrom;
        private Quaternion _restRot, _camRot, _camFromRot;
        private bool _camInit;

        public Tab CurrentTab => _tab;
        public KlocekLook Working => _work;

        private void Awake()
        {
            Instance = this;
            Camera.onPostRender += OnAnyPostRender;
        }

        private void OnDestroy()
        {
            Camera.onPostRender -= OnAnyPostRender;
            if (_open) Close("destroyed");
            RestoreCamera();
            if (Instance == this) Instance = null;
        }

        // ================================================================ open / close

        private void Update()
        {
            var me = NetPlayer.Local;
            var mm = MatchManager.Instance;
            bool mine = me != null && mm != null && mm.WardrobePhase && mm.WardrobeUser.Value == me.OwnerClientId;
            if (!mine) _leaveSent = false;
            if (mine && !_open && !_leaveSent) Open(me);
            else if (!mine && _open) Close("server");
            if (!_open) return;
            _openT += Time.unscaledDeltaTime;
            TickInput();
            TickPaint();
            TickPreview();
            TickPalette();
            RefreshUi();
            TickTiles();
            TickAutosave();
        }

        private void Open(NetPlayer me)
        {
            var w = LobbyWardrobe.Instance;
            if (w == null) return;
            _open = true;
            _me = me;
            _openT = 0f;
            _zoom = 1f;
            _camInit = false;
            _work = me.Look != null ? me.Look.Clone() : new KlocekLook();
            _undo.Clear();
            _redo.Clear();
            ResetAutosave();
            _undoPushes = 0;
            _inputWasDown = true;
            _fakeItems = FakeAllowed ? KlocekWear.ItemsPerSlot : -1;
            LocalPlayerController.MenuOpen = true;
            if (me.InputReader != null) me.InputReader.SetCursorLocked(false);
            _yaw = w.StandYaw;
            me.TeleportLocal(w.StandWorld, _yaw);
            me.SetCinematicBody(true);
            me.LookPreviewing = true;
            var d = KlocekDresser.For(me.Character);
            if (d != null) d.Preview(_work);
            BuildUi();
            SetTab(Tab.Torso);
            if (_keyLight == null)
            {
                var lg = new GameObject("WardrobeKeyLight");
                lg.transform.SetParent(transform, false);
                _keyLight = lg.AddComponent<Light>();
                _keyLight.type = LightType.Spot;
                _keyLight.range = 6f;
                _keyLight.spotAngle = 55f;
                _keyLight.intensity = 1.3f;
                _keyLight.color = new Color(1f, 0.95f, 0.88f);
                _keyLight.shadows = LightShadows.None;
            }
            _keyLight.enabled = true;
            Vector3 stand = w.StandWorld;
            _keyLight.transform.SetPositionAndRotation(stand + w.Forward * 2.2f + Vector3.up * 2.6f + Quaternion.Euler(0f, w.StandYaw, 0f) * Vector3.right * 0.8f,
                Quaternion.LookRotation(stand + Vector3.up * 1.0f - (stand + w.Forward * 2.2f + Vector3.up * 2.6f)));
            Debug.Log($"[Wardrobe] editor opened ({_work})");
        }

        /// <summary>Leaves the editor; whatever was not saved yet is saved now (file + everybody).</summary>
        public void Close(string why)
        {
            if (!_open) return;
            ClosePalette();
            FlushSave(why);
            _open = false;
            var me = _me;
            if (me != null)
            {
                me.LookPreviewing = false;
                var d = me.Character != null ? KlocekDresser.For(me.Character, false) : null;
                if (d != null)
                {
                    d.ForceEyes = -1;
                    d.ForceMouth = -1;
                    d.SetLook(me.Look);
                }
                me.SetCinematicBody(false);
                if (me.IsSpawned && why != "server")
                {
                    me.RequestWardrobeRpc(false);
                    _leaveSent = true;
                }
            }
            LocalPlayerController.MenuOpen = false;
            if (me != null && me.InputReader != null) me.InputReader.SetCursorLocked(true);
            if (_keyLight != null) _keyLight.enabled = false;
            DestroyUi();
            RestoreCamera();
            Debug.Log($"[Wardrobe] editor closed ({why})");
        }

        /// <summary>Esc in the editor (GameHud): closes the colour palette if it is open, otherwise leaves (= Wyjdź).</summary>
        public static void EscPressed()
        {
            if (Instance == null || !Instance._open) return;
            if (Instance.PaletteOpen) Instance.ClosePalette();
            else Instance.Close("esc");
        }

        /// <summary>Wyjdź: leave the editor (the look is already saved / saved now).</summary>
        public void Exit() => Close("exit");

        public void ResetDefaults()
        {
            PushUndo();
            _work = new KlocekLook();
            LookChanged();
            RefreshAllTabs();
        }

        /// <summary>The working look changed (wearables / colours / whole face): show it on the body.</summary>
        private void LookChanged()
        {
            MarkDirty();
            if (_me == null || _me.Character == null) return;
            var d = KlocekDresser.For(_me.Character);
            if (d != null) d.Preview(_work);
        }

        public void SetTab(Tab tab)
        {
            ClosePalette();
            _tab = tab;
            var f = tab switch
            {
                Tab.Face => WardrobeFocus.Face,
                Tab.Head => WardrobeFocus.Head,
                Tab.Legs => WardrobeFocus.Legs,
                Tab.Feet => WardrobeFocus.Feet,
                _ => WardrobeFocus.Torso,
            };
            if (_me != null && _me.IsSpawned) _me.WardrobeFocusRpc((sbyte)f);
            _zoom = 1f;
            ShowTab();
        }

        // ================================================================ input

        private void TickInput()
        {
            var mouse = Mouse.current;
            if (_me == null || (mouse == null && !TestPointer.HasValue)) return;
            // Tests drive the same path with TestPointer / TestPress.
            Vector2 mp = TestPointer ?? mouse.position.ReadValue();
            bool down = TestPress ?? (mouse != null && mouse.leftButton.isPressed);
            bool pressed = down && !_inputWasDown;
            _inputWasDown = down;
            bool overUi = PaletteOpen || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());
            if (pressed && !overUi && !OverCanvas(mp)) { _dragging = true; _lastMouse = mp; }
            if (!down) _dragging = false;
            if (_dragging)
            {
                float dx = mp.x - _lastMouse.x;
                _lastMouse = mp;
                if (Mathf.Abs(dx) > 0.01f) TurnBy(-dx * 0.35f);
            }
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(wheel) > 0.01f && !overUi) _zoom = Mathf.Clamp(_zoom * (wheel > 0f ? 0.9f : 1.11f), 0.55f, 1.7f);
        }

        /// <summary>Character yaw on the mat (tests: the palette drag must not turn him).</summary>
        public float Yaw => _yaw;

        /// <summary>Turns the character on the mat (also used by tests).</summary>
        public void TurnBy(float degrees)
        {
            _yaw += degrees;
            if (_me != null) _me.Motor.SetLook(_yaw, 0f);
        }

        /// <summary>Tests: absolute yaw relative to facing the room.</summary>
        public void TurnTo(float degreesFromFront)
        {
            var w = LobbyWardrobe.Instance;
            if (w == null) return;
            _yaw = w.StandYaw + degreesFromFront;
            if (_me != null) _me.Motor.SetLook(_yaw, 0f);
        }

        // ================================================================ camera

        /// <summary>Camera framing of a tab: focus height on the body, distance, camera height above the focus.</summary>
        private (float y, float dist, float lift) Framing() => _tab switch
        {
            Tab.Face => (1.56f, 1.05f, 0.03f),
            Tab.Head => (1.68f, 1.45f, 0.2f),
            Tab.Legs => (0.5f, 1.75f, 0.35f),
            Tab.Feet => (0.14f, 1.3f, 0.5f),
            _ => (1.05f, 2.0f, 0.2f),
        };

        private void LateUpdate()
        {
            if (!_open || _me == null || _me.Camera == null || LobbyWardrobe.Instance == null) return;
            RestoreCamera();
            _cam = _me.Camera.transform;
            _camera = _me.Camera;
            _restPos = _cam.localPosition;
            _restRot = _cam.localRotation;
            var w = LobbyWardrobe.Instance;

            var (fy, dist, lift) = Framing();
            if (_openT < 1.2f) { fy = Mathf.Lerp(1.0f, fy, Mathf.Clamp01(_openT - 0.2f)); dist = Mathf.Lerp(2.8f, dist, Mathf.Clamp01(_openT - 0.2f)); }
            dist *= _zoom;
            Vector3 stand = _me.transform.position;
            Vector3 fwd = w.Forward;
            Vector3 focus = stand + Vector3.up * fy;
            Vector3 pos = focus + fwd * dist + Vector3.up * lift * Mathf.Max(0.6f, _zoom);
            // The UI panel covers the right part of the screen: aim right of the body so it stands in the free left part.
            Quaternion look = Quaternion.LookRotation(focus - pos, Vector3.up);
            float halfH = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * (focus - pos).magnitude;
            Vector3 aim = focus + (look * Vector3.right) * (halfH * _camera.aspect * 0.36f);
            Quaternion rot = Quaternion.LookRotation(aim - pos, Vector3.up);

            if (!_camInit)
            {
                _camInit = true;
                _camPos = pos;
                _camRot = rot;
                _camFrom = _cam.position;
                _camFromRot = _cam.rotation;
            }
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f);
            _camPos = Vector3.Lerp(_camPos, pos, k);
            _camRot = Quaternion.Slerp(_camRot, rot, k);
            float fly = Mathf.Clamp01(_openT / 0.9f);
            fly = fly * fly * (3f - 2f * fly);
            _cam.SetPositionAndRotation(Vector3.Lerp(_camFrom, _camPos, fly), Quaternion.Slerp(_camFromRot, _camRot, fly));
            _moved = true;
        }

        private void OnAnyPostRender(Camera c)
        {
            if (_moved && c == _camera) RestoreCamera();
        }

        private void RestoreCamera()
        {
            if (!_moved || _cam == null) return;
            _cam.localPosition = _restPos;
            _cam.localRotation = _restRot;
            _moved = false;
        }
    }
}
