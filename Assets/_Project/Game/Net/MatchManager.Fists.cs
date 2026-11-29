using System.Collections;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>Bare-hands attack numbers.</summary>
    public static class FistTuning
    {
        /// <summary>After a beating the hider runs faster for this long ("adrenaline").</summary>
        public const float BoostTime = 8f, BoostSpeed = 1.25f;
    }

    /// <summary>
    /// The seeker attacking with empty hands (F with neither the knife, the Glock nor the saw drawn; same range as the
    /// knife). A healthy hider is beaten up (<see cref="KillMove.FistBeat"/>): the seeker leaps on, punches the face
    /// for four seconds, the hider throws him off, is marked <see cref="NetPlayer.Beaten"/> and runs
    /// <see cref="FistTuning.BoostSpeed"/> x faster for <see cref="FistTuning.BoostTime"/> s while the seeker is still
    /// getting up. A hider that is already hurt (beaten, wounded, limping, a limb missing) is strangled
    /// (<see cref="KillMove.FistChoke"/>, through <see cref="KnifeRoutine"/>): dead, not downed.
    /// </summary>
    public partial class MatchManager
    {
        /// <summary>Server: the F attack with empty hands (the checks of <see cref="ServerKnife"/> are done).</summary>
        private void ServerFists(NetPlayer seeker, NetPlayer victim)
        {
            if (_slashGrace.TryGetValue(victim.NetworkObjectId, out double g) && Now < g) return;
            ServerRcForcePark(victim);
            bool hurt = victim.Beaten.Value || victim.Limping.Value || victim.Wounded.Value || victim.Severed.Value != 0;
            if (hurt) StartCoroutine(KnifeRoutine(seeker, victim, forced: KillMove.FistChoke, fists: true));
            else StartCoroutine(FistBeatRoutine(seeker, victim));
        }

        private IEnumerator FistBeatRoutine(NetPlayer seeker, NetPlayer victim)
        {
            const KillMove move = KillMove.FistBeat;
            seeker.Busy.Value = true;
            victim.Busy.Value = true;
            Cinematics.RoundStats.Hit(seeker, victim, Cinematics.KillWeapon.Knife);

            // Face each other, as for a knife kill.
            Vector3 vp = victim.transform.position;
            Vector3 dir = seeker.transform.position - vp;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -victim.transform.forward;
            dir.Normalize();
            seeker.TeleportRpc(vp + dir * Tuning.KnifeStandOff, Quaternion.LookRotation(-dir).eulerAngles.y);
            victim.TeleportRpc(vp, Quaternion.LookRotation(dir).eulerAngles.y);
            yield return new WaitForSeconds(0.1f);

            Debug.Log($"[Match] fists {seeker.Nick} -> {victim.Nick}: {move}");
            seeker.KnifeSequenceRpc(victim.NetworkObjectId, (byte)move, false);

            // The hider is up first: beaten, boosted, free to run.
            float free = KillMoves.VictimDuration(move);
            yield return new WaitForSeconds(free);
            if (victim != null && victim.IsSpawned)
            {
                victim.Busy.Value = false;
                if (victim.Life.Value == LifeState.Alive)
                {
                    victim.Beaten.Value = true;
                    victim.BoostUntil.Value = Now + FistTuning.BoostTime;
                    _slashGrace[victim.NetworkObjectId] = Now + 1.6;
                    victim.ToastRpc($"ADRENALINA: +{(FistTuning.BoostSpeed - 1f) * 100f:0}% prędkości przez {FistTuning.BoostTime:0} s - uciekaj!", 3.5f);
                }
            }
            yield return new WaitForSeconds(Mathf.Max(0f, KillMoves.SequenceDuration(move) - free));
            if (seeker != null && seeker.IsSpawned)
            {
                seeker.Busy.Value = false;
                seeker.AttackReadyAt.Value = Now + Tuning.AttackCooldown;
            }
        }
    }
}
