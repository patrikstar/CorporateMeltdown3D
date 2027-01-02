using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The NPC's falling pose: quickly backwards with a bounce, lies and trembles slightly, then gets up with a
    /// small overshoot forward. A pure function of time, it stores nothing.
    /// </summary>
    public static class StunPose
    {
        public static void Apply(Transform visual, float t, float total, float fallDuration, float getUpDuration, float lieAngle)
        {
            float getUpStart = total - getUpDuration;

            float angle;
            float hop = 0f;
            float wobble = 0f;

            if (t < fallDuration)
            {
                float k = t / fallDuration;
                angle = -lieAngle * k * k;
                hop = Mathf.Sin(k * Mathf.PI) * 0.5f;
            }
            else if (t < getUpStart)
            {
                angle = -lieAngle;
                wobble = Mathf.Sin(t * 14f) * 2f * Mathf.Clamp01(getUpStart - t);
            }
            else
            {
                float k = Mathf.Clamp01((t - getUpStart) / getUpDuration);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float e = 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
                angle = -lieAngle * (1f - e);
            }

            float lift = 0.15f * Mathf.Sin(Mathf.Abs(angle) * Mathf.Deg2Rad);
            visual.localRotation = Quaternion.Euler(angle, 0f, wobble);
            visual.localPosition = new Vector3(0f, hop + lift, 0f);
        }
    }
}
