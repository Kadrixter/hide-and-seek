using HideAndSeek.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// First-person side of the lobby phone handset (same clock as <see cref="HandsetTimeline"/>): the right hand
    /// reaches out to the cradle on the view ray, takes the handset and lifts it up to the right edge of the view (the
    /// ear is outside the picture, the mouth cup still shows in the corner); hang up = the reverse. The game ends the
    /// coiled cord at <see cref="HandsetCordScreenWorld"/>.
    /// </summary>
    public partial class FirstPersonViewModel
    {
        bool vmHsHold, vmHsPut, vmHsInHand;
        float vmHsT = 99f;
        Vector3 vmHsCradlePos;
        Quaternion vmHsCradleRot = Quaternion.identity;
        Vector3 vmHsFrom, vmHsLast;
        bool vmHsHasLast;
        RotaryHandsetModel.Parts vmHs;

        const float VmHsScale = 1.25f;
        static readonly Vector3 VmHsRest = new Vector3(0.34f, -0.82f, 0.42f);

        /// <summary>Every frame from the game (local player): see <see cref="BlockyCharacterActions.SetHandset"/>.</summary>
        public void SetHandset(bool hold, Vector3 cradlePos, Quaternion cradleRot, bool canPose)
        {
            vmHsCradlePos = cradlePos;
            vmHsCradleRot = cradleRot;
            if (!canPose)
            {
                vmHsInHand = false;
                vmHsPut = false;
                vmHsHasLast = false;
                if (hold) vmHsT = 0f;
                vmHsHold = hold;
                return;
            }
            if (hold == vmHsHold) return;
            vmHsHold = hold;
            vmHsT = 0f;
            vmHsFrom = vmHsHasLast ? vmHsLast : VmHsRest;
            if (hold) return;
            vmHsPut = vmHsInHand && cam != null && new Vector2(cam.position.x - cradlePos.x, cam.position.z - cradlePos.z).magnitude <= HandsetTimeline.ReachAnimated;
            if (!vmHsPut) vmHsInHand = false;
        }

        /// <summary>True while the view-model handset is drawn in the hand.</summary>
        public bool HandsetVisible => vmHsInHand && vmHs != null && vmHs.Root.gameObject.activeInHierarchy;

        /// <summary>World point that the gameplay camera shows where the view-model handset's cord leaves it.</summary>
        public Vector3 HandsetCordScreenWorld
        {
            get
            {
                if (vmHs == null || cam == null) return Vector3.zero;
                Vector3 w = vmHs.Root.TransformPoint(RotaryHandsetModel.CordLocal);
                Vector3 d = cam.InverseTransformPoint(w);
                var gc = cam.GetComponent<Camera>();
                float fov = gc != null ? gc.fieldOfView : ViewModelFov;
                float k = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(ViewModelFov * 0.5f * Mathf.Deg2Rad);
                return cam.TransformPoint(new Vector3(d.x * k, d.y * k, d.z));
            }
        }

        /// <summary>Handset centre / rotation (rig space) held up at the right edge of the view, cups towards the head.</summary>
        static void VmHsHoldPose(out Vector3 centre, out Quaternion rot)
        {
            centre = new Vector3(0.36f, -0.14f, 0.2f);
            rot = Quaternion.LookRotation(new Vector3(-1f, 0.05f, -0.35f).normalized, new Vector3(0.15f, 1f, -0.55f).normalized);
        }

        bool HandsetHands(ref HeldItem show, out Vector3 rightT, out Quaternion propRot, ref float wantLeft)
        {
            rightT = default;
            propRot = Quaternion.identity;
            vmHsT += Time.deltaTime;
            bool active = vmHsHold || (vmHsPut && vmHsT < HandsetTimeline.Put);
            if (!active || rig == null)
            {
                vmHsInHand = false;
                vmHsHasLast = false;
                return false;
            }

            VmHsHoldPose(out Vector3 holdC, out Quaternion holdR);
            Vector3 holdHand = holdC + holdR * (RotaryHandsetModel.GripLocal * VmHsScale);
            Vector3 cradle = RigOnScreen(vmHsCradlePos + Vector3.up * 0.06f, 0.62f);
            Quaternion cradleR = Quaternion.Inverse(rig.rotation) * vmHsCradleRot;
            float t = vmHsT;
            float S(float a, float b) => HandsetTimeline.S(t, a, b);
            Quaternion hsR;
            if (vmHsHold)
            {
                if (t < HandsetTimeline.Grab)
                {
                    rightT = Vector3.Lerp(vmHsFrom, cradle, S(0.04f, HandsetTimeline.Grab));
                    hsR = cradleR;
                }
                else
                {
                    vmHsInHand = true;
                    float k = S(HandsetTimeline.Grab + 0.04f, HandsetTimeline.Take);
                    rightT = Vector3.Lerp(cradle, holdHand, k);
                    hsR = Quaternion.Slerp(cradleR, holdR, k);
                }
            }
            else
            {
                if (t < HandsetTimeline.Release)
                {
                    float k = S(0f, HandsetTimeline.Release - 0.04f);
                    rightT = Vector3.Lerp(vmHsFrom, cradle, k);
                    hsR = Quaternion.Slerp(holdR, cradleR, k);
                }
                else
                {
                    vmHsInHand = false;
                    rightT = Vector3.Lerp(cradle, VmHsRest, S(HandsetTimeline.Release + 0.05f, HandsetTimeline.Put));
                    hsR = cradleR;
                }
            }
            show = HeldItem.None;
            wantLeft = 0f;
            propRot = hsR;
            SolveArm(shR, elR, ShoulderR, rightT, new Vector3(1f, -0.9f, -0.4f));
            vmHsLast = rightT;
            vmHsHasLast = true;
            return true;
        }

        /// <summary>After the arms are solved: the view-model handset in the fist.</summary>
        void UpdateVmHandset()
        {
            bool on = vmHsInHand && visible;
            if (on && vmHs == null && socketR != null)
            {
                vmHs = RotaryHandsetModel.Create(socketR, Layer, ShadowCastingMode.Off);
                foreach (var r in vmHs.Renderers) r.lightProbeUsage = LightProbeUsage.BlendProbes;
            }
            if (vmHs == null) return;
            if (vmHs.Root.gameObject.activeSelf != on) vmHs.Root.gameObject.SetActive(on);
            if (!on) return;
            vmHs.Root.localRotation = Quaternion.identity;
            vmHs.Root.localPosition = -RotaryHandsetModel.GripLocal * VmHsScale;
            vmHs.Root.localScale = Vector3.one * VmHsScale;
        }
    }
}
