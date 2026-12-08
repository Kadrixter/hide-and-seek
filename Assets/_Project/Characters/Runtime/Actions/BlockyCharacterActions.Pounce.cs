using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Clock of the pounce kill (seconds from the leap), see <c>BlockyCharacterActions.Pounce.cs</c>.</summary>
    public static class PounceKill
    {
        /// <summary>The leap hits the victim / both are on the floor (the bare-hands kills' leap).</summary>
        public const float Tackle = KillCore.FistTackle, Land = KillCore.FistLand;
        /// <summary>The blade goes into the chest.</summary>
        public static readonly float[] Stabs = { 1.5f, 2.3f, 2.9f };
        /// <summary>The victim stops fighting (the last stab) and is dead.</summary>
        public const float Limp = 2.9f, Dead = 3.5f;
        /// <summary>The killer pulls the knife out and sits back; starts to get up; stands beside the body.</summary>
        public const float Release = 3.2f, Rise = 4.2f, Up = 5.5f;
    }

    /// <summary>
    /// A short knife kill for the cinematics (the garage break-in film, 7.12): the leap and the mount of the
    /// bare-hands kills (<c>Fists.cs</c>: the killer leaps at the victim, who goes down backwards, and lands kneeling
    /// astride the chest), but with the knife held high in the leap and driven down into the chest three times
    /// (<see cref="PounceKill.Stabs"/>); the victim kicks and guards the face, jolts with every stab and goes limp;
    /// the killer gets up and steps off the body to his left. Both sides are pure functions of the time (no action is
    /// started), the same layout as every kill: the killer at his root facing +Z, the victim
    /// <see cref="KnifeAttackDistance"/> ahead facing him.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Where the blade goes in (the victim's torso space): the blood comes from here.</summary>
        public static Vector3 PounceWoundLocal => ChestLocal;

        /// <summary>0 = the knife raised over the shoulder, 1 = the blade in; a fast strike, a short hold, back up.</summary>
        static float PounceStab(float t, out float raised)
        {
            float strike = 0f;
            raised = Seg(t, 0.15f, 0.42f) * (1f - Seg(t, PounceKill.Release, PounceKill.Release + 0.35f));
            foreach (float h in PounceKill.Stabs)
            {
                if (t < h - 0.09f || t > h + 0.34f) continue;
                if (t < h) { float x = (t - (h - 0.09f)) / 0.09f; strike = x * x; }
                else strike = 1f - Seg(t, h + 0.12f, h + 0.34f);
            }
            return strike;
        }

        /// <summary>
        /// The killer at <paramref name="t"/> s from the leap. <paramref name="blade"/> = where the knife's blade points
        /// (his root space; set it on the hand's prop socket with weight <paramref name="bladeW"/>).
        /// </summary>
        public CharacterPose PounceSeekerPose(in CharacterPose current, float t, BlockyCharacter victim, out Vector3 blade, out float bladeW)
        {
            EnsureInit();
            knifeVictim = victim;
            float strike = PounceStab(t, out float raised);
            bladeW = raised;
            CharacterPose p;
            if (t < PounceKill.Land + 0.2f)
            {
                p = SeekerLeap(current, Mathf.Min(t, PounceKill.Land));
                if (t < PounceKill.Land) AvoidHeads(ref p, VictimHead(new Vector3(0f, 4f * Px, 0f)));
            }
            else p = current;
            Vector3 chest = VictimTorso(ChestLocal);
            if (t >= PounceKill.Land)
            {
                // astride the chest: the left hand pins a shoulder, the body drops into every stab
                float release = Seg(t, PounceKill.Release, PounceKill.Release + 0.4f);
                float cock = raised * (1f - strike);
                var m = SeekerMount(30f + 24f * strike - 8f * cock - 22f * release, -16f * strike + 10f * cock, 0.03f * cock);
                // (after the last stab the head comes up: he looks after the ones who run)
                m.Head = m.Head * Quaternion.Euler(-26f * Seg(t, PounceKill.Limp + 0.25f, PounceKill.Release + 0.3f), 0f, 0f);
                Vector3 rest = m.TorsoPoint(new Vector3(-0.2f, 0.28f, 0.3f));
                m.SolveArm(1, Vector3.Lerp(VictimTorso(PinRightLocal), rest, release), TorsoDir(m, -1f, 0.3f, -0.6f));
                p = t < PounceKill.Land + 0.2f ? CharacterPose.Lerp(p, m, Seg(t, PounceKill.Land, PounceKill.Land + 0.2f)) : m;
            }
            // the knife: over the right shoulder from the leap on, down into the chest, out and up again
            Vector3 high = p.TorsoPoint(new Vector3(0.3f, 0.98f, -0.04f));
            Vector3 dir = (chest - high).normalized;
            Vector3 hand = Vector3.Lerp(high, chest - dir * (Blade - 0.03f), strike);
            Vector3 side = p.TorsoPoint(new Vector3(0.3f, 0.24f, 0.22f));
            var a = p;
            a.SolveArm(0, Vector3.Lerp(side, hand, raised), TorsoDir(p, 1f, 0.2f, -0.6f));
            CharacterPose.LerpArm(ref p, a, 0, t < PounceKill.Land ? raised : 1f);
            blade = Vector3.Slerp(TorsoDir(p, 0f, -0.75f, 0.65f), dir, Mathf.Max(strike, Seg(t, PounceKill.Land - 0.2f, PounceKill.Land + 0.1f)));
            if (t < PounceKill.Rise) return p;

            // off the body: up and out to his left, the left foot first, the right one over the legs
            float k = ActionTimeline.Remap01(t, PounceKill.Rise, PounceKill.Up), s = ActionTimeline.SmoothStep01(k);
            float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 1.15f));
            Vector3 st = PounceStandLocal;
            var r = CharacterPose.Identity;
            r.PelvisPos = Vector3.Lerp(new Vector3(0f, MountY, MountZ), new Vector3(st.x, r.PelvisPos.y, st.z), s) + new Vector3(0f, -0.05f * push, 0f);
            r.Torso = Quaternion.Euler(Mathf.Lerp(8f, 0f, s) + 24f * push, 14f * push, 0f);
            r.Head = Quaternion.Euler(-12f * push, -10f * push, 0f);
            r.SolveLeg(1, Step(MountSoleL, st + new Vector3(-0.13f, 0f, 0.03f), k, 0.05f, 0.45f, 0.12f), new Vector3(-0.3f, 0f, 1f));
            r.SolveLeg(0, Step(MountSoleR, st + new Vector3(0.13f, 0f, -0.04f), k, 0.45f, 0.92f, 0.3f), new Vector3(0.2f, 0f, 1f));
            // the knife low at his side
            r.SolveArm(0, r.TorsoPoint(new Vector3(0.3f, 0.2f, 0.16f)), TorsoDir(r, 1f, -0.4f, -0.6f));
            r.SolveArm(1, r.TorsoPoint(new Vector3(-0.29f, 0.16f, 0.1f)), TorsoDir(r, -1f, -0.4f, -0.6f));
            var from = CharacterPose.Lerp(p, r, Seg(k, 0f, 0.2f));
            var end = current;
            end.PelvisPos += st;
            return CharacterPose.Lerp(from, end, Seg(k, 0.82f, 1f));
        }

        /// <summary>
        /// Where the killer stands at <see cref="PounceKill.Up"/> (his root space at the leap): beside the body. The
        /// caller moves his root there at that moment (the pose ends as the standing one shifted by this).
        /// </summary>
        public static Vector3 PounceStandLocal => new Vector3(-0.52f, 0f, MountZ - 0.45f);

        /// <summary>
        /// Turns the prop in the right hand so its blade points along <paramref name="dirRoot"/> (root space), with weight
        /// <paramref name="w"/> over the hold of the held item. Call after the pose is applied (a cinematic's puppet).
        /// </summary>
        public void AimHeldProp(Vector3 dirRoot, float w)
        {
            EnsureInit();
            if (socketR == null || w <= 0f || dirRoot.sqrMagnitude < 1e-6f) return;
            Vector3 d = dirRoot.normalized;
            var rot = transform.rotation * Quaternion.LookRotation(d, Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up);
            socketR.rotation = Quaternion.Slerp(socketR.rotation, rot, Mathf.Clamp01(w));
        }

        /// <summary>The victim at <paramref name="t"/> s from the killer's leap: braces, goes down backwards, fights, jolts with the stabs, dies.</summary>
        public static CharacterPose PounceVictimPose(float t)
        {
            if (t < PounceKill.Land) return VictimTackled(t);
            float limp = Seg(t, PounceKill.Limp - 0.05f, PounceKill.Dead);
            float fight = 1f - limp;
            float jolt = 0f, weak = 0f;
            for (int i = 0; i < PounceKill.Stabs.Length; i++)
            {
                jolt += Pulse(t, PounceKill.Stabs[i], i == PounceKill.Stabs.Length - 1 ? 1.3f : 1f);
                weak += Seg(t, PounceKill.Stabs[i], PounceKill.Stabs[i] + 0.3f) / PounceKill.Stabs.Length;
            }
            jolt = Mathf.Min(1.5f, jolt);
            // bucking under the weight, arching off the floor with every stab
            float buck = (0.45f * Mathf.Max(0f, Mathf.Sin((t - PounceKill.Land) * 5.2f)) * (1f - 0.6f * weak) + 0.5f * jolt) * fight;
            var p = FistSupine(t, (0.95f - 0.5f * weak) * fight, buck);
            p.Head = Quaternion.Euler(-10f - 18f * jolt + 10f * limp, 16f * Mathf.Sin(t * 8.3f) * fight * (1f - weak * 0.5f) + 46f * limp, 5f * Mathf.Sin(t * 6.1f) * fight);
            // the forearms over the face, weaker with every stab, then the arms fall out on the floor
            FistGuard(ref p, Mathf.Clamp01(1f - 0.3f * weak - limp * 1.2f + 0.15f * jolt), t);
            // the legs: kicking, then sliding out flat, one knee fallen aside
            if (limp > 0f)
            {
                var flat = p;
                flat.SolveLeg(0, new Vector3(0.2f, 0.03f, 0.3f), new Vector3(0.9f, 0.5f, 0.2f));
                flat.SolveLeg(1, new Vector3(-0.17f, 0.03f, 0.26f), new Vector3(-0.2f, 1f, 0.2f));
                float k = ActionTimeline.SmoothStep01(limp);
                p.HipR = Quaternion.Slerp(p.HipR, flat.HipR, k); p.KneeR = Quaternion.Slerp(p.KneeR, flat.KneeR, k);
                p.HipL = Quaternion.Slerp(p.HipL, flat.HipL, k); p.KneeL = Quaternion.Slerp(p.KneeL, flat.KneeL, k);
            }
            var down = VictimTackled(PounceKill.Land);
            return t < PounceKill.Land + 0.15f ? CharacterPose.Lerp(down, p, Seg(t, PounceKill.Land, PounceKill.Land + 0.15f)) : p;
        }
    }
}
