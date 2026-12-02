using HideAndSeek.Characters;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Local player only: if the body ends up inside a wall (a teleport that skipped the CharacterController - body carry,
    /// a put-down spot, a late network correction) it cannot walk out by itself and looks frozen. Remembers the last spot
    /// where a standing player fit; after <see cref="StuckFor"/> s inside a wall the player is put back there (or on the
    /// nearest free spot). Off while seated, carried, busy, in a vehicle or a film. 2026-12-02.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class StuckGuard : MonoBehaviour
    {
        private const float StuckFor = 0.45f, SafeEvery = 0.2f, SafeReach = 4f;

        private NetPlayer _p;
        private CharacterController _cc;
        private Vector3 _safe;
        private bool _hasSafe;
        private float _stuck, _nextSafe;

        public static int Rescues { get; private set; }

        private void Awake()
        {
            _p = GetComponent<NetPlayer>();
            _cc = GetComponent<CharacterController>();
        }

        private bool Watching()
        {
            if (_p == null || _cc == null || !_cc.enabled || !_p.IsOwner || !_p.IsSpawned) return false;
            if (_p.Life.Value == LifeState.Dead || _p.Busy.Value || _p.Seat.Value >= 0) return false;
            if (_p.CarriedBy != null) return false;
            var carry = _p.CarryVar.Value;
            if (carry.Active && carry.PhaseValue != BodyCarryPhase.Hold) return false; // the step to the body / the put-down
            var mm = MatchManager.Instance;
            if (mm == null || mm.VanFilmHolds || (mm.Phase.Value == MatchPhase.Hiding && mm.IntroHoldsStart)) return false;
            if (mm.Phase.Value == MatchPhase.Loading) return false;
            return true;
        }

        private void LateUpdate()
        {
            if (!Watching()) { _stuck = 0f; return; }
            Vector3 pos = transform.position;
            float h = Mathf.Max(0.5f, _cc.height);
            if (!CapsuleRoom.Blocked(pos, h, transform))
            {
                _stuck = 0f;
                if (Time.time >= _nextSafe && (_p.Motor == null || _p.Motor.IsGrounded))
                {
                    _safe = pos;
                    _hasSafe = true;
                    _nextSafe = Time.time + SafeEvery;
                }
                return;
            }
            _stuck += Time.deltaTime;
            if (_stuck < StuckFor) return;
            _stuck = 0f;

            Vector3 to;
            if (_hasSafe && (_safe - pos).sqrMagnitude < SafeReach * SafeReach && !CapsuleRoom.Blocked(_safe, h, transform)) to = _safe;
            else if (!CapsuleRoom.NearestFree(pos, h, transform, out to)) { if (_hasSafe) to = _safe; else return; }
            Rescues++;
            Debug.Log($"[Stuck] {_p.Nick} was inside a wall at {pos}, moved to {to}");
            _p.TeleportLocal(to, transform.eulerAngles.y);
        }
    }
}
