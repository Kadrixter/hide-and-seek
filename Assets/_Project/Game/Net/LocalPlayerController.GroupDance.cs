using HideAndSeek.Characters;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// "E  dołącz do ... (Nick)" next to a group emote (<see cref="GroupDances"/>): any member within
    /// <see cref="GroupDances.JoinRange"/> on the same floor, nothing needed in view (the dance is loud enough). Lower
    /// priority than anything close at hand (the distance is offered with a margin).
    /// </summary>
    public partial class LocalPlayerController
    {
        private NetPlayer _danceTarget;

        private void GroupDancePrompt(Vector3 eye, System.Action<PromptKind, Vector3, string, float> offer)
        {
            _danceTarget = null;
            if (_p.GroupVar.Value.Active || _p.Seat.Value >= 0 || _p.Life.Value != LifeState.Alive) return;
            NetPlayer best = null;
            float bestD = float.MaxValue;
            foreach (var o in NetPlayer.All)
            {
                if (o == null || o == _p || !o.IsSpawned || !o.GroupVar.Value.Active) continue;
                var g = o.GroupVar.Value;
                if (g.Count >= GroupFormation.Max((EmoteId)g.Id)) continue;
                Vector3 d = o.transform.position - _p.transform.position;
                if (Mathf.Abs(d.y) > 0.8f) continue;
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat > GroupDances.JoinRange || flat >= bestD) continue;
                best = o;
                bestD = flat;
            }
            if (best == null || !EmoteRules.Free(_p, out _)) return;
            var info = Emotes.Get((EmoteId)best.GroupVar.Value.Id);
            var leader = NetPlayer.Find(best.GroupVar.Value.Leader);
            if (leader == null) leader = best;
            _danceTarget = best;
            string what = info != null && !string.IsNullOrEmpty(info.Join) ? info.Join : "dołącz do tańca";
            offer(PromptKind.JoinDance, best.ChestPosition + Vector3.up * 0.75f, $"E  {what} ({leader.Nick})", 2.4f + bestD * 0.25f);
        }
    }
}
