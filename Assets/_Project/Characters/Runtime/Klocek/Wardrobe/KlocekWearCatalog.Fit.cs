using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Trousers with parts on the torso (dungaree bib, braces) are modelled for a thin shirt; over a thicker top (or over
    /// the bare torso) that part is stretched so it lies on whatever is worn: <see cref="BodyFit"/>.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>Depth of the back face of a bib / brace as modelled, and the underside of a brace over the shoulder.</summary>
        const float FitBack = 0.1455f, FitTop = 1.331f;

        static readonly Dictionary<int, Vector2> FitCache = new Dictionary<int, Vector2>();

        /// <summary>How far forward (x) and up (y) the torso item reaches where bibs and braces lie.</summary>
        static Vector2 TorsoReach(int item)
        {
            if (FitCache.TryGetValue(item, out var v)) return v;
            float front = KlocekShape.Torso.Center.z + KlocekShape.Torso.Size.z * 0.5f, top = KlocekShape.Torso.Top;
            var raw = BuildRaw(WearSlot.Torso, item);
            var part = raw?.Part(WearJoint.Body);
            if (part != null)
            {
                Vector3 o = KlocekWearBuilder.Origin(WearJoint.Body);
                var verts = part.Vertices;
                for (int i = 0; i < verts.Count; i++)
                {
                    Vector3 p = verts[i] + o;
                    float ax = Mathf.Abs(p.x);
                    if (p.z > front && ((ax < 0.12f && p.y > 0.76f && p.y < 1.14f) || (ax > 0.08f && ax < 0.15f && p.y > 0.72f && p.y < 1.28f))) front = p.z;
                    if (p.y > top && ax > 0.09f && ax < 0.15f && Mathf.Abs(p.z) < 0.1f) top = p.y;
                }
            }
            v = new Vector2(front, top);
            FitCache[item] = v;
            return v;
        }

        /// <summary>
        /// Scale (about the body joint) of the torso part of trousers for the torso item worn (0 = bare torso): the bib
        /// 2 mm in front of the top's furthest point there, the braces just over its shoulders.
        /// </summary>
        public static Vector3 BodyFit(int torsoItem)
        {
            Vector2 reach = TorsoReach(Valid(WearSlot.Torso, torsoItem) ? torsoItem : 0);
            float oy = KlocekWearBuilder.Origin(WearJoint.Body).y;
            float sz = Mathf.Clamp((reach.x + 0.002f) / FitBack, 0.9f, 1.28f);
            float sy = Mathf.Clamp((reach.y + 0.0015f - oy) / (FitTop - oy), 0.97f, 1.08f);
            return new Vector3(1f, sy, sz);
        }
    }
}
