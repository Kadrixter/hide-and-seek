using System;
using System.Collections;
using HideAndSeek.Characters;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Player models (switchmodel: low poly human looks 1..3, Klocek 2.0 = 4). Log lines start with [ModelTest].
    ///  -testmodels dir (host, -tmplayers N = other copies to wait for): every look set through the console command
    ///      (switchmodel @a v), then the host's own body is shot from outside standing, walking, running, crouching
    ///      and in an emote, plus the own first-person view; at the end back to the blocky character.
    ///  -testmodelswatch dir (other copies): every 3 s a shot of the host from 3 m in front, with the look the copy sees.
    /// </summary>
    public partial class NetSession
    {
        private void StartModelTests(Func<string, bool> has)
        {
            if (has("-testmodels")) StartCoroutine(ModelTest());
            if (has("-testmodelswatch")) StartCoroutine(ModelWatch());
            if (has("-testklocek")) StartCoroutine(KlocekTest()); // NetSession.KlocekTests.cs
        }

        private IEnumerator ModelTest()
        {
            yield return WaitLobby();
            string dir = ArgOr("-testmodels", "");
            int.TryParse(ArgOr("-tmplayers", "0"), out int others);
            var me = NetPlayer.Local;
            float t0 = Time.time;
            while (NetPlayer.All.Count < others + 1 && Time.time - t0 < 60f) yield return null;
            yield return new WaitForSeconds(2f);
            me.TeleportLocal(new Vector3(3.0f, me.transform.position.y, -2.6f), 0f);
            yield return new WaitForSeconds(1f);
            Shot(dir, "fpp_blocky");
            for (int v = 1; v < CharacterModels.Count; v++)
            {
                UI.DevConsoleCommands.Execute($"switchmodel @a {v}");
                yield return new WaitForSeconds(1f);
                foreach (var p in NetPlayer.All)
                    Debug.Log($"[ModelTest] v{v}: {p.Nick} ModelVar={p.ModelVar.Value} applied={CharacterModels.Of(p.Character)}");
                Shot(dir, $"v{v}_fpp");
                me.SetCinematicBody(true);
                yield return null;
                Around(dir, $"v{v}_idle", me, true);
                yield return Move(me, new MotorCommand { Move = new Vector2(0f, 1f) }, 0.9f);
                Around(dir, $"v{v}_walk", me, false);
                yield return Move(me, new MotorCommand { Move = new Vector2(0f, 1f), Run = true }, 0.7f);
                Around(dir, $"v{v}_run", me, false);
                me.Motor.CommandProvider = null;
                yield return Move(me, new MotorCommand { Crouch = true }, 1.2f);
                Around(dir, $"v{v}_crouch", me, false);
                me.Motor.CommandProvider = null;
                yield return new WaitForSeconds(1.2f);
                bool ok = me.StartSoloEmote(EmoteId.DanceDisco);
                yield return new WaitForSeconds(1.6f);
                Around(dir, $"v{v}_dance", me, false);
                Debug.Log($"[ModelTest] v{v} emote started={ok}");
                me.StopEmote();
                yield return new WaitForSeconds(1.5f);
                me.SetCinematicBody(false);
                me.TeleportLocal(new Vector3(3.0f, me.transform.position.y, -2.6f), 0f);
                yield return new WaitForSeconds(0.8f);
            }
            UI.DevConsoleCommands.Execute("switchmodel @a 0");
            yield return new WaitForSeconds(1f);
            me.SetCinematicBody(true);
            yield return null;
            Around(dir, "v0_idle", me, true);
            me.SetCinematicBody(false);
            Debug.Log("[ModelTest] done");
        }

        private static IEnumerator Move(NetPlayer me, MotorCommand cmd, float time)
        {
            me.Motor.CommandProvider = () => cmd;
            yield return new WaitForSeconds(time);
        }

        /// <summary>Front / side (/ back) shots of a player from 2.6 m.</summary>
        private static void Around(string dir, string name, NetPlayer p, bool back)
        {
            Vector3 c = p.transform.position + Vector3.up * 0.9f;
            Vector3 f = p.transform.forward, r = p.transform.right;
            CamShot(dir, name + "_front", c + f * 2.6f + Vector3.up * 0.25f, c);
            CamShot(dir, name + "_side", c + r * 2.6f + f * 0.4f + Vector3.up * 0.2f, c);
            if (back) CamShot(dir, name + "_back", c - f * 2.4f + r * 0.9f + Vector3.up * 0.5f, c);
        }

        private IEnumerator ModelWatch()
        {
            yield return WaitLobby();
            string dir = ArgOr("-testmodelswatch", "");
            int k = 0;
            while (true)
            {
                yield return new WaitForSeconds(3f);
                NetPlayer host = null;
                foreach (var p in NetPlayer.All) if (p != null && p.IsOwnedByServer) host = p;
                if (host == null) continue;
                int seen = CharacterModels.Of(host.Character);
                Debug.Log($"[ModelTest] watch {k}: host ModelVar={host.ModelVar.Value} seen={seen} me={NetPlayer.Local?.ModelVar.Value}");
                Vector3 c = host.transform.position + Vector3.up * 0.9f;
                CamShot(dir, $"watch_{k:00}_v{seen}", c + host.transform.forward * 3f + Vector3.up * 0.3f, c);
                k++;
            }
        }
    }
}
