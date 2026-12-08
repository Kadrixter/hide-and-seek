using System.Collections;
using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testklocek (NetSession.KlocekTests.cs): Klocek 2.0 in motion and with cut-off limbs on the studio floor, then
    /// the host's own body in the lobby (console command, first-person arms, third person, sofa).
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator KlocekPoses(string dir)
        {
            var names = new List<string>();
            var bodies = new List<BlockyCharacter>();
            BlockyCharacter Add(string name, int skin, DemoMotionMode mode = DemoMotionMode.Idle)
            {
                // A diagonal line: nobody stands between a body and the cameras in front of it / at its side.
                var c = TkBody(new Vector3(-14f + bodies.Count * 2.3f, 0f, bodies.Count * 2.3f), 180f, skin, CharacterModels.Klocek, name, mode);
                names.Add(name);
                bodies.Add(c);
                return c;
            }

            ShoulderLamp.Attach(Add("idle_lamp", 0));
            Add("walk", 1, DemoMotionMode.Walk);
            Add("run", 2, DemoMotionMode.Run);
            Add("crouch", 3, DemoMotionMode.CrouchIdle);
            Add("crouchwalk", 4, DemoMotionMode.CrouchWalk);
            var crawl = Add("crawl", 0, DemoMotionMode.Walk);
            var knife = Add("knife", 2);
            var glock = Add("glock", 3);
            var saw = Add("chainsaw", 4);
            var wave = Add("wave", 0);
            var dance = Add("dance", 1);
            var clap = Add("clap", 2);
            var stab = Add("stab", 3);
            yield return null;
            crawl.Actions.SetProneAmount(1f);
            knife.Actions.SetHeldItem(HeldItem.Knife);
            glock.Actions.SetHeldItem(HeldItem.Glock);
            saw.Actions.SetHeldItem(HeldItem.Chainsaw);
            stab.Actions.SetHeldItem(HeldItem.Knife);
            wave.Actions.PlayEmote(EmoteId.Wave);
            dance.Actions.PlayEmote(EmoteId.DanceDisco);
            clap.Actions.PlayEmote(EmoteId.Clap);
            yield return new WaitForSeconds(1.6f);
            stab.Actions.PlayKnifeAttack();

            for (int pass = 0; pass < 2; pass++)
            {
                yield return new WaitForSeconds(pass == 0 ? 0.45f : 0.37f);
                for (int i = 0; i < bodies.Count; i++)
                {
                    Transform t = bodies[i].transform;
                    Vector3 at = t.position + Vector3.up * (names[i] == "crawl" ? 0.3f : 0.85f);
                    TkShot(dir, $"pose_{names[i]}_{pass}_34", at + t.forward * 2.3f + t.right * 1.3f + Vector3.up * 0.45f, at, 40f);
                    TkShot(dir, $"pose_{names[i]}_{pass}_side", at + t.right * 2.9f + Vector3.up * 0.15f, at, 36f);
                    if (pass == 0) TkShot(dir, $"pose_{names[i]}_{pass}_back", at - t.forward * 2.3f - t.right * 1.3f + Vector3.up * 0.6f, at, 40f);
                }
            }
            TkClear();
        }

        private IEnumerator KlocekGore(string dir)
        {
            var a = TkBody(new Vector3(1.4f, 0f, 0f), 180f, 3, CharacterModels.Klocek, "BezNogi");
            var b = TkBody(new Vector3(0f, 0f, 0f), 180f, 4, CharacterModels.Klocek, "BezGlowy");
            var c = TkBody(new Vector3(-1.4f, 0f, 0f), 180f, 0, CharacterModels.Klocek, "Noga");
            yield return new WaitForSeconds(0.8f);
            foreach (int limb in new[] { Limb.LegR, Limb.ArmL })
            {
                a.Sever(limb, new Vector3(limb == Limb.LegR ? -0.6f : 0.8f, 1.2f, -1.4f));
                _tkBodies.Add(a.LastGib);
                LimbStumps.Create(a, limb, BloodFx.StumpMaterial);
            }
            b.Sever(Limb.Head, new Vector3(0.2f, 1.5f, -1.2f));
            _tkBodies.Add(b.LastGib);
            LimbStumps.Create(b, Limb.Head, BloodFx.StumpMaterial);
            // The leg as an item (dropped / carried): built blocky, then dressed like its owner.
            var leg = SeveredLegModel.Create(null, null, BloodFx.StumpMaterial, false);
            KlocekSkin.DressSeveredLeg(leg, c, false);
            leg.transform.SetPositionAndRotation(KlocekStage + new Vector3(-1.4f, 0.11f, -0.9f), Quaternion.Euler(90f, 70f, 0f));
            _tkBodies.Add(leg);
            int shaped = 0;
            foreach (var r in leg.GetComponentsInChildren<MeshFilter>())
                if (r.sharedMesh != null && r.sharedMesh.name.StartsWith("Klocek_")) shaped++;
            Debug.Log($"[KlocekTest] gore: gibs a={(a.LastGib != null)} b={(b.LastGib != null)} leg item klocek parts={shaped} severed a={a.SeveredMask} b={b.SeveredMask}");
            yield return new WaitForSeconds(2.5f);
            Vector3 mid = KlocekStage + new Vector3(0f, 0.8f, -0.4f);
            TkShot(dir, "gore_front", mid + new Vector3(0f, 0.7f, -5.6f), mid, 34f);
            TkShot(dir, "gore_34", mid + new Vector3(3.2f, 1.2f, -4.2f), mid, 34f);
            TkShot(dir, "gore_back", mid + new Vector3(-1.2f, 1.0f, 5.2f), mid, 34f);
            TkClear();
        }

        private IEnumerator KlocekOwnBody(string dir)
        {
            var me = NetPlayer.Local;
            me.TeleportLocal(new Vector3(3.0f, me.transform.position.y, -2.6f), 0f);
            yield return new WaitForSeconds(1f);
            UI.DevConsoleCommands.Execute("switchmodel 4");
            yield return new WaitForSeconds(1f);
            // Another body built for the same player (previews, puppets) must come out in the same look.
            var twinHolder = new GameObject("TkTwin");
            twinHolder.transform.position = KlocekStage;
            _tkBodies.Add(twinHolder);
            var twin = BlockyCharacterFactory.Create(twinHolder.transform, me.SkinVar.Value, me.Nick);
            Debug.Log($"[KlocekTest] own: ModelVar={me.ModelVar.Value} shown={CharacterModels.Of(me.Character)} " +
                      $"fppArms={(me.ViewModel is FirstPersonViewModel vm && vm.Klocek)} bodyBuiltForNick={CharacterModels.Of(twin)}");
            TkClear();

            // First person: the arms with an item (set every frame, the game keeps writing the real held item).
            foreach (var item in new[] { HeldItem.Knife, HeldItem.Glock, HeldItem.Chainsaw, HeldItem.Medkit })
            {
                for (float t = 0f; t < 1.3f; t += Time.deltaTime)
                {
                    me.ViewModel?.SetVisible(true);
                    me.ViewModel?.SetHeldItem(item);
                    yield return null;
                }
                Shot(dir, "own_fpp_" + item.ToString().ToLowerInvariant());
                yield return null;
                yield return null;
            }
            me.ViewModel?.SetHeldItem(HeldItem.None);

            // Third person, moved by the real motor.
            me.SetCinematicBody(true);
            yield return null;
            Around(dir, "own_idle", me, true);
            yield return Move(me, new MotorCommand { Move = new Vector2(0f, 1f), Run = true }, 0.8f);
            Around(dir, "own_run", me, false);
            me.Motor.CommandProvider = null;
            yield return Move(me, new MotorCommand { Crouch = true }, 1.2f);
            Around(dir, "own_crouch", me, true);
            me.Motor.CommandProvider = null;
            yield return new WaitForSeconds(0.8f);
            yield return Move(me, new MotorCommand { Prone = true }, 1.6f);
            yield return Move(me, new MotorCommand { Prone = true, Move = new Vector2(0f, 1f) }, 0.9f);
            Vector3 low = me.transform.position + Vector3.up * 0.3f;
            CamShot(dir, "own_crawl_side", low + me.transform.right * 2.4f + Vector3.up * 0.6f, low);
            CamShot(dir, "own_crawl_front", low + me.transform.forward * 2.2f + me.transform.right * 0.9f + Vector3.up * 0.8f, low);
            me.Motor.CommandProvider = null;
            yield return Move(me, new MotorCommand(), 1.5f);
            me.Motor.CommandProvider = null;
            me.SetCinematicBody(false);

            // The real sofa.
            LobbySeat sofa = null;
            foreach (var s in LobbySeat.All)
                if (sofa == null && !(s.transform.parent != null && s.transform.parent.name.StartsWith("Pouf"))) sofa = s;
            if (sofa != null)
            {
                NetPlayer.TestSitPose = 0;
                TestSitOn(me, sofa);
                yield return new WaitForSeconds(1.4f);
                me.SetCinematicBody(true);
                yield return null;
                var st = sofa.transform;
                Vector3 at = st.position + Vector3.up * 0.75f - st.forward * 0.05f;
                CamShot(dir, "own_sofa_side", st.position + st.right * 2.0f + st.forward * 1.1f + Vector3.up * 1.25f, at);
                CamShot(dir, "own_sofa_front", st.position + st.forward * 2.3f + st.right * 0.8f + Vector3.up * 1.3f, at);
                CamShot(dir, "own_sofa_side2", st.position - st.right * 2.2f + st.forward * 0.6f + Vector3.up * 0.9f, at);
                me.SetCinematicBody(false);
                TestStandUp(me, sofa);
                yield return new WaitForSeconds(0.8f);
            }
            UI.DevConsoleCommands.Execute("switchmodel 0");
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"[KlocekTest] own: back to blocky, shown={CharacterModels.Of(me.Character)} fppArms={(me.ViewModel is FirstPersonViewModel v2 && v2.Klocek)}");
        }
    }
}
