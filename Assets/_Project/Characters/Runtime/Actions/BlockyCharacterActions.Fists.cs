using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Bare-hands attack of the seeker (<see cref="KillMove.FistBeat"/>; the strangling is in <c>FistChoke.cs</c>).
    /// Shared start (<see cref="KillCore.FistTackle"/> / <see cref="KillCore.FistLand"/>): the seeker crouches and
    /// leaps at the victim, who goes down backwards (flat on the back, head away from the seeker); the seeker lands
    /// kneeling astride the chest. Beating: alternating punches into the face at <see cref="KillCore.FistBeatHits"/>
    /// (the head snaps aside, the guard and the kicking legs weaken), then at <see cref="KillCore.FistThrow"/> the
    /// victim bridges the hips, shoves the seeker off (he flies back to where he started and sits there dazed) and gets
    /// back on the feet first. Layout: victim root space has the victim facing +Z, the seeker starts
    /// <see cref="KnifeAttackDistance"/> in front; both sides are pure functions of the time, hands follow real bones.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Lying on the back with the head towards -Z (fell backwards).</summary>
        static readonly Quaternion OnBack = Quaternion.Euler(-90f, 0f, 0f);
        static readonly Vector3 BackPelvis = new Vector3(0f, 0.13f, -0.42f);
        /// <summary>Seeker space: where he sits on the victim (pelvis over the lower chest).</summary>
        const float MountZ = KnifeAttackDistance + 0.76f, MountY = 0.44f;
        /// <summary>The same seat in the victim's torso space (0.34 m up the body from the hips, 0.31 m in front of the spine = on top of the chest).</summary>
        static readonly Vector3 SeatLocal = new Vector3(0f, 0.34f, 0.31f);
        static readonly Vector3 MountSoleR = new Vector3(0.31f, 0.07f, MountZ - 0.2f), MountSoleL = new Vector3(-0.31f, 0.07f, MountZ - 0.2f);
        /// <summary>Victim torso points the seeker's hands pin (his right hand = the victim's left side).</summary>
        static readonly Vector3 PinLeftLocal = new Vector3(-0.2f, 0.6f, 0.13f), PinRightLocal = new Vector3(0.2f, 0.6f, 0.13f);

        // ================================================================== shared poses

        /// <summary>Victim on the back: knees up, feet kicking (<paramref name="kick"/> 0..1), hips bridged (<paramref name="buck"/>). Arms are set by the caller.</summary>
        static CharacterPose FistSupine(float t, float kick, float buck)
        {
            var p = CharacterPose.Identity;
            p.PelvisPos = BackPelvis + new Vector3(0f, 0.13f * buck, 0f);
            p.Pelvis = OnBack * Quaternion.Euler(-11f * buck, 0f, 0f);
            p.Torso = Quaternion.Euler(9f * buck, 0f, 0f);
            p.Head = Quaternion.Euler(-6f, 0f, 0f);
            float a = t * 9f;
            float kr = kick * Mathf.Max(0f, Mathf.Sin(a)), kl = kick * Mathf.Max(0f, Mathf.Sin(a + 2.6f));
            p.SolveLeg(0, new Vector3(0.17f, 0.02f + 0.17f * kr, 0.02f + 0.2f * kr), new Vector3(0.15f, 1f, 0.3f));
            p.SolveLeg(1, new Vector3(-0.17f, 0.02f + 0.17f * kl, 0.08f + 0.2f * kl), new Vector3(-0.15f, 1f, 0.3f));
            return p;
        }

        /// <summary>Victim on the back: forearms over the face (<paramref name="w"/> 1) down to arms dropped beside the head (0).</summary>
        static void FistGuard(ref CharacterPose p, float w, float t)
        {
            Vector3 face = p.TorsoPoint(BlockyCharacter.NeckRest + new Vector3(0f, 4f * Px, 0f));
            Vector3 upR = face + new Vector3(0.1f + 0.03f * Mathf.Sin(t * 11f), 0.26f, 0.06f), upL = face + new Vector3(-0.1f, 0.25f + 0.025f * Mathf.Sin(t * 13f), 0.1f);
            Vector3 downR = new Vector3(0.44f, 0.06f, face.z + 0.12f), downL = new Vector3(-0.44f, 0.06f, face.z + 0.2f);
            p.SolveArm(0, Vector3.Lerp(downR, upR, w), new Vector3(1f, 0.25f, 0.2f));
            p.SolveArm(1, Vector3.Lerp(downL, upL, w), new Vector3(-1f, 0.25f, 0.2f));
        }

        /// <summary>Sitting on the floor facing +Z, knees up, hands on the knees (pelvis at <paramref name="z"/>).</summary>
        static CharacterPose FloorSitPose(float z)
        {
            var p = CharacterPose.Identity;
            p.PelvisPos = new Vector3(0f, 0.15f, z);
            p.Pelvis = Quaternion.Euler(-22f, 0f, 0f);
            p.Torso = Quaternion.Euler(30f, 0f, 0f);
            p.Head = Quaternion.Euler(4f, 0f, 0f);
            p.SolveLeg(0, new Vector3(0.16f, 0f, z + 0.4f), new Vector3(0.1f, 1f, 0.2f));
            p.SolveLeg(1, new Vector3(-0.16f, 0f, z + 0.46f), new Vector3(-0.1f, 1f, 0.2f));
            p.SolveArm(0, p.TorsoPoint(new Vector3(0.22f, 0.24f, 0.32f)), TorsoDir(p, 1f, -0.4f, -0.6f));
            p.SolveArm(1, p.TorsoPoint(new Vector3(-0.22f, 0.26f, 0.32f)), TorsoDir(p, -1f, -0.4f, -0.6f));
            return p;
        }

        /// <summary>Deep squat on the way up, feet at <paramref name="z"/>.</summary>
        static CharacterPose RiseSquatPose(float z)
        {
            var p = CharacterPose.Identity;
            p.PelvisPos = new Vector3(0f, 0.4f, z - 0.1f);
            p.Torso = Quaternion.Euler(36f, 0f, 0f);
            p.Head = Quaternion.Euler(-22f, 0f, 0f);
            p.SolveLeg(0, new Vector3(0.14f, 0f, z + 0.03f), new Vector3(0.15f, 0f, 1f));
            p.SolveLeg(1, new Vector3(-0.14f, 0f, z - 0.03f), new Vector3(-0.15f, 0f, 1f));
            p.SolveArm(0, p.TorsoPoint(new Vector3(0.22f, 0.2f, 0.28f)), TorsoDir(p, 1f, -0.6f, -0.5f));
            p.SolveArm(1, p.TorsoPoint(new Vector3(-0.22f, 0.2f, 0.28f)), TorsoDir(p, -1f, -0.6f, -0.5f));
            return p;
        }

        /// <summary>From sitting at <paramref name="zSit"/> onto the feet at the root: sit (a..b), squat (b..c), standing at d.</summary>
        static CharacterPose RiseFromFloor(float t, float zSit, float a, float b, float c, float d)
        {
            var sit = FloorSitPose(zSit);
            if (t < b) return sit;
            var squat = RiseSquatPose(zSit * 0.4f);
            if (t < c) return CharacterPose.Lerp(sit, squat, ActionTimeline.SmoothStep01(ActionTimeline.Remap01(t, b, c)));
            return CharacterPose.Lerp(squat, CharacterPose.Identity, ActionTimeline.SmoothStep01(ActionTimeline.Remap01(t, c, d)));
        }

        /// <summary>Seeker kneeling astride the victim's chest (no arms yet).</summary>
        static CharacterPose SeekerMount(float lean, float twist, float rise)
        {
            var p = CharacterPose.Identity;
            p.PelvisPos = new Vector3(0f, MountY + rise, MountZ);
            p.Pelvis = Quaternion.Euler(0f, twist * 0.25f, 0f);
            p.Torso = Quaternion.Euler(lean, twist, 0f);
            p.Head = Quaternion.Euler(20f - lean * 0.2f, -twist * 0.5f, 0f);
            p.SolveLeg(0, MountSoleR, new Vector3(0.7f, -0.3f, 1f));
            p.SolveLeg(1, MountSoleL, new Vector3(-0.7f, -0.3f, 1f));
            return p;
        }

        /// <summary>Seeker 0 .. <see cref="KillCore.FistLand"/>: crouch, leap with the arms out for the shoulders, down onto the victim.</summary>
        CharacterPose SeekerLeap(in CharacterPose current, float t)
        {
            const float Jump = 0.22f;
            float crouch = Seg(t, 0f, 0.18f) * (1f - Seg(t, 0.2f, 0.36f));
            float fly = ActionTimeline.Remap01(t, Jump, KillCore.FistLand), fs = ActionTimeline.SmoothStep01(fly);
            var p = CharacterPose.Identity;
            p.PropR = current.PropR;
            // Up to the tackle he flies at the victim's chest; from then on his hips stay on that chest (the victim's real
            // torso bone) all the way down, so the two bodies never pass through each other.
            float fall = ActionTimeline.Remap01(t, KillCore.FistTackle, KillCore.FistLand);
            Vector3 seat = VictimTorso(new Vector3(0f, Mathf.Lerp(0.14f, SeatLocal.y, fall), SeatLocal.z));
            Vector3 from = new Vector3(0f, 0.64f - 0.15f * crouch, 0.02f);
            float reachT = ActionTimeline.Remap01(t, Jump, KillCore.FistTackle);
            p.PelvisPos = t >= KillCore.FistTackle ? seat
                : Vector3.Lerp(from, seat, ActionTimeline.SmoothStep01(reachT)) + Vector3.up * (0.1f * Mathf.Sin(Mathf.PI * reachT));
            float lean = 16f * crouch + 30f * Seg(t, 0.2f, 0.5f);
            p.Torso = Quaternion.Euler(lean, 0f, 0f);
            p.Head = Quaternion.Euler(-lean * 0.45f, 0f, 0f);

            // Legs: push off, trail behind in the air, fold under to kneel astride.
            float trail = Seg(t, Jump, 0.42f), land = Seg(t, 0.6f, KillCore.FistLand - 0.03f);
            for (int leg = 0; leg < 2; leg++)
            {
                float sx = leg == 0 ? 1f : -1f;
                Vector3 stand = new Vector3(0.13f * sx, 0f, leg == 0 ? -0.06f : 0.08f);
                Vector3 air = p.PelvisPos + new Vector3(0.15f * sx, -0.4f, -0.36f + (leg == 0 ? 0.08f : 0f));
                Vector3 sole = Vector3.Lerp(Vector3.Lerp(stand, air, trail), leg == 0 ? MountSoleR : MountSoleL, land);
                p.SolveLeg(leg, sole, Vector3.Lerp(new Vector3(0.1f * sx, 0f, 1f), new Vector3(0.7f * sx, -0.3f, 1f), land));
            }

            // Arms: swung back in the crouch, then out for the shoulders (his right hand takes the victim's left one).
            float reach = Seg(t, 0.14f, 0.46f);
            Vector3 backR = p.TorsoPoint(new Vector3(0.3f, 0.3f, -0.22f)), backL = p.TorsoPoint(new Vector3(-0.3f, 0.3f, -0.22f));
            p.SolveArm(0, Vector3.Lerp(backR, VictimTorso(PinLeftLocal), reach), TorsoDir(p, 1f, 0.2f, -0.6f));
            p.SolveArm(1, Vector3.Lerp(backL, VictimTorso(PinRightLocal), reach), TorsoDir(p, -1f, 0.2f, -0.6f));
            return CharacterPose.Lerp(current, p, Seg(t, 0f, 0.14f));
        }

        /// <summary>Victim 0 .. <see cref="KillCore.FistLand"/>: hands up, half a step back, then down backwards under the seeker.</summary>
        static CharacterPose VictimTackled(float t)
        {
            float brace = Seg(t, 0.05f, 0.4f);
            var stand = VictimStand(t, 0f, 0.05f * brace, 0.6f * brace, -8f * brace, 0.5f * brace, 0f, 0.02f * brace,
                Vector3.Lerp(HandsRestR, new Vector3(0.15f, 0.62f, 0.32f), brace), Vector3.Lerp(HandsRestL, new Vector3(-0.15f, 0.6f, 0.34f), brace));
            if (t < KillCore.FistTackle) return stand;
            var down = FistSupine(t, 0f, 0f);
            FistGuard(ref down, 1f, t);
            return CharacterPose.Lerp(stand, down, ActionTimeline.EaseIn(ActionTimeline.Remap01(t, KillCore.FistTackle, KillCore.FistLand)));
        }

        // ================================================================== beating: seeker

        /// <summary>0..1 fist drawn back before the punch landing at <paramref name="h"/>.</summary>
        static float PunchCock(float t, float h) => Seg(t, h - 0.27f, h - 0.13f) * (1f - Seg(t, h - 0.1f, h - 0.02f));

        /// <summary>0..1 fist on the face: a fast strike ending at <paramref name="h"/>, then back.</summary>
        static float PunchStrike(float t, float h)
        {
            if (t < h - 0.1f) return 0f;
            if (t < h) { float x = (t - (h - 0.1f)) / 0.1f; return x * x; }
            return 1f - Seg(t, h + 0.04f, h + 0.28f);
        }

        CharacterPose SeekerFistBeat(in CharacterPose current, float t)
        {
            if (t < KillCore.FistLand) return SeekerLeap(current, t);
            var hits = KillCore.FistBeatHits;
            float thrown = ActionTimeline.Remap01(t, KillCore.FistThrow + 0.3f, KillCore.FistThrow + 0.85f);

            // Per arm: how far back / how far into the face (even punches = right fist).
            float cockR = 0f, cockL = 0f, hitR = 0f, hitL = 0f;
            for (int i = 0; i < hits.Length; i++)
            {
                float c = PunchCock(t, hits[i]), s = PunchStrike(t, hits[i]);
                if (i % 2 == 0) { cockR = Mathf.Max(cockR, c); hitR = Mathf.Max(hitR, s); }
                else { cockL = Mathf.Max(cockL, c); hitL = Mathf.Max(hitL, s); }
            }
            // One more punch is on its way when the victim bucks.
            cockR = Mathf.Max(cockR, Seg(t, KillCore.FistThrow - 0.05f, KillCore.FistThrow + 0.2f));

            float lean = 34f + 26f * (hitR + hitL) - 9f * (cockR + cockL);
            float twist = -26f * hitR + 26f * hitL + 13f * cockR - 13f * cockL;
            var p = SeekerMount(lean, twist, 0.025f * (cockR + cockL));
            p.PropR = current.PropR;
            Vector3 restR = VictimTorso(PinLeftLocal), restL = VictimTorso(PinRightLocal);
            Vector3 backR = p.TorsoPoint(new Vector3(0.3f, 0.74f, -0.14f)), backL = p.TorsoPoint(new Vector3(-0.3f, 0.74f, -0.14f));
            Vector3 faceR = VictimHead(new Vector3(-2f * Px, 3.6f * Px, 4.4f * Px)), faceL = VictimHead(new Vector3(2f * Px, 3.6f * Px, 4.4f * Px));
            p.SolveArm(0, Vector3.Lerp(Vector3.Lerp(restR, backR, cockR), faceR, hitR), TorsoDir(p, 1f, 0.3f, -0.6f));
            p.SolveArm(1, Vector3.Lerp(Vector3.Lerp(restL, backL, cockL), faceL, hitL), TorsoDir(p, -1f, 0.3f, -0.6f));
            var mounted = t < KillCore.FistLand + 0.2f ? CharacterPose.Lerp(SeekerLeap(current, KillCore.FistLand), p, Seg(t, KillCore.FistLand, KillCore.FistLand + 0.2f)) : p;
            if (thrown <= 0f) return mounted;

            // Thrown off: backwards through the air to where he started, lands sitting, dazed, then gets up.
            const float SitZ = -0.55f; // behind his starting place: well clear of the hider getting up
            float landAt = KillCore.FistThrow + 0.85f, upAt = KillCore.FistBeatSeekerUp - 1.1f;
            if (t >= landAt)
            {
                var up = RiseFromFloor(t, SitZ, landAt, upAt, upAt + 0.55f, KillCore.FistBeatSeekerUp - 0.1f);
                float daze = 1f - Seg(t, upAt - 0.2f, upAt + 0.2f);
                up.Head = up.Head * Quaternion.Euler(8f * daze, 16f * Mathf.Sin(t * 13f) * daze, 0f);
                up.PropR = current.PropR;
                return up;
            }
            var sit = FloorSitPose(SitZ);
            var fall = CharacterPose.Lerp(mounted, sit, ActionTimeline.SmoothStep01(thrown));
            float arc = Mathf.Sin(Mathf.PI * thrown);
            fall.PelvisPos += new Vector3(0.06f * arc, 0.26f * arc, 0f);
            fall.Pelvis = Quaternion.Euler(-46f * arc, 0f, 9f * arc) * fall.Pelvis;
            // Arms and legs fly up.
            fall.SolveArm(0, Vector3.Lerp(fall.HandPos(0), fall.TorsoPoint(new Vector3(0.42f, 0.78f, 0.2f)), arc), TorsoDir(fall, 1f, 0f, -0.5f));
            fall.SolveArm(1, Vector3.Lerp(fall.HandPos(1), fall.TorsoPoint(new Vector3(-0.42f, 0.74f, 0.24f)), arc), TorsoDir(fall, -1f, 0f, -0.5f));
            fall.PropR = current.PropR;
            return fall;
        }

        // ================================================================== beating: victim

        CharacterPose VictimFistBeat(float t)
        {
            if (t < KillCore.FistLand) return VictimTackled(t);
            var hits = KillCore.FistBeatHits;
            float t0 = KillCore.FistThrow;
            float upAt = t0 + 0.55f; // on the back until then, then sits up and stands

            if (t >= upAt)
            {
                var rise = RiseFromFloor(t, BackPelvis.z, upAt, upAt + 0.38f, upAt + 0.75f, KillCore.FistBeatVictimUp - 0.05f);
                // The sit-up itself: from flat on the back.
                if (t < upAt + 0.38f)
                {
                    var flat = FistSupine(t, 0.2f, 0f);
                    FistGuard(ref flat, 0.2f, t);
                    return CharacterPose.Lerp(flat, rise, ActionTimeline.SmoothStep01(ActionTimeline.Remap01(t, upAt, upAt + 0.38f)));
                }
                return rise;
            }

            float weak = Seg(t, 1.3f, 4.6f);
            float fight = Seg(t, t0 - 0.1f, t0 + 0.2f);                                    // the last effort
            float buck = Seg(t, t0 + 0.08f, t0 + 0.3f) * (1f - Seg(t, t0 + 0.42f, t0 + 0.55f));
            var p = FistSupine(t, Mathf.Lerp(0.9f - 0.55f * weak, 0.25f, fight), buck);

            // Head: snaps aside with every punch (the seeker's right fist comes from our left), rolls back slower.
            float yaw = 0f, jolt = 0f;
            for (int i = 0; i < hits.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float snap = Mathf.Min(1.2f, Pulse(t, hits[i])) + 0.55f * Seg(t, hits[i], hits[i] + 0.08f) * (1f - Seg(t, hits[i] + 0.2f, hits[i] + 0.42f));
                yaw += side * 30f * snap;
                jolt += Pulse(t, hits[i]);
            }
            p.Head = Quaternion.Euler(-6f + 7f * Mathf.Min(1.5f, jolt) + 10f * weak * (1f - fight), yaw, 0f);
            p.PelvisPos += new Vector3(0f, 0f, -0.012f * Mathf.Min(1.5f, jolt));

            // Arms: guard over the face, weaker and weaker; then both hands on the seeker's chest and a shove.
            FistGuard(ref p, 1f - 0.75f * weak, t);
            if (fight > 0f)
            {
                float shove = Seg(t, t0 + 0.26f, t0 + 0.4f);
                Vector3 chestR = KillerBone(2, new Vector3(-0.12f, 0.42f, 0.13f), new Vector3(0.12f, 0.7f, MountZ + 0.1f));
                Vector3 chestL = KillerBone(2, new Vector3(0.12f, 0.42f, 0.13f), new Vector3(-0.12f, 0.7f, MountZ + 0.1f));
                Vector3 lift = new Vector3(0f, 0.12f * shove, 0f);
                ArmTo(ref p, 0, chestR + lift, fight);
                ArmTo(ref p, 1, chestL + lift, fight);
            }
            return p;
        }
    }
}
