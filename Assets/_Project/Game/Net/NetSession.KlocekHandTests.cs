using System.Collections;
using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testklocek (NetSession.KlocekTests.cs): the hand of Klocek 2.0 close up - empty and with the things it holds
    /// (knife, glock, chainsaw, medkit and the phone handset in the right hand, the lamp in the left), with the distance
    /// from the hand socket to the visible fist, next to the blocky character's hand; carrying somebody in the arms;
    /// the cut-off arm with its stump on both models.
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator KlocekHands(string dir)
        {
            var names = new List<string>();
            var bodies = new List<BlockyCharacter>();
            BlockyCharacter Add(string name, int model = CharacterModels.Klocek)
            {
                // A diagonal line running away to the side: nobody stands behind a hand seen from the front or from its side.
                var c = TkBody(new Vector3(-9f + bodies.Count * 2.3f, 0f, -bodies.Count * 2.3f), 180f, 1, model, "Dlon_" + name);
                names.Add(name);
                bodies.Add(c);
                return c;
            }

            Add("none");
            var knife = Add("knife");
            var glock = Add("glock");
            var saw = Add("chainsaw");
            var medkit = Add("medkit");
            var handset = Add("handset");
            var lamp = Add("lamp");
            Add("old_none", CharacterModels.Blocky);
            var oldKnife = Add("old_knife", CharacterModels.Blocky);
            yield return null;
            knife.Actions.SetHeldItem(HeldItem.Knife);
            oldKnife.Actions.SetHeldItem(HeldItem.Knife);
            glock.Actions.SetHeldItem(HeldItem.Glock);
            saw.Actions.SetHeldItem(HeldItem.Chainsaw);
            medkit.Actions.SetHeldItem(HeldItem.Medkit);
            // The lobby lamp carried in the left fist (taken out of / put back into its box).
            var lampModel = ShoulderLamp.Attach(lamp);
            if (lampModel != null) lampModel.SetCarry(lamp.ElbowLeft, 0f);
            // The phone handset: lifted off a cradle in front of the body, then held to the ear (the game calls this every frame).
            Transform ht = handset.transform;
            Vector3 cradle = ht.position + ht.forward * 0.45f + ht.right * 0.2f + Vector3.up * 0.95f;
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                handset.Actions.SetHandset(true, cradle, ht.rotation);
                yield return null;
            }

            for (int i = 0; i < bodies.Count; i++)
            {
                var c = bodies[i];
                Transform t = c.transform;
                bool left = names[i] == "lamp";
                float side = left ? -1f : 1f;
                Vector3 at = left ? c.ElbowLeft.TransformPoint(CharacterPose.HandLocal) + c.ArmShiftWorld(1) : c.Actions.RightHandWorld;
                TkShot(dir, "hand_" + names[i], at + t.forward * 0.85f + t.right * (0.4f * side) + Vector3.up * 0.22f, at, 30f);
                TkShot(dir, "hand_" + names[i] + "_side", at + t.right * (0.95f * side) + t.forward * 0.2f + Vector3.up * 0.1f, at, 30f);
                if (KlocekSkin.IsOn(c))
                    Debug.Log($"[KlocekTest] hand {names[i]}: socket off the visible fist {TkFistOff(c):0.0000} m, handset in hand={c.Actions.HandsetInHand}");
            }
            TkClear();

            yield return KlocekCarry(dir);
            yield return KlocekCutArm(dir);
        }

        /// <summary>Klocek 2.0 lifts another one off his feet and holds him in the arms (both arms forward under a body).</summary>
        private IEnumerator KlocekCarry(string dir)
        {
            var carrier = TkBody(Vector3.zero, 180f, 2, CharacterModels.Klocek, "Niesie");
            // Where a standing player is picked up from: beside the carrier's front, facing the carrier's right.
            Vector3 from = Quaternion.Euler(0f, 180f, 0f) * BodyCarryTimeline.StandRootLocal;
            var carried = TkBody(from, 270f, 3, CharacterModels.Klocek, "Niesiony");
            yield return new WaitForSeconds(0.5f);
            var state = new BodyCarryState { Phase = BodyCarryPhase.Lift, FromFloor = false, Conscious = true, EndStanding = true };
            carrier.Actions.BeginBodyCarry(carried.Actions, state);
            for (float t = 0f; t < BodyCarryTimeline.LiftStanding; t += Time.deltaTime)
            {
                state.Time += Time.deltaTime;
                yield return null;
            }
            state.Phase = BodyCarryPhase.Hold;
            state.Time = 0f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                state.Time += Time.deltaTime;
                yield return null;
            }
            Vector3 mid = KlocekStage + new Vector3(0f, 1.0f, -0.2f);
            TkShot(dir, "arms_carry_front", mid + new Vector3(0f, 0.3f, -3.6f), mid, 30f);
            TkShot(dir, "arms_carry_34", mid + new Vector3(-2.2f, 0.9f, -2.9f), mid, 30f);
            TkShot(dir, "arms_carry_side", mid + new Vector3(3.4f, 0.4f, -0.4f), mid, 30f);
            Debug.Log($"[KlocekTest] carry: carrying={carrier.Actions.IsCarryingBody} carried={carried.Actions.IsCarriedBody} phase={state.Phase}");
            carrier.Actions.EndBodyCarry();
            TkClear();
        }

        /// <summary>The right arm cut off on the blocky character and on Klocek 2.0: the stump on the torso and the arm on the floor.</summary>
        private IEnumerator KlocekCutArm(string dir)
        {
            var old = TkBody(new Vector3(-0.9f, 0f, 0f), 180f, 0, CharacterModels.Blocky, "CietyStary");
            var neu = TkBody(new Vector3(0.9f, 0f, 0f), 180f, 0, CharacterModels.Klocek, "CietyNowy");
            var pair = new[] { old, neu };
            yield return new WaitForSeconds(0.6f);
            foreach (var c in pair)
            {
                c.Sever(Limb.ArmR, new Vector3(-0.5f, 1.1f, -1.5f));
                _tkBodies.Add(c.LastGib);
                LimbStumps.Create(c, Limb.ArmR, BloodFx.StumpMaterial);
            }
            yield return new WaitForSeconds(3f);
            Vector3 mid = KlocekStage + new Vector3(-0.2f, 0.8f, -0.6f);
            TkShot(dir, "armcut_front", mid + new Vector3(0f, 0.7f, -5.4f), mid, 30f);
            foreach (var c in pair)
            {
                string tag = c == old ? "old" : "new";
                Transform t = c.transform;
                Vector3 stump = c.Torso.TransformPoint(new Vector3(0.21f, 0.54f, 0f));
                TkShot(dir, "armcut_stump_" + tag, stump + t.forward * 1.2f + t.right * 0.75f + Vector3.up * 0.25f, stump, 28f);
                var gib = c.LastGib;
                if (gib == null) continue;
                // The arm on the floor: mesh against its collider (centred = it lies on the floor, not above / in it).
                var col = gib.GetComponent<Collider>();
                var b = new Bounds(gib.transform.position, Vector3.zero);
                bool any = false;
                int parts = 0;
                foreach (var r in gib.GetComponentsInChildren<Renderer>())
                {
                    if (any) b.Encapsulate(r.bounds);
                    else b = r.bounds;
                    any = true;
                    parts++;
                }
                Vector3 at = b.center;
                TkShot(dir, "armcut_gib_" + tag, at + new Vector3(0.5f, 0.75f, -1.1f), at, 28f);
                Debug.Log($"[KlocekTest] cut arm {tag}: parts={parts} size={b.size:F3} lowest point {b.min.y - KlocekStage.y:0.000} m above the floor, " +
                          $"mesh centre off the collider centre {(col != null ? Vector3.Distance(b.center, col.bounds.center) : -1f):0.000} m");
            }
            TkClear();
        }
    }
}
