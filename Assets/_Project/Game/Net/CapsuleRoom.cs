using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// "Would a standing player fit here?" for teleports that skip the CharacterController (body carry step / end
    /// spot, the stuck guard). Walls only: the capsule starts 0.35 m above the feet (floors, ramps, kerbs and steps pass
    /// under it), is a bit thinner than the real one and ignores players, triggers, ragdolls, loose props and the
    /// layers of <see cref="BodyRoom.Mask"/>. 2026-12-02.
    /// </summary>
    public static class CapsuleRoom
    {
        private static readonly Collider[] Hits = new Collider[16];
        private static readonly RaycastHit[] RayHits = new RaycastHit[16];

        public const float Radius = 0.24f;

        /// <summary>True when a wall (or a car / a kinematic prop) is inside the capsule standing on <paramref name="feet"/>.</summary>
        public static bool Blocked(Vector3 feet, float height = 1.7f, Transform self = null)
        {
            // Standing / crouching: from 0.35 m up; lying (0.62 m capsule): lower and thinner, still inside the real one.
            float lift = Mathf.Min(0.35f, height * 0.25f);
            float r = Mathf.Min(Radius, (height - lift) * 0.5f - 0.03f);
            Vector3 a = feet + Vector3.up * (lift + r);
            Vector3 b = feet + Vector3.up * Mathf.Max(lift + r, height - r - 0.05f);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, r, Hits, BodyRoom.Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (IsWall(Hits[i], self)) return true;
            return false;
        }

        /// <summary>A wall between <paramref name="from"/> and <paramref name="to"/> (thin ray, same filter).</summary>
        public static bool WallBetween(Vector3 from, Vector3 to, Transform self = null, Transform other = null)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 1e-4f) return false;
            int n = Physics.RaycastNonAlloc(from, d / len, RayHits, len, BodyRoom.Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = RayHits[i].collider;
                if (other != null && c != null && c.transform.IsChildOf(other)) continue;
                if (IsWall(c, self)) return true;
            }
            return false;
        }

        /// <summary>
        /// The nearest free spot around <paramref name="feet"/> (rings 0.3-1.5 m, 16 directions, same height); false when
        /// there is none. Not checked for walls in between - callers prefer a spot they know the player came from.
        /// </summary>
        public static bool NearestFree(Vector3 feet, float height, Transform self, out Vector3 free)
        {
            free = feet;
            if (!Blocked(feet, height, self)) return true;
            for (float r = 0.3f; r <= 1.51f; r += 0.2f)
                for (int k = 0; k < 16; k++)
                {
                    float ang = k * Mathf.PI * 2f / 16f;
                    Vector3 p = feet + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                    if (Blocked(p, height, self)) continue;
                    free = p;
                    return true;
                }
            return false;
        }

        private static bool IsWall(Collider c, Transform self)
        {
            if (c == null || c.isTrigger || c is CharacterController) return false;
            if (self != null && c.transform.IsChildOf(self)) return false;
            if (c.GetComponentInParent<NetPlayer>() != null) return false;
            if (c.GetComponentInParent<ShoppingCart>() != null) return false; // carts move around players (pushed / rolling)
            var rb = c.attachedRigidbody;
            return rb == null || rb.isKinematic; // loose props get pushed away, they never trap anybody
        }
    }
}
