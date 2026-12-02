using System;
using System.Collections;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Fixes of 2.12 (3 instances: host -forcehider -autostart -autostartplayers 3 -hidetime 4 -nointro -test1202 dir,
    /// two clients -fix1202watch dir):
    ///  goo only slows (CannotAttack stays false); a downed hider behind a wall cannot be lifted; the put-down spot in
    ///  front of a wall holds the capsule; the stuck guard pulls the host out of a wall; dust hits a seeker 3 m away
    ///  (cooldown 8 s); an emote with the flashlight on lights the own body (layer 8 in the lamp mask).
    ///  The clients photograph the dust overlay when they are the dusted seeker. Logs [Fix1202] PASS / FAIL.
    /// </summary>
    public partial class NetSession
    {
        private void StartFix1202Tests(Func<string, bool> has)
        {
            if (ArgOr("-test1202", null) is string d) StartCoroutine(Fix1202Test(d));
            if (ArgOr("-fix1202watch", null) is string w) StartCoroutine(Fix1202Watch(w));
        }

        private static int _fixFails;

        private static void FixCheck(bool ok, string what)
        {
            if (!ok) _fixFails++;
            Debug.Log($"[Fix1202] {(ok ? "PASS" : "FAIL")} {what}");
        }

        /// <summary>A wall near <paramref name="from"/> thin enough to stand on both sides of it.</summary>
        private static bool FindThinWall(Vector3 from, out Vector3 dir, out Vector3 hitPoint, out Vector3 near, out Vector3 far)
        {
            dir = hitPoint = near = far = default;
            for (int k = 0; k < 24; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward;
                if (!Physics.Raycast(from + Vector3.up, d, out var h, 9f, BodyRoom.Mask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(h.normal.y) > 0.3f || h.collider.GetComponentInParent<NetPlayer>() != null) continue;
                // a real wall, not a column / pipe: rays 0.7 m to both sides hit the same plane
                Vector3 sd = Vector3.Cross(Vector3.up, d).normalized * 0.7f;
                bool wide = true;
                foreach (float sg in new[] { -1f, 1f })
                    if (!Physics.Raycast(from + Vector3.up + sd * sg, d, out var hs, 10f, BodyRoom.Mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hs.distance - h.distance) > 0.25f)
                        wide = false;
                if (!wide) continue;
                Vector3 back = h.point + d * 1.2f;
                if (!Physics.Raycast(back, -d, out var h2, 1.2f, BodyRoom.Mask, QueryTriggerInteraction.Ignore)) continue;
                float thick = 1.2f - h2.distance;
                if (thick < 0.05f || thick > 0.7f) continue;
                Vector3 f = h.point + d * (thick + 0.55f);
                Vector3 n = h.point - d * 0.75f;
                if (!Physics.Raycast(f + Vector3.up * 0.8f, Vector3.down, out var fl, 2f, BodyRoom.Mask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(fl.point.y - from.y) > 0.3f) continue;
                f.y = n.y = from.y;
                if (CapsuleRoom.Blocked(f, 1.7f) || CapsuleRoom.Blocked(n, 1.7f)) continue;
                dir = d;
                hitPoint = h.point;
                near = n;
                far = f;
                return true;
            }
            return false;
        }

        private IEnumerator Fix1202Test(string dir)
        {
            yield return WaitSeeking();
            var mm = MatchManager.Instance;
            var me = NetPlayer.Local;
            NetPlayer seeker = null, victim = null;
            foreach (var p in NetPlayer.All)
            {
                if (p == null) continue;
                if (p.IsSeeker) seeker = p;
                else if (p != me) victim = p;
            }
            Debug.Log($"[Fix1202] start: me={me.Nick} seeker={(seeker != null ? seeker.Nick : "-")} victim={(victim != null ? victim.Nick : "-")} " +
                      $"cooldown={Tuning.AttackCooldown} dust={Tuning.DustCooldown}/{Tuning.DustRange}/{Tuning.DustCone} deadShare={BatteryTuning.DeadShare}");
            FixCheck(Mathf.Approximately(Tuning.AttackCooldown, 6f) && Mathf.Approximately(Tuning.DustCooldown, 8f), "tuning values");

            // ---- goo only slows
            if (seeker != null)
            {
                seeker.GooUntil.Value = mm.Now + 5;
                yield return null;
                FixCheck(seeker.Gooed && !seeker.CannotAttack, $"goo: gooed={seeker.Gooed} cannotAttack={seeker.CannotAttack} speed={seeker.GooSpeedScale:0.00}");
                seeker.GooUntil.Value = 0;
            }

            // ---- a thin wall somewhere near a spawn
            Vector3 basePos = me.transform.position;
            bool found = FindThinWall(basePos, out var wdir, out var wall, out var near, out var far);
            if (!found)
                foreach (var sp in GameObject.FindGameObjectsWithTag("Respawn"))
                    if (FindThinWall(sp.transform.position, out wdir, out wall, out near, out far)) { found = true; basePos = sp.transform.position; break; }
            FixCheck(found, $"thin wall found at {wall} (dir {wdir})");
            if (found && victim != null)
            {
                float yawToWall = Quaternion.LookRotation(wdir).eulerAngles.y;
                me.TeleportLocal(near, yawToWall);
                victim.TeleportRpc(far, yawToWall + 180f);
                yield return new WaitForSeconds(1.2f);
                mm.TestDown(victim);
                yield return new WaitForSeconds(2f);
                bool can = NetPlayer.CanCarry(me, victim, out string why);
                FixCheck(!can, $"lift through the wall refused: can={can} why='{why}' victim at {victim.transform.position}");
                Shot(dir, "fix_wall_lift_refused");

                // same side, close to the wall: lift, face the wall, put down
                Vector3 side = Vector3.Cross(Vector3.up, wdir).normalized;
                Vector3 vpos = near + side * 1.0f + wdir * 0.35f;
                victim.TeleportRpc(vpos, yawToWall);
                yield return new WaitForSeconds(1.5f);
                can = NetPlayer.CanCarry(me, victim, out why);
                FixCheck(can, $"lift on the same side allowed: can={can} why='{why}'");
                if (can)
                {
                    me.ServerStartCarry(victim);
                    float t0 = Time.time;
                    while (me.CarryVar.Value.Active && me.CarryVar.Value.PhaseValue != BodyCarryPhase.Hold && Time.time - t0 < 8f) yield return null;
                    me.TeleportLocal(near + wdir * 0.25f, yawToWall);
                    yield return new WaitForSeconds(0.8f);
                    me.RequestCarryPutDownRpc();
                    t0 = Time.time;
                    while (me.CarryVar.Value.Active && Time.time - t0 < 8f) yield return null;
                    yield return new WaitForSeconds(1.5f);
                    Vector3 vp = victim.transform.position;
                    bool blocked = CapsuleRoom.Blocked(vp, 0.62f);
                    bool through = Vector3.Dot(vp - wall, wdir) > 0.05f;
                    FixCheck(!blocked && !through, $"put-down spot free: pos={vp} blocked={blocked} beyondWall={through}");
                    Shot(dir, "fix_putdown");
                }
            }

            // ---- stuck guard: the host put into the wall
            if (found)
            {
                int before = StuckGuard.Rescues;
                me.TeleportLocal(new Vector3(wall.x, near.y, wall.z) + wdir * 0.1f, Quaternion.LookRotation(wdir).eulerAngles.y);
                yield return new WaitForSeconds(0.2f);
                bool inWall = CapsuleRoom.Blocked(me.transform.position, 1.7f, me.transform);
                yield return new WaitForSeconds(1.5f);
                bool free = !CapsuleRoom.Blocked(me.transform.position, 1.7f, me.transform);
                FixCheck(!inWall || (StuckGuard.Rescues > before && free), $"stuck guard: inWallAtStart={inWall} rescues={StuckGuard.Rescues - before} freeNow={free} pos={me.transform.position}");
            }

            // ---- dust at 3 m
            if (seeker != null)
            {
                Vector3 at = basePos;
                Vector3 fwd = Vector3.forward;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                    if (CapsuleRoom.Blocked(at + d * 3f, 1.7f) || CapsuleRoom.WallBetween(at + Vector3.up, at + d * 3f + Vector3.up)) continue;
                    fwd = d;
                    break;
                }
                float yaw = Quaternion.LookRotation(fwd).eulerAngles.y;
                me.TeleportLocal(at, yaw);
                seeker.TeleportRpc(at + fwd * 3.0f, yaw + 180f);
                yield return new WaitForSeconds(1.5f);
                mm.ServerDust(me);
                float td = Time.time; // the blindness starts when the handful leaves the hand (DustReleaseTime)
                while (seeker.BlindUntil.Value <= mm.Now && Time.time - td < 2.5f) yield return null;
                yield return new WaitForSeconds(0.1f);
                double blind = seeker.BlindUntil.Value - mm.Now;
                double ready = me.DustReadyAt.Value - mm.Now;
                FixCheck(blind > 2.5 && ready > 6.5 && ready < 8.1, $"dust at 3 m: blind left {blind:0.0} s, my cooldown {ready:0.0} s");
                yield return new WaitForSeconds(4.5f);
            }

            // ---- emote with the flashlight on
            if (me.Flashlight != null)
            {
                me.Flashlight.SetOn(true, false);
                var lamp = me.Flashlight.GetComponentInChildren<Light>(true);
                bool started = me.StartSoloEmote(EmoteId.DanceDisco);
                yield return new WaitForSeconds(2.2f);
                var fill = me.GetComponentInChildren<OwnBodyFill>(true);
                Light fl = fill != null ? fill.Light : null;
                int bit = 1 << PlayerAvatarBinder.LocalBodyLayer;
                bool lit = fl != null && fl.enabled && fl.intensity > 0.5f && (fl.cullingMask & bit) != 0;
                bool lampClean = lamp == null || (lamp.cullingMask & bit) == 0;
                FixCheck(started && lit && lampClean, $"emote lights the own body: started={started} fill={(fl != null ? fl.intensity.ToString("0.00") : "none")} lampSkipsBody={lampClean}");
                Shot(dir, "fix_emote_lit");
                me.StopEmote();
                yield return new WaitForSeconds(2f);
                bool off = fl == null || !fl.enabled;
                FixCheck(off, $"first person again: fill off={off}");
            }

            Debug.Log($"[Fix1202] done, {_fixFails} FAIL");
        }

        /// <summary>Client: photographs the dust overlay when the local seeker gets dust in the eyes.</summary>
        private IEnumerator Fix1202Watch(string dir)
        {
            yield return WaitSeeking();
            var mm = MatchManager.Instance;
            var me = NetPlayer.Local;
            while (true)
            {
                if (me != null && me.IsSeeker && me.BlindUntil.Value > mm.Now)
                {
                    float[] at = { 0.1f, 0.5f, 1.4f, 2.4f, 3.3f };
                    float t0 = Time.time;
                    foreach (float a in at)
                    {
                        while (Time.time - t0 < a) yield return null;
                        Shot(dir, $"dust_{me.Nick}_{a:0.0}".Replace(',', '_'));
                    }
                    Debug.Log("[Fix1202] dust shots taken");
                    yield break;
                }
                yield return null;
            }
        }
    }
}
