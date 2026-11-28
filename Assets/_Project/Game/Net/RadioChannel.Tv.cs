using Unity.Collections;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// The ops only the lobby TV uses (<see cref="MatchManager.LobbyTv"/>): "play now" puts a link right after the current
    /// video and jumps to it, "stop" empties the channel (back to the CCTV picture), "move" reorders the queue.
    /// Everything else (common start after every copy buffered, pause, seek, volume, the end of a video) is the
    /// boombox logic of <see cref="RadioChannel"/>.
    /// </summary>
    public sealed partial class RadioChannel
    {
        /// <summary>Server: <see cref="RadioOp.Replace"/> / <see cref="RadioOp.Clear"/>. False = refused (no change).</summary>
        private bool ServerTvOp(ref RadioState r, RadioOp op, string url)
        {
            if (op == RadioOp.Replace)
            {
                // "Play now": right after the current entry, the rest of the queue stays.
                if (!MatchManager.IsYoutubeUrl(url) || Queue.Count >= MatchManager.RadioMaxQueue) return false;
                int at = Mathf.Clamp(r.Index + 1, 0, Queue.Count);
                Queue.Insert(at, new FixedString128Bytes(url.Trim()));
                r.Index = at;
                BeginLoad(ref r);
                return true;
            }
            if (op == RadioOp.Clear)
            {
                if (Queue.Count > 0) Queue.Clear();
                Stop(ref r);
                r.Index = -1;
                return true;
            }
            return false;
        }

        /// <summary>Server: <see cref="RadioOp.Move"/> "from,to" - reorders the queue; the current entry stays the current one.</summary>
        private bool ServerMove(ref RadioState r, string arg)
        {
            var parts = (arg ?? "").Split(',');
            int n = Queue.Count;
            if (parts.Length != 2 || !TryNumber(parts[0], out int from) || !TryNumber(parts[1], out int to)) return false;
            if (from < 0 || from >= n || to < 0 || to >= n || from == to) return false;
            var item = Queue[from];
            Queue.RemoveAt(from);
            Queue.Insert(to, item);
            if (r.Index == from) r.Index = to;
            else if (from < r.Index && to >= r.Index) r.Index--;
            else if (from > r.Index && to <= r.Index) r.Index++;
            return true;
        }

        /// <summary>Server: something is chosen (playing, paused or loading).</summary>
        public bool HasCurrent => Current != null;

        /// <summary>Server: empty and stopped, the volume kept (a round started).</summary>
        public void ServerStop()
        {
            var r = State.Value;
            if (Queue.Count > 0) Queue.Clear();
            Stop(ref r);
            r.Index = -1;
            State.Value = r;
            Debug.Log($"{Tag} stopped");
        }
    }
}
