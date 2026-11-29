using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Bare-hands kill (<see cref="KillMove.FistChoke"/>, on a victim that is already hurt): the same leap and mount as
    /// the beating (<c>Fists.cs</c>), then both hands on the throat. The seeker bears down with his weight and shakes
    /// with the effort; the victim claws at his wrists, bucks and kicks, weakens (<see cref="KillCore.FistChokeLimp"/>:
    /// the hands slide off, the legs go still, the head rolls aside) and is dead at <see cref="KillCore.FistChokeDead"/>.
    /// The seeker lets go at <see cref="KillCore.FistChokeRelease"/>, sits back, stands up and steps back to his place.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Victim head-local points the thumbs close on (the neck, just under the chin).</summary>
        static readonly Vector3 NeckRightLocal = new Vector3(-0.055f, 0.01f, 0.1f), NeckLeftLocal = new Vector3(0.055f, 0.01f, 0.1f);

        /// <summary>
        /// The body was strangled: it stays as it died (on the back, head away from the killer) instead of the usual dead
        /// pose, which lies the other way round - without this it turned by 180 degrees the moment it died.
        /// </summary>
        bool deadOnBack;

        /// <summary>Dead pose of this body: the usual one, or the last frame of the strangling.</summary>
        CharacterPose LyingDeadPose() => deadOnBack ? VictimFistChoke(KillCore.FistChokeDead) : DeadPose();

        CharacterPose SeekerFistChoke(in CharacterPose current, float t)
        {
            if (t < KillCore.FistLand) return SeekerLeap(current, t);
            float grip = Seg(t, KillCore.FistLand + 0.05f, 1.25f);
            float release = Seg(t, KillCore.FistChokeRelease, KillCore.FistChokeRelease + 0.4f);
            float strain = grip * (1f - release);
            // The squeezes: a harder push at every mark.
            float push = 0f;
            foreach (float h in KillCore.FistChokeHits) push += Seg(t, h - 0.12f, h + 0.05f) * (1f - Seg(t, h + 0.3f, h + 0.7f));
            push = Mathf.Min(1f, push) * strain;

            float lean = Mathf.Lerp(32f, 52f + 7f * push + 1.5f * Mathf.Sin(t * 21f) * strain, grip) - 26f * release;
            var p = SeekerMount(lean, 3f * Mathf.Sin(t * 5f) * strain, 0.05f * strain + 0.03f * push);
            p.PropR = current.PropR;
            p.Head = p.Head * Quaternion.Euler(6f * push, 0f, 0f);
            Vector3 shake = Tremble(t, 0.006f * strain);
            Vector3 neckR = VictimHead(NeckRightLocal) + shake, neckL = VictimHead(NeckLeftLocal) - shake;
            Vector3 restR = p.TorsoPoint(new Vector3(0.2f, 0.28f, 0.3f)), restL = p.TorsoPoint(new Vector3(-0.2f, 0.28f, 0.3f));
            Vector3 pinR = VictimTorso(PinLeftLocal), pinL = VictimTorso(PinRightLocal);
            p.SolveArm(0, Vector3.Lerp(Vector3.Lerp(pinR, neckR, grip), restR, release), TorsoDir(p, 1f, 0.5f, -0.5f));
            p.SolveArm(1, Vector3.Lerp(Vector3.Lerp(pinL, neckL, grip), restL, release), TorsoDir(p, -1f, 0.5f, -0.5f));
            var mounted = t < KillCore.FistLand + 0.2f ? CharacterPose.Lerp(SeekerLeap(current, KillCore.FistLand), p, Seg(t, KillCore.FistLand, KillCore.FistLand + 0.2f)) : p;

            // Off the body: up onto the feet over it, a step back to the starting place.
            float up0 = KillCore.FistChokeRelease + 0.45f, up1 = up0 + 0.5f, end = KillCore.FistChokeSeekerUp - 0.1f;
            if (t < up0) return mounted;
            var squat = RiseSquatPose(MountZ - 0.2f);
            if (t < up1) return CharacterPose.Lerp(mounted, squat, ActionTimeline.SmoothStep01(ActionTimeline.Remap01(t, up0, up1)));
            float back = ActionTimeline.Remap01(t, up1, end);
            var stand = CharacterPose.Lerp(squat, CharacterPose.Identity, ActionTimeline.SmoothStep01(back));
            // Two steps backwards while straightening up.
            float s = ActionTimeline.SmoothStep01(back);
            // Round the body, not through its legs: a curve out to his right on the way back.
            float side = 0.55f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(back * 1.1f));
            stand.PelvisPos += new Vector3(side, 0f, 0f);
            stand.SolveLeg(0, Step(new Vector3(0.14f, 0f, MountZ - 0.17f), new Vector3(0.13f, 0f, 0f), back, 0.05f, 0.55f) + new Vector3(side, 0f, 0f), new Vector3(0.1f, 0f, 1f));
            stand.SolveLeg(1, Step(new Vector3(-0.14f, 0f, MountZ - 0.23f), new Vector3(-0.13f, 0f, 0f), back, 0.45f, 1f) + new Vector3(side, 0f, 0f), new Vector3(-0.1f, 0f, 1f));
            stand.Head = stand.Head * Quaternion.Euler(18f * (1f - s), 0f, 0f); // still looking at the body
            stand.PropR = current.PropR;
            return stand;
        }

        CharacterPose VictimFistChoke(float t)
        {
            if (t < KillCore.FistLand) return VictimTackled(t);
            float limp = Seg(t, KillCore.FistChokeLimp - 0.5f, KillCore.FistChokeLimp + 0.6f);
            float fight = 1f - limp;
            // Bucking against the weight, slower and lower every time.
            float buck = 0.55f * Mathf.Max(0f, Mathf.Sin((t - KillCore.FistLand) * 4.4f)) * fight;
            var p = FistSupine(t, fight, buck);
            float gone = Seg(t, KillCore.FistChokeDead - 0.5f, KillCore.FistChokeDead - 0.05f);
            p.Head = Quaternion.Euler(-20f + 14f * gone, 20f * Mathf.Sin(t * 8.3f) * fight + 48f * gone, 6f * Mathf.Sin(t * 6.1f) * fight);

            // Hands on the seeker's wrists (our right hand finds his left arm), pulling; then they slide off to the floor.
            Vector3 jitter = Tremble(t, 0.012f * fight);
            Vector3 wristR = KillerForearm(1, 0.8f) + jitter, wristL = KillerForearm(0, 0.8f) - jitter;
            Vector3 floorR = new Vector3(0.46f, 0.06f, BackPelvis.z - 0.34f), floorL = new Vector3(-0.42f, 0.06f, BackPelvis.z - 0.5f);
            float hold = Seg(t, KillCore.FistLand, 1.3f);
            FistGuard(ref p, 1f, t);
            ArmTo(ref p, 0, Vector3.Lerp(wristR, floorR, limp), hold);
            ArmTo(ref p, 1, Vector3.Lerp(wristL, floorL, Seg(t, KillCore.FistChokeLimp - 0.2f, KillCore.FistChokeLimp + 0.9f)), hold);
            return p;
        }
    }
}
