using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Local input at the lobby wardrobe: looking at it in reach = "E  szafa"; E asks the server to enter (after
    /// "Szafa działa z modelem Klocek - przełączyć?" for any other model). Taken by somebody else = "Szafa zajęta
    /// przez &lt;nick&gt;". The editor itself (<see cref="WardrobeEditor"/>) opens when the server lets the player in.
    /// </summary>
    public partial class LocalPlayerController
    {
        private float _wardrobeNextRequest;
        private bool _wardrobeBusyPrompt, _wardrobeFarPrompt;

        private bool TryWardrobePrompt(Vector3 eye, Vector3 fwd, out Vector3 pos, out string text, out float dist)
        {
            pos = default;
            text = null;
            dist = 0f;
            var mm = MatchManager.Instance;
            var w = LobbyWardrobe.Instance;
            if (mm == null || w == null || !mm.WardrobePhase || WardrobeEditor.IsOpen || _p.Motor.IsProne || mm.ForkHolder.Value == _p.NetworkObjectId) return false;
            if (mm.WardrobeUser.Value == _p.OwnerClientId) return false;
            Vector3 aim = w.AimPoint;
            dist = Vector3.Distance(eye, aim);
            if (dist > 2.6f || !InView(eye, fwd, aim, 40f, w.Root)) return false;
            Vector3 d = transform.position - w.StandWorld;
            var user = mm.WardrobeUserPlayer;
            _wardrobeBusyPrompt = mm.WardrobeUser.Value != MatchManager.NoWardrobeUser;
            _wardrobeFarPrompt = new Vector2(d.x, d.z).magnitude > LobbyWardrobe.UseRange;
            pos = aim + Vector3.up * 0.2f;
            text = _wardrobeBusyPrompt ? "Szafa zajęta przez " + (user != null ? user.Nick : "?")
                : _wardrobeFarPrompt ? "E  szafa (podejdź bliżej)"
                : "E  szafa - wygląd postaci";
            return true;
        }

        private void WardrobePromptE()
        {
            var mm = MatchManager.Instance;
            _ignoreEThisFrame = true;
            if (mm == null || Time.time < _wardrobeNextRequest) return;
            _wardrobeNextRequest = Time.time + 0.5f;
            if (_wardrobeBusyPrompt)
            {
                var u = mm.WardrobeUserPlayer;
                GameHud.Toast("Szafa zajęta przez " + (u != null ? u.Nick : "?"), 2.5f);
                return;
            }
            if (_wardrobeFarPrompt) return;
            string why = mm.WardrobeBlock(_p);
            if (why != null)
            {
                GameHud.Toast(why, 2f);
                return;
            }
            if (_p.ModelVar.Value != CharacterModels.Klocek)
            {
                UI.ConfirmDialog.Show("Szafa działa z modelem Klocek - przełączyć?",
                    "Ubrania, czapki i rysowana twarz są tylko dla nowego modelu (Klocek 2.0).",
                    "Przełącz", "Anuluj", () => _p.RequestWardrobeRpc(true));
                return;
            }
            _p.RequestWardrobeRpc(true);
        }
    }
}
