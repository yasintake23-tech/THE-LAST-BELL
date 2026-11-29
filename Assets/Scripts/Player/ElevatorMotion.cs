using UnityEngine;

namespace TheLastBell.Player
{
    public static class ElevatorMotion
    {
        public static float Envelope(float progress) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .12f, progress)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.90f, 1f, progress)));

        public static Vector3 Offset(float time, float progress, bool fault)
        {
            float envelope = Envelope(progress);
            float chatter = Mathf.Sin(time * 31f) * (.65f + .35f * Mathf.Sin(time * 4.7f));
            float lateral = Mathf.Sin(time * 11.3f) + .35f * Mathf.Sin(time * 21.8f);
            float load = Mathf.Sin(time * 15.1f) * .62f + chatter * .38f;
            float impulse = fault ? (Mathf.Exp(-Mathf.Pow((progress - .37f) * 17f, 2f)) +
                .78f * Mathf.Exp(-Mathf.Pow((progress - .76f) * 25f, 2f))) * Mathf.Sin(time * 47f) : 0f;
            float scale = fault ? .041f : .010f;
            return envelope * scale * new Vector3(lateral * .62f + impulse, load + impulse * .85f, lateral * .21f);
        }
    }
}
