using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Kinematic shopping cart physics, the same on the server (a free cart rolling on its own) and on the pusher's
    /// client (the cart held in front of him): ground probe under the castors, a box sweep against the level (walls,
    /// parked cars, other carts, pillars) that ignores walkable surfaces, step / edge limits so a cart never climbs a
    /// kerb or rolls off a slab edge or down the stairs, and a depenetration fallback. A free cart is pulled down the
    /// slope (ramps), slowed by rolling resistance, keeps nearly no sideways speed (fixed rear castors) and turns with
    /// its velocity; it bounces off what it hits.
    /// </summary>
    public static class CartPhysics
    {
        public struct Body
        {
            public Vector3 Pos;
            public float Yaw;
            public Vector3 Vel;
            public bool Laden;
        }

        // Sweep box (cart space): basket and frame, the bottom well above the floor so ramps and joints never catch it.
        private static readonly Vector3 SweepCenter = new(0f, 0.62f, -0.05f), SweepHalf = new(0.3f, 0.4f, 0.57f);
        private const float Skin = 0.02f;
        public static readonly int Mask = ~((1 << 2) | (1 << PlayerAvatarBinder.LocalBodyLayer) | (1 << 9));

        private static readonly RaycastHit[] Hits = new RaycastHit[24];
        private static readonly Collider[] Overlap = new Collider[24];

        /// <summary>Colliders that never stop a cart: players' controllers, triggers, the cart's own box.</summary>
        private static bool Ignored(Collider c, Collider self)
        {
            if (c == null || c == self || c.isTrigger) return true;
            if (c is CharacterController) return true;
            return c.GetComponentInParent<NetPlayer>() != null;
        }

        /// <summary>Floor top under <paramref name="p"/> (searched from 0.9 m above to 1.4 m below), ignoring carts and players.</summary>
        public static bool Ground(Vector3 p, Collider self, out float y, out Vector3 normal)
        {
            y = p.y;
            normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.9f, Vector3.down, Hits, 2.3f, Mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                if (Ignored(h.collider, self) || h.collider.GetComponentInParent<ShoppingCart>() != null) continue;
                if (h.normal.y < 0.6f || h.distance >= best) continue;
                best = h.distance;
                y = h.point.y;
                normal = h.normal;
            }
            return best < float.MaxValue;
        }

        private static Quaternion Rot(float yaw) => Quaternion.Euler(0f, yaw, 0f);

        /// <summary>The cart box at this pose overlaps something solid.</summary>
        public static bool Blocked(Vector3 pos, float yaw, Collider self)
        {
            var rot = Rot(yaw);
            int n = Physics.OverlapBoxNonAlloc(pos + rot * SweepCenter, SweepHalf - Vector3.one * 0.01f, Overlap, rot, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Ignored(Overlap[i], self)) return true;
            return false;
        }

        /// <summary>
        /// Moves the box from <paramref name="from"/> towards <paramref name="to"/> (same yaw); stops at the first wall
        /// (returns false and its horizontal normal). Height follows the floor; a step or an edge also blocks.
        /// </summary>
        public static bool Move(Vector3 from, Vector3 to, float yaw, Collider self, out Vector3 reached, out Vector3 wallNormal)
        {
            reached = from;
            wallNormal = Vector3.zero;
            Vector3 d = to - from;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 1e-5f) return true;
            Vector3 dir = d / len;
            var rot = Rot(yaw);
            float free = len;
            int n = Physics.BoxCastNonAlloc(from + rot * SweepCenter, SweepHalf, dir, Hits, rot, len + Skin, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                if (Ignored(h.collider, self)) continue;
                if (h.distance <= 0f && h.point == Vector3.zero) continue; // started inside: depenetrated below
                if (h.normal.y > 0.55f) continue; // floor / ramp
                if (Vector3.Dot(h.normal, dir) > -0.05f) continue; // moving away from it
                float f = Mathf.Max(0f, h.distance - Skin);
                if (f < free)
                {
                    free = f;
                    wallNormal = new Vector3(h.normal.x, 0f, h.normal.z).normalized;
                }
            }
            Vector3 p = from + dir * free;
            bool ok = free >= len - 1e-4f;
            if (!Ground(p, self, out float gy, out _) || gy - from.y > StepUpLimit(from, p) || from.y - gy > CartTuning.StepDown)
            {
                // Edge, stairs or a kerb: stay where it was.
                wallNormal = -dir;
                return false;
            }
            p.y = gy;
            reached = p;
            return ok;
        }

        // Up a ramp the floor rises with the distance moved: allow that plus a small step.
        private static float StepUpLimit(Vector3 a, Vector3 b) => CartTuning.StepUp + new Vector2(b.x - a.x, b.z - a.z).magnitude * 0.3f;

        /// <summary>Pushes the box out of whatever it overlaps (horizontally). True = something was in the way.</summary>
        public static bool Depenetrate(ref Vector3 pos, float yaw, BoxCollider self)
        {
            if (self == null) return false;
            var rot = Rot(yaw);
            int n = Physics.OverlapBoxNonAlloc(pos + rot * SweepCenter, SweepHalf, Overlap, rot, Mask, QueryTriggerInteraction.Ignore);
            bool moved = false;
            for (int i = 0; i < n; i++)
            {
                var c = Overlap[i];
                if (Ignored(c, self)) continue;
                if (Physics.ComputePenetration(self, pos, rot, c, c.transform.position, c.transform.rotation, out var dir, out float dist))
                {
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 1e-6f) continue;
                    pos += dir.normalized * Mathf.Min(dist + 0.005f, 0.25f);
                    moved = true;
                }
            }
            return moved;
        }

        /// <summary>
        /// One step of a free cart. Returns the speed of a hit this step (0 = none) for the clank.
        /// </summary>
        public static float Roll(ref Body b, float dt, BoxCollider self)
        {
            if (!Ground(b.Pos, self, out float gy, out var n)) { b.Vel = Vector3.zero; return 0f; }
            b.Pos.y = gy;
            // Down the slope (ramps); flat floor: nothing.
            Vector3 pull = Vector3.ProjectOnPlane(Physics.gravity, n);
            pull.y = 0f;
            Vector3 v = b.Vel;
            v.y = 0f;
            float speed = v.magnitude;
            if (speed < 0.05f && pull.magnitude < CartTuning.StaticPull) { b.Vel = Vector3.zero; return 0f; }
            v += pull * dt;
            // Rolling resistance.
            speed = v.magnitude;
            float res = (b.Laden ? CartTuning.RollingRider : CartTuning.Rolling) * dt;
            v = speed > res ? v * ((speed - res) / speed) : Vector3.zero;
            // Fixed rear castors: nearly no sideways speed.
            Vector3 fwd = Rot(b.Yaw) * Vector3.forward;
            Vector3 along = fwd * Vector3.Dot(v, fwd);
            v = along + (v - along) * Mathf.Exp(-5f * dt);
            if (v.magnitude > CartTuning.MaxSpeed) v = v.normalized * CartTuning.MaxSpeed;
            // It turns into its own track (front or back first, whichever is nearer).
            speed = v.magnitude;
            if (speed > 0.2f)
            {
                float want = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(b.Yaw, want)) > 90f) want += 180f;
                float yaw = Mathf.MoveTowardsAngle(b.Yaw, want, speed * 25f * dt);
                if (!Blocked(b.Pos, yaw, self)) b.Yaw = yaw;
            }

            float hit = 0f;
            Vector3 target = b.Pos + v * dt;
            if (!Move(b.Pos, target, b.Yaw, self, out var reached, out var wall))
            {
                float into = -Vector3.Dot(v, wall);
                if (into > 0f)
                {
                    hit = into;
                    v += wall * into * (1f + CartTuning.Bounce);
                    v *= 0.8f;
                    // A glancing blow spins it a little.
                    float side = Vector3.Dot(Vector3.Cross(wall, Vector3.up), v);
                    float yaw = b.Yaw + Mathf.Clamp(side * 6f, -12f, 12f);
                    if (!Blocked(reached, yaw, self)) b.Yaw = yaw;
                }
                else v = Vector3.zero;
            }
            b.Pos = reached;
            if (Depenetrate(ref b.Pos, b.Yaw, self) && Ground(b.Pos, self, out float gy2, out _)) b.Pos.y = gy2;
            b.Vel = v;
            return hit;
        }
    }
}
