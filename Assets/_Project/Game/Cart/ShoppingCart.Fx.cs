using HideAndSeek.Audio;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Looks and sounds of a cart: it lies on the floor under its castors (pitch / roll from four ground probes, so it
    /// tips onto a ramp), the castor wheels spin with the distance rolled, the front castors swivel round to trail
    /// behind the way it goes (the rear pair is fixed), the old frame shivers a little while it rolls, a rattle loop
    /// follows the speed and a clank plays when it hits something.
    /// </summary>
    public partial class ShoppingCart
    {
        private Quaternion _tilt = Quaternion.identity;
        private readonly float[] _spin = new float[4];
        private readonly float[] _swivel = { 0f, 0f, 0f, 0f };
        private AudioSource _rattle;
        private float _shake;

        private void TickFx(float dt)
        {
            var yawRot = Quaternion.Euler(0f, Yaw, 0f);
            // Tilt from the floor under the four castors.
            float h0 = GroundAt(0, yawRot), h1 = GroundAt(1, yawRot), h2 = GroundAt(2, yawRot), h3 = GroundAt(3, yawRot);
            float front = (h0 + h1) * 0.5f, rear = (h2 + h3) * 0.5f, left = (h0 + h2) * 0.5f, right = (h1 + h3) * 0.5f;
            float len = CartModel.CastorPos[0].z - CartModel.CastorPos[2].z, wid = CartModel.CastorPos[3].x - CartModel.CastorPos[2].x;
            float pitch = -Mathf.Atan2(front - rear, len) * Mathf.Rad2Deg, roll = Mathf.Atan2(left - right, wid) * Mathf.Rad2Deg;
            var want = Quaternion.Euler(Mathf.Clamp(pitch, -20f, 20f), 0f, Mathf.Clamp(roll, -15f, 15f));
            _tilt = Quaternion.Slerp(_tilt, want, 1f - Mathf.Exp(-12f * dt));
            float mid = (front + rear) * 0.5f;
            float y = float.IsNaN(mid) ? Pos.y : Mathf.Lerp(Pos.y, mid, 0.5f);
            transform.SetPositionAndRotation(new Vector3(Pos.x, y, Pos.z), yawRot * _tilt);

            // Castors: spin by the distance rolled, the front pair trails behind the motion.
            Vector3 lv = Quaternion.Inverse(yawRot) * Velocity;
            float speed = Velocity.magnitude;
            for (int i = 0; i < 4; i++)
            {
                var sw = Parts.Swivel[i];
                var wh = Parts.Wheel[i];
                if (sw == null || wh == null) continue;
                float roll1;
                if (i < 2)
                {
                    if (speed > 0.08f)
                    {
                        float target = Mathf.Atan2(lv.x, lv.z) * Mathf.Rad2Deg;
                        _swivel[i] = Mathf.MoveTowardsAngle(_swivel[i], target, 720f * dt);
                    }
                    sw.localRotation = Quaternion.Euler(0f, _swivel[i], 0f);
                    float a = _swivel[i] * Mathf.Deg2Rad;
                    roll1 = lv.x * Mathf.Sin(a) + lv.z * Mathf.Cos(a);
                }
                else roll1 = lv.z;
                _spin[i] = Mathf.Repeat(_spin[i] + roll1 / CartModel.WheelR * Mathf.Rad2Deg * dt, 360f);
                wh.localRotation = Quaternion.Euler(_spin[i], 0f, 0f);
            }

            // The old frame shivers with the speed.
            _shake = Mathf.Lerp(_shake, Mathf.Clamp01(speed / 3f), 1f - Mathf.Exp(-8f * dt));
            if (Parts.Body != null)
            {
                float t = Time.time * 31f + Id * 7.3f;
                Parts.Body.localPosition = new Vector3(0f, _shake * 0.004f * (Mathf.PerlinNoise(t, 0.3f) - 0.5f), 0f);
                Parts.Body.localRotation = Quaternion.Euler(_shake * 0.8f * (Mathf.PerlinNoise(0.7f, t) - 0.5f), 0f, _shake * 0.9f * (Mathf.PerlinNoise(t, 2.1f) - 0.5f));
            }

            // Rattle loop: volume and pitch with the speed.
            if (_rattle == null && speed > 0.15f)
            {
                _rattle = gameObject.AddComponent<AudioSource>();
                _rattle.clip = CartSounds.Rattle;
                _rattle.loop = true;
                _rattle.spatialBlend = 1f;
                _rattle.rolloffMode = AudioRolloffMode.Linear;
                _rattle.minDistance = 1.5f;
                _rattle.maxDistance = 28f;
                _rattle.dopplerLevel = 0f;
                _rattle.volume = 0f;
                _rattle.time = Random.Range(0f, 1.5f);
                _rattle.Play();
            }
            if (_rattle != null)
            {
                float vol = Mathf.Clamp01(speed / 2.5f);
                _rattle.volume = Mathf.Lerp(_rattle.volume, vol * 0.55f * GameAudio.SfxVolume, 1f - Mathf.Exp(-10f * dt));
                _rattle.pitch = 0.8f + Mathf.Clamp01(speed / 6f) * 0.5f;
            }
        }

        private float GroundAt(int castor, Quaternion yawRot)
        {
            Vector3 c = CartModel.CastorPos[castor];
            Vector3 p = Pos + yawRot * new Vector3(c.x, 0f, c.z);
            return CartPhysics.Ground(p, Box, out float y, out _) && Mathf.Abs(y - Pos.y) < 0.5f ? y : Pos.y;
        }

        /// <summary>Everybody: the cart hit something at <paramref name="speed"/> m/s.</summary>
        public void Clank(float speed)
        {
            if (speed < 0.6f) return;
            GameAudio.PlayClipAt(CartSounds.Clank, transform.position + Vector3.up * 0.6f, Mathf.Clamp01(speed / 4f) * 0.9f, 30f);
        }
    }
}
