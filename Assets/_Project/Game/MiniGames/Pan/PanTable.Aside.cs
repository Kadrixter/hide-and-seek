using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// Aces laid aside (house rule, <see cref="PanGame.Aside"/>): face up in a short row on the felt in front of the
    /// seat that laid them, away from the pile. New ones fly there from the player's hand.
    /// </summary>
    public sealed partial class PanTable
    {
        readonly List<Transform>[] _aside = new List<Transform>[PanState.Seats];
        readonly List<int>[] _asideIds = new List<int>[PanState.Seats];

        /// <summary>Spot of aside card i of the seat (seat frame: on the felt near the player's edge).</summary>
        Vector3 AsideSpot(int seat, int i, int n) =>
            SeatWorld(seat, new Vector3((i - (n - 1) * 0.5f) * (PanCardArt.W + 0.006f), PanTableModel.SurfaceY + 0.0012f, PanTableModel.StoolR - PanTableModel.FeltR + 0.17f));

        Quaternion AsideRot(int seat) => transform.rotation * SeatRot(seat) * Quaternion.Euler(90f, 180f, 0f);

        void ApplyAside(bool animate)
        {
            var s = State;
            for (int seat = 0; seat < PanState.Seats; seat++)
            {
                _aside[seat] ??= new List<Transform>();
                _asideIds[seat] ??= new List<int>();
                var objs = _aside[seat];
                var ids = _asideIds[seat];
                int n = s.AsideCount(seat);
                bool same = n == ids.Count;
                for (int i = 0; same && i < n; i++) same = ids[i] == s.AsideCard(seat, i);
                if (same) continue;
                int had = ids.Count;
                bool grow = animate && n > had;
                foreach (var t in objs) if (t != null) Destroy(t.gameObject);
                objs.Clear();
                ids.Clear();
                for (int i = 0; i < n; i++)
                {
                    int card = s.AsideCard(seat, i);
                    var t = Model.Card(card, Model.Cards);
                    Vector3 to = AsideSpot(seat, i, n);
                    Quaternion rot = AsideRot(seat);
                    objs.Add(t);
                    ids.Add(card);
                    if (grow && i >= had)
                    {
                        t.position = HoldPoint(seat) + Vector3.up * 0.04f;
                        t.rotation = transform.rotation * SeatRot(seat) * Quaternion.Euler(20f, 0f, 0f);
                        FlyTo(t, to, rot, 0.36f, 0.25f + (i - had) * 0.1f, 0.1f, () => PanSounds.Slap(this));
                    }
                    else t.SetPositionAndRotation(to, rot);
                }
            }
        }
    }
}
