using System;
using UnityEngine;

namespace UnityUtils.Audio
{
    /// <summary>
    /// Stands behind the whole mix, on the <see cref="AudioListener"/>. When many sounds come at the same moment, their sum would be cut off and
    /// crackle. This bends the peaks instead, and leaves everything below <see cref="Free"/> as it is
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class Limiter : MonoBehaviour
    {
        /// <summary> Up to here nothing changes </summary>
        public const float Free = 0.75f;

        // Unity calls it from the audio thread
        private void OnAudioFilterRead(float[] data, int channels)
        {
            for (var i = 0; i < data.Length; i++)
            {
                if (data[i] > Free || data[i] < -Free) data[i] = Bend(data[i]);
            }
        }

        /// <summary> What becomes of one sample. The result is never beyond 1 or -1, no matter how many sounds are added up </summary>
        public static float Bend(float sample)
        {
            var over = Math.Abs(sample) - Free;
            if (over <= 0f) return sample;
            return Math.Sign(sample) * (Free + (1f - Free) * (float)Math.Tanh(over / (1f - Free)));
        }
    }
}
