using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// The card table on every peer: follows <see cref="MatchManager.PanNet"/> (seats, counts, pile, turn), shows the
    /// pile face up in the middle, the deck between games, a fan of card backs in the left hand of every seated
    /// player, and animates the deal, every card laid (from the hand to the pile) and taken (back into the hand).
    /// Six stools round a round table: seat s faces the centre from <see cref="SeatAngle"/>. The local player's own cards
    /// are in the HUD (<see cref="MiniGameHud"/>), never in the world.
    /// </summary>
    public sealed partial class PanTable : MiniTable
    {
        public override byte Game => MatchManager.GamePan;
        public override string Title => "Pan (karty)";
        public override int Places => PanState.Seats;
        protected override float StoolZ => PanTableModel.StoolR;
        protected override float TopY => PanTableModel.TopY;
        protected override float TableHalf => PanTableModel.R;
        public override float SurfaceY => PanTableModel.SurfaceY;
        public override ulong SeatPlayer(int seat) => seat >= 0 && seat < PanState.Seats ? State.Seat[seat] : PanState.Nobody;
        public override string SeatName(int seat) => "miejsce " + (seat + 1);
        public override bool Playing => State.Phase == PanState.Playing;
        /// <summary>A game is (or just was) on the table: the lamp is on.</summary>
        public bool GameOn => _hasState && State.Phase != PanState.Waiting && State.Seated > 0;

        public PanTableModel Model { get; private set; }
        public readonly PanState State = new();
        public int Version { get; private set; }
        string _lastNet;
        bool _hasState;

        /// <summary>Seat s sits at this yaw round the centre (degrees, clockwise from local +Z), facing the middle.</summary>
        public static float SeatAngle(int seat) => 30f + seat * 60f;

        static Vector3 Dir(int seat)
        {
            float a = SeatAngle(seat) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>Seat frame (local): origin on the floor under the stool, +Z towards the table centre, +X to the player's right.</summary>
        static Quaternion SeatRot(int seat) => Quaternion.Euler(0f, SeatAngle(seat) + 180f, 0f);
        static Vector3 SeatLocal(int seat, Vector3 p) => Dir(seat) * PanTableModel.StoolR + SeatRot(seat) * p;
        Vector3 SeatWorld(int seat, Vector3 p) => transform.TransformPoint(SeatLocal(seat, p));

        public override Vector3 SeatStand(int seat) => SeatWorld(seat, new Vector3(0f, 0.02f, 0f));
        public override float SeatYaw(int seat) => transform.eulerAngles.y + SeatAngle(seat) + 180f;
        public override Vector3 LeavePoint(int seat) => SeatWorld(seat, new Vector3(0f, 0.02f, -0.62f));
        public override Vector3 SeatTop(int seat) => SeatWorld(seat, new Vector3(0f, TableKit.StoolHeight + 0.034f, 0f));
        public override Vector3 TableEdge(int seat) => SeatWorld(seat, new Vector3(0f, PanTableModel.TopY, PanTableModel.StoolR - PanTableModel.R));
        protected override Vector3 HandRest(int seat) => SeatWorld(seat, new Vector3(0.19f, PanTableModel.TopY + 0.05f, PanTableModel.StoolR - PanTableModel.R + 0.04f));
        public override bool PromptNear(Vector3 eye) => Vector3.Distance(eye, Centre) <= 2.7f;

        /// <summary>Where the left fist holds the fan of cards (world).</summary>
        public Vector3 HoldPoint(int seat) => SeatWorld(seat, new Vector3(-0.05f, PanTableModel.TopY + 0.21f, 0.22f));

        /// <summary>The view from a stool: just in front of and above the own head (never behind it), looking down over the pile at the players opposite.</summary>
        public override void CameraPose(int seat, float zoom, out Vector3 pos, out Quaternion rot)
        {
            Vector3 d = Dir(seat);
            pos = transform.TransformPoint(d * Mathf.Min(0.74f * zoom, 0.8f) + Vector3.up * (PanTableModel.SurfaceY + 0.8f * zoom));
            Vector3 at = transform.TransformPoint(-d * 0.12f + Vector3.up * PanTableModel.SurfaceY);
            rot = Quaternion.LookRotation(at - pos, Vector3.up);
        }

        /// <summary>The seat of the local player, -1 = not seated here.</summary>
        public int LocalSeat => NetPlayer.Local != null ? State.SeatOf(NetPlayer.Local.NetworkObjectId) : -1;

        public static PanTable Create(Transform parent, Vector3 pos, Quaternion rot, Material template)
        {
            var go = new GameObject("PanTable") { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var t = go.AddComponent<PanTable>();
            t.Model = PanTableModel.Build(go.transform, template);
            t.InitCards();
            ChessLamp.Create(go.transform, () => t != null && t.GameOn, template, LobbyLayout.H - pos.y);
            return t;
        }

        void Update()
        {
            var mm = MatchManager.Instance;
            if (mm != null)
            {
                string net = mm.PanNet.Value.ToString();
                if (net != _lastNet)
                {
                    _lastNet = net;
                    var ns = new PanState();
                    if (PanState.TryDecode(net, ns)) OnState(ns);
                }
            }
            if (LocalSeat < 0 && PanHand.Mask != 0) PanHand.Clear();
            UpdateThousand(); // 7.12: a TYSIĄC match on this table (PanTable.Thousand.cs)
            TickCards(Time.deltaTime);
            DrivePoses();
        }

        void OnState(PanState ns)
        {
            var old = new PanState();
            PanState.TryDecode(State.Encode(), old);
            bool first = !_hasState;
            Copy(ns, State);
            _hasState = true;
            Version++;
            ApplyState(old, first);
            ApplyAside(!first);
        }

        static void Copy(PanState from, PanState to) => PanState.TryDecode(from.Encode(), to);

        // ================================================================ poses

        protected override void PoseInputs(int seat, out Vector3 reach, out float reachW, out float think, out Vector3 look, out float lean)
        {
            reach = HandRest(seat);
            reachW = 0f;
            think = 0f;
            bool myTurn = State.Phase == PanState.Playing && TurnSeat == seat;
            lean = myTurn ? 3f : 0f;
            look = transform.TransformPoint(new Vector3(0f, PanTableModel.SurfaceY, 0f));
            float k = ReachWeight(seat, out var target);
            if (k > 0.001f)
            {
                reach = target;
                reachW = k;
            }
            else if (myTurn)
            {
                // Own turn: eyes on the own cards now and then, else on the pile.
                if (Mathf.Repeat(Time.time * 0.31f + seat * 0.17f, 1f) < 0.45f) look = HoldPoint(seat) + Vector3.up * 0.05f;
            }
        }

        protected override float ApplyPose(BlockyCharacterActions act, int seat, float seed)
        {
            float w = base.ApplyPose(act, seat, seed);
            act.SetBoardHold(HoldPoint(seat), HoldWeight(seat));
            // The own arm stays hidden (the camera hangs right above it; the HUD shows the own cards).
            return seat == LocalSeat ? 0f : w;
        }
    }
}
