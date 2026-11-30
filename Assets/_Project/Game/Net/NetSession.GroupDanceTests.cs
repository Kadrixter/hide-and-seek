using System;
using System.Collections;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Group emote tests (not run automatically). Log lines start with [GroupTest].
    ///  -testgroupdance (host, -gdshots dir, -gdplayers N = how many other copies to wait for, default 2, -gdonly
    ///      Conga,Toss limits the list): every group emote started by the host, the others (-gdjoin) join by themselves;
    ///      once everybody dances: contact gaps in the log, side / top / own-view shots at a few moments, then the host
    ///      steps out (the next one leads), the rest is ended by the joiners.
    ///  -gdjoin (other copies): joins any group emote within range after ~0.8 s, leaves when its leader slot was
    ///      taken by the copy itself for over 3 s (the host stepped out) - so the test moves on.
    /// </summary>
    public partial class NetSession
    {
        private void StartGroupDanceTests(Func<string, bool> has)
        {
            if (has("-testgroupdance")) StartCoroutine(GroupDanceTest());
            if (has("-gdjoin")) StartCoroutine(GroupDanceJoiner());
        }

        private IEnumerator GroupDanceTest()
        {
            yield return WaitLobby();
            string dir = ArgOr("-gdshots", "");
            int.TryParse(ArgOr("-gdplayers", "2"), out int others);
            string only = ArgOr("-gdonly", "");
            var me = NetPlayer.Local;
            float t0 = Time.time;
            while (NetPlayer.All.Count < others + 1 && Time.time - t0 < 60f) yield return null;
            Debug.Log($"[GroupTest] players: {NetPlayer.All.Count}");
            yield return new WaitForSeconds(3f);
            // The wheel's group page (pictures of three bodies), one slice highlighted for the live preview.
            UI.EmoteWheel.TestPage = 2;
            UI.EmoteWheel.TestHold = true;
            yield return new WaitForSeconds(0.5f);
            UI.EmoteWheel.TestPage = 2;
            UI.EmoteWheel.TestHighlight = 2;
            yield return new WaitForSeconds(2.5f);
            Debug.Log($"[GroupTest] wheel page={UI.EmoteWheel.Page} slices={UI.EmoteWheel.SliceCount}");
            Shot(dir, "wheel_group");
            UI.EmoteWheel.TestHighlight = -1;
            UI.EmoteWheel.TestCancel = true;
            yield return null;
            UI.EmoteWheel.TestHold = false;
            yield return new WaitForSeconds(0.6f);
            foreach (var id in Emotes.Group)
            {
                if (only.Length > 0 && Array.IndexOf(only.Split(','), id.ToString()) < 0) continue;
                // Start in the open floor south-east of the pool table, facing north (no lamps in the shots).
                me.TeleportLocal(new Vector3(3.0f, me.transform.position.y, -2.6f), 0f);
                yield return new WaitForSeconds(0.6f);
                bool ok = me.StartGroupEmote(id);
                t0 = Time.time;
                while (Time.time - t0 < 15f && !AllDancing(me, id, others + 1)) yield return null;
                var g = me.GroupVar.Value;
                Debug.Log($"[GroupTest] {id}: started={ok} count={g.Count} all dancing={AllDancing(me, id, others + 1)} after {Time.time - t0:0.0} s");
                LogMembers(id);
                var info = Emotes.Get(id);
                float[] at = { 0f, info.Period * 0.25f, info.Period * 0.5f, info.Period * 0.75f };
                float tStart = (float)(MatchManager.Instance.Now - g.StartAt);
                float baseT = Mathf.Ceil(tStart / info.Period) * info.Period;
                for (int k = 0; k < at.Length; k++)
                {
                    float wantT = baseT + at[k] + (k == 0 ? info.ThumbTime : 0f);
                    while ((float)(MatchManager.Instance.Now - g.StartAt) < wantT) yield return null;
                    GroupShots(dir, $"{id}_{k}", me);
                    LogContacts(id, k);
                }
                Shot(dir, $"{id}_view");
                // The leader steps out: the next one leads, the group goes on (3 players) or ends (2).
                me.StopEmote();
                yield return new WaitForSeconds(1.5f);
                foreach (var p in NetPlayer.All)
                    Debug.Log($"[GroupTest] {id} after leader left: {p.Nick} group={p.GroupVar.Value.Group} slot={p.GroupVar.Value.Slot} count={p.GroupVar.Value.Count} id={p.GroupVar.Value.Id}");
                if (NetPlayer.All.Count >= 3) GroupShots(dir, $"{id}_after", FirstDancer());
                t0 = Time.time;
                while (Time.time - t0 < 12f && AnyGroup()) yield return null;
                Debug.Log($"[GroupTest] {id}: ended={!AnyGroup()}");
                yield return new WaitForSeconds(1.5f);
            }
            Debug.Log("[GroupTest] done");
        }

        private IEnumerator GroupDanceJoiner()
        {
            yield return WaitLobby();
            var me = NetPlayer.Local;
            float leadSince = -1f;
            while (true)
            {
                yield return new WaitForSeconds(0.4f);
                if (me == null) yield break;
                var g = me.GroupVar.Value;
                if (!g.Active)
                {
                    leadSince = -1f;
                    foreach (var o in NetPlayer.All)
                    {
                        if (o == null || o == me || !o.GroupVar.Value.Active) continue;
                        yield return new WaitForSeconds(0.4f + 0.3f * (me.OwnerClientId % 3));
                        if (o.GroupVar.Value.Active && !me.GroupVar.Value.Active)
                            Debug.Log($"[GroupTest] {me.Nick} joins {o.Nick}: {me.JoinGroupEmote(o)}");
                        break;
                    }
                    continue;
                }
                var leader = NetPlayer.Find(g.Leader);
                bool hostGone = leader == null || leader.IsOwnedByServer == false;
                if (hostGone) { if (leadSince < 0f) leadSince = Time.time; }
                else leadSince = -1f;
                if (leadSince > 0f && Time.time - leadSince > 3f + 0.5f * (me.OwnerClientId % 3))
                {
                    Debug.Log($"[GroupTest] {me.Nick} leaves (host is out)");
                    me.StopEmote();
                    leadSince = -1f;
                    yield return new WaitForSeconds(2f);
                }
            }
        }

        private static NetPlayer FirstDancer()
        {
            foreach (var p in NetPlayer.All) if (p != null && p.GroupVar.Value.Active) return p;
            return NetPlayer.Local;
        }

        private static bool AnyGroup()
        {
            foreach (var p in NetPlayer.All) if (p != null && p.GroupVar.Value.Active) return true;
            return false;
        }

        private static bool AllDancing(NetPlayer me, EmoteId id, int want)
        {
            int n = 0;
            foreach (var p in NetPlayer.All)
                if (p != null && p.GroupVar.Value.Id == (byte)id && p.Character != null && p.Character.Actions.Emote == id && p.Character.Actions.EmoteWeight > 0.95f) n++;
            return n >= want;
        }

        private static void LogMembers(EmoteId id)
        {
            foreach (var p in NetPlayer.All)
            {
                if (p == null) continue;
                p.GroupSpot(out var spot, out float yaw);
                var d = spot - p.transform.position;
                d.y = 0f;
                Debug.Log($"[GroupTest] {id}: {p.Nick} slot={p.GroupVar.Value.Slot}/{p.GroupVar.Value.Count} off spot {d.magnitude:0.00} m, yaw err {Mathf.DeltaAngle(p.transform.eulerAngles.y, yaw):0} deg, body={p.Character.Actions.Emote} w={p.Character.Actions.EmoteWeight:0.00}");
            }
        }

        private static Vector3 HandOf(BlockyCharacter c, int arm) =>
            (arm == 0 ? c.ElbowRight : c.ElbowLeft).TransformPoint(CharacterPose.HandLocal);

        /// <summary>Contacts: conga hands to the front shoulders, circle hands to the neighbour's hand, cancan hands to the neighbour's back.</summary>
        private static void LogContacts(EmoteId id, int k)
        {
            foreach (var p in NetPlayer.All)
            {
                if (p == null || !p.GroupVar.Value.Active) continue;
                var g = p.GroupVar.Value;
                var c = p.Character;
                var left = g.Left != 0 ? NetPlayer.Find(g.Left) : null;
                var right = g.Right != 0 ? NetPlayer.Find(g.Right) : null;
                string s = "";
                if (id == EmoteId.Conga && left != null)
                {
                    var f = left.Character;
                    s = $"R->shoulder {Vector3.Distance(HandOf(c, 0), f.Torso.TransformPoint(BlockyCharacter.ShoulderRightRest)):0.00} L->shoulder {Vector3.Distance(HandOf(c, 1), f.Torso.TransformPoint(BlockyCharacter.ShoulderLeftRest)):0.00}";
                }
                else if (id == EmoteId.Circle)
                {
                    if (right != null) s += $"R-hand gap {Vector3.Distance(HandOf(c, 0), HandOf(right.Character, g.Count == 2 ? 1 : 1)):0.00} ";
                    if (left != null) s += $"L-hand gap {Vector3.Distance(HandOf(c, 1), HandOf(left.Character, 0)):0.00}";
                }
                else if (id == EmoteId.Cancan)
                {
                    if (right != null) s += $"R->back {Vector3.Distance(HandOf(c, 0), right.Character.Torso.TransformPoint(new Vector3(-0.08f, 0.57f, -0.2f))):0.00} ";
                    if (left != null) s += $"L->back {Vector3.Distance(HandOf(c, 1), left.Character.Torso.TransformPoint(new Vector3(0.08f, 0.57f, -0.2f))):0.00}";
                }
                else if (id == EmoteId.Toss && g.Slot > 0 && left != null)
                    s = $"hands y {HandOf(c, 0).y - p.transform.position.y:0.00}/{HandOf(c, 1).y - p.transform.position.y:0.00}, leader pelvis y {left.Character.Pelvis.position.y - left.transform.position.y:0.00}";
                Debug.Log($"[GroupTest] {id} #{k} {p.Nick} slot {g.Slot}: {s}");
            }
        }

        /// <summary>A side shot across the formation and one from above-front.</summary>
        private static void GroupShots(string dir, string name, NetPlayer anyMember)
        {
            if (anyMember == null) return;
            var g = anyMember.GroupVar.Value;
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (var p in NetPlayer.All) if (p != null && p.GroupVar.Value.Active) { c += p.transform.position; n++; }
            if (n == 0) return;
            c /= n;
            var q = Quaternion.Euler(0f, g.Yaw, 0f);
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right;
            NetPlayer.Local.SetCinematicBody(true);
            Vector3 sideDir = (EmoteId)g.Id == EmoteId.Conga || (EmoteId)g.Id == EmoteId.Toss ? right : fwd;
            CamShot(dir, name + "_side", c + sideDir * 3.6f + fwd * 0.4f + Vector3.up * 1.25f, c + Vector3.up * 1.05f);
            CamShot(dir, name + "_top", c - sideDir * 2.6f + right * 1.2f + Vector3.up * 3.2f, c + Vector3.up * 0.8f);
        }
    }
}
