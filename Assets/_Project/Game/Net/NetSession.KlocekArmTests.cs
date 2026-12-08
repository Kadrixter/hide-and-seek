using System.Collections;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testklocek (NetSession.KlocekTests.cs): the arms of Klocek 2.0 next to the blocky character's. The same static
    /// poses on both (arms down, lifted sideways, straight up, forward, bent), measured (gap between the arm and the
    /// torso, top of the arm against the top of the torso, the hand end of the forearm) and shot from the front, at
    /// 3/4 and close on the shoulder; then both in the same emotes, aiming and crawling.
    /// Hands with items, carrying and the cut-off arm: NetSession.KlocekHandTests.cs.
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator KlocekArms(string dir)
        {
            // ---------------------------------------------------------------- the same static poses (animation off)
            var old = TkBody(new Vector3(-1.05f, 0f, 0f), 180f, 1, CharacterModels.Blocky, "RekaStary");
            var neu = TkBody(new Vector3(1.05f, 0f, 0f), 180f, 1, CharacterModels.Klocek, "RekaNowy");
            var pair = new[] { old, neu };
            foreach (var c in pair)
            {
                c.GetComponent<BlockyCharacterAnimator>().enabled = false;
                c.Actions.enabled = false;
            }
            yield return null;
            yield return null;
            TkArmRest(neu);

            // Name, arms out to the sides (deg), arms forward (deg), elbows bent (deg).
            var poses = new (string name, float side, float fwd, float bend)[]
            {
                ("rest", 0f, 0f, 0f), ("out45", 45f, 0f, 0f), ("side", 90f, 0f, 0f), ("out135", 135f, 0f, 0f), ("up", 180f, 0f, 0f),
                ("fwd", 0f, 90f, 0f), ("bend", 90f, 0f, 90f),
            };
            Vector3 mid = KlocekStage + Vector3.up * 1.05f;
            foreach (var p in poses)
            {
                foreach (var c in pair)
                {
                    c.ShoulderRight.localRotation = Quaternion.Euler(-p.fwd, 0f, p.side);
                    c.ShoulderLeft.localRotation = Quaternion.Euler(-p.fwd, 0f, -p.side);
                    c.ElbowRight.localRotation = c.ElbowLeft.localRotation = Quaternion.Euler(-p.bend, 0f, 0f);
                }
                yield return null; // KlocekSkin puts the arm parts on the turned joints in LateUpdate
                yield return null;
                Debug.Log($"[KlocekTest] arms {p.name}: gap to the torso along X (<= 0 = touching) blocky={TkArmGap(old):0.000} klocek={TkArmGap(neu):0.000}, " +
                          $"fist off the hand socket klocek={TkFistOff(neu):0.0000}");
                TkShot(dir, $"arms_{p.name}_front", mid + new Vector3(0f, 0.1f, -5.4f), mid, 26f);
                TkShot(dir, $"arms_{p.name}_34", mid + new Vector3(-2.5f, 0.9f, -4.6f), mid, 28f);
                if (p.name == "side" || p.name == "up") TkShot(dir, $"arms_{p.name}_back", mid + new Vector3(1.6f, 0.7f, 5.2f), mid, 28f);
                foreach (var c in pair)
                {
                    Transform t = c.transform;
                    Vector3 at = c.ShoulderRight.position + c.ArmShiftWorld(0) - t.right * 0.06f;
                    TkShot(dir, $"arms_{p.name}_zoom_{(c == old ? "old" : "new")}", at + t.forward * 1.3f + t.right * 0.25f + Vector3.up * 0.4f, at, 28f);
                }
            }
            TkClear();

            // ---------------------------------------------------------------- the same moves on both (animation on)
            yield return TkArmMoves(dir, "wave", DemoMotionMode.Idle, c => c.Actions.PlayEmote(EmoteId.Wave), 0.7f, 0.4f, 0.4f);
            yield return TkArmMoves(dir, "dance", DemoMotionMode.Idle, c => c.Actions.PlayEmote(EmoteId.DanceDisco), 0.8f, 0.6f, 0.6f, 0.6f);
            yield return TkArmMoves(dir, "roof", DemoMotionMode.Idle, c => c.Actions.PlayEmote(EmoteId.DanceRoof), 0.9f, 0.7f, 0.7f);
            yield return TkArmMoves(dir, "aim", DemoMotionMode.Idle, c =>
            {
                c.Actions.SetHeldItem(HeldItem.Glock);
                c.Actions.SetGlockAim(1f);
            }, 1.3f);
            yield return TkArmMoves(dir, "run", DemoMotionMode.Run, null, 1.0f, 0.17f);
            yield return TkArmMoves(dir, "crawl", DemoMotionMode.Walk, c => c.Actions.SetProneAmount(1f), 1.4f, 0.3f);
        }

        /// <summary>
        /// The blocky character and Klocek 2.0 side by side doing the same thing (<paramref name="start"/> runs on both in
        /// the same frame): a front and a 3/4 shot after each of the <paramref name="waits"/>.
        /// </summary>
        private IEnumerator TkArmMoves(string dir, string name, DemoMotionMode mode, System.Action<BlockyCharacter> start, params float[] waits)
        {
            var old = TkBody(new Vector3(-0.8f, 0f, 0f), 180f, 1, CharacterModels.Blocky, "RuchStary", mode);
            var neu = TkBody(new Vector3(0.8f, 0f, 0f), 180f, 1, CharacterModels.Klocek, "RuchNowy", mode);
            yield return null;
            if (start != null)
            {
                start(old);
                start(neu);
            }
            bool low = name == "crawl";
            Vector3 mid = KlocekStage + Vector3.up * (low ? 0.35f : 1.0f);
            for (int i = 0; i < waits.Length; i++)
            {
                yield return new WaitForSeconds(waits[i]);
                TkShot(dir, $"arms_{name}_{i}_front", mid + new Vector3(0f, low ? 1.3f : 0.15f, low ? -4.2f : -4.6f), mid, 26f);
                TkShot(dir, $"arms_{name}_{i}_34", mid + new Vector3(-2.3f, low ? 1.5f : 0.8f, -3.9f), mid, 28f);
            }
            Debug.Log($"[KlocekTest] arms {name}: fist off the hand socket klocek={TkFistOff(neu):0.0000}");
            TkClear();
        }

        // ------------------------------------------------------------------ measuring the arms

        /// <summary>Corners of the box around the mesh on <paramref name="t"/> in the root space of <paramref name="c"/>.</summary>
        private static bool TkBounds(BlockyCharacter c, Transform t, out Vector3 min, out Vector3 max)
        {
            min = Vector3.one * float.MaxValue;
            max = Vector3.one * float.MinValue;
            var mf = t != null ? t.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return false;
            var m = c.transform.worldToLocalMatrix * t.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 p = m.MultiplyPoint3x4(v);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            return true;
        }

        /// <summary>
        /// Distance along X from the side of the torso to the nearest point of the right upper arm (root space): zero or
        /// less = the arm touches / enters the torso, more = daylight between them.
        /// </summary>
        private static float TkArmGap(BlockyCharacter c)
        {
            bool klocek = KlocekSkin.IsOn(c);
            Transform arm = klocek ? c.ShoulderRight.Find("Klocek_UpperArmR") : c.ShoulderRight;
            Transform torso = klocek ? c.BodyMesh.Find("Klocek_Torso") : c.BodyMesh;
            if (!TkBounds(c, arm, out var amin, out _) || !TkBounds(c, torso, out _, out var tmax)) return float.NaN;
            return amin.x - tmax.x;
        }

        /// <summary>How far the right hand socket (held items) is from the grip point of the visible Klocek 2.0 forearm.</summary>
        private static float TkFistOff(BlockyCharacter c)
        {
            Transform part = c.ElbowRight.Find("Klocek_LowerArmR");
            if (part == null) return float.NaN;
            Vector3 socket = c.ElbowRight.TransformPoint(CharacterPose.HandLocal + c.HandShiftRight);
            return Vector3.Distance(socket, part.TransformPoint(CharacterPose.HandLocal));
        }

        /// <summary>Number of separate closed solids in a mesh: triangles joined through vertices at the same place.</summary>
        private static int TkSolids(Mesh mesh)
        {
            var v = mesh.vertices;
            var tri = mesh.triangles;
            var id = new System.Collections.Generic.Dictionary<Vector3Int, int>();
            var parent = new System.Collections.Generic.List<int>();
            int Find(int a)
            {
                while (parent[a] != a) a = parent[a] = parent[parent[a]];
                return a;
            }
            int Key(Vector3 p)
            {
                var k = new Vector3Int(Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
                if (!id.TryGetValue(k, out int i))
                {
                    i = parent.Count;
                    parent.Add(i);
                    id[k] = i;
                }
                return i;
            }
            for (int i = 0; i < tri.Length; i += 3)
            {
                int a = Find(Key(v[tri[i]])), b = Find(Key(v[tri[i + 1]])), c = Find(Key(v[tri[i + 2]]));
                parent[b] = a;
                parent[Find(c)] = a;
            }
            int n = 0;
            for (int i = 0; i < parent.Count; i++)
                if (Find(i) == i) n++;
            return n;
        }

        /// <summary>The arm of Klocek 2.0 at rest against its torso, and the hand end of the forearm box.</summary>
        private static void TkArmRest(BlockyCharacter c)
        {
            Transform lower = c.ElbowRight.Find("Klocek_LowerArmR");
            TkBounds(c, c.ShoulderRight.Find("Klocek_UpperArmR"), out var umin, out var umax);
            TkBounds(c, lower, out var lmin, out var lmax);
            var torso = KlocekShape.Torso;

            // Hand-coloured vertices of the forearm box: how high the hand colour reaches, how many triangles carry it.
            var mesh = lower.GetComponent<MeshFilter>().sharedMesh;
            Vector2 handUv = KlocekPalette.CellUv(KlocekPalette.Cell.Hand);
            var toRoot = c.transform.worldToLocalMatrix * lower.localToWorldMatrix;
            var v = mesh.vertices;
            var uv = mesh.uv;
            var tri = mesh.triangles;
            float handTop = float.MinValue;
            int handTris = 0;
            for (int i = 0; i < v.Length; i++)
                if ((uv[i] - handUv).sqrMagnitude < 1e-8f) handTop = Mathf.Max(handTop, toRoot.MultiplyPoint3x4(v[i]).y);
            for (int i = 0; i < tri.Length; i += 3)
                if ((uv[tri[i]] - handUv).sqrMagnitude < 1e-8f) handTris++;
            string W(float y) => TkSlice(c, y, "LowerArmR", out var x, out var z) ? $"{x.y - x.x:0.000} x {z.y - z.x:0.000}" : "-";
            // Separate solids in a part mesh (nothing shares vertices between boxes): no block may sit between the torso and the arm.
            int Boxes(string part)
            {
                foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.name == part && mf.sharedMesh != null) return TkSolids(mf.sharedMesh);
                return -1;
            }

            Debug.Log($"[KlocekTest] arm rest: upper arm x {umin.x:0.000}..{umax.x:0.000} y {umin.y:0.000}..{umax.y:0.000} | torso side {torso.Size.x * 0.5f:0.000} top {torso.Top:0.000} | " +
                      $"arm above the torso top {umax.y - torso.Top:0.000} gap to the torso side {umin.x - torso.Size.x * 0.5f:0.000} | " +
                      $"forearm with hand x {lmin.x:0.000}..{lmax.x:0.000} bottom {lmin.y:0.000} | hand colour up to y={handTop:0.000} ({handTris} of {tri.Length / 3} triangles) | " +
                      $"section 1 cm above the hand line {W(handTop + 0.01f)}, 1 cm below {W(handTop - 0.01f)} | " +
                      $"boxes: torso mesh {Boxes("Klocek_Torso")} (torso + neck), upper arm {Boxes("Klocek_UpperArmR")}, forearm {Boxes("Klocek_LowerArmR")} (arm with hand + elbow block)");
        }
    }
}
