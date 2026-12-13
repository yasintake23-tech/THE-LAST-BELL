using UnityEngine;

namespace TheLastBell.Interaction
{
    internal static class SecurityTerminalAudio
    {
        public enum Cue { Blue, Yellow, Red, Green, Select, Confirm, Reject, Round, Complete, Connect, Scan }
        private static readonly AudioClip[] Clips = new AudioClip[11];
        private static readonly float[][] Voicings =
        {
            new[] {220f, 329.63f}, new[] {261.63f, 392f}, new[] {293.66f, 440f}, new[] {329.63f, 493.88f},
            new[] {196f}, new[] {329.63f, 440f}, new[] {146.83f, 155.56f},
            new[] {261.63f, 329.63f, 392f}, new[] {220f, 329.63f, 440f, 523.25f},
            new[] {164.81f, 246.94f, 329.63f}, new[] {130.81f, 196f, 261.63f},
        };

        public static void Play(AudioSource emitter, Cue cue, float volume = 0.65f)
        {
            if (emitter == null || !emitter.isActiveAndEnabled) return;
            int index = (int)cue;
            if (Clips[index] == null) Clips[index] = Create(cue, Voicings[index]);
            emitter.PlayOneShot(Clips[index], volume);
        }

        private static AudioClip Create(Cue cue, float[] notes)
        {
            const int sampleRate = 24000;
            bool slow = cue == Cue.Round || cue == Cue.Complete || cue == Cue.Connect;
            float spacing = slow ? 0.072f : 0.014f;
            float duration = (slow ? 0.44f : 0.24f) + spacing * notes.Length;
            var samples = new float[Mathf.CeilToInt(duration * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / sampleRate;
                float amplitude = 0f;
                for (int note = 0; note < notes.Length; note++)
                {
                    float age = time - note * spacing;
                    if (age <= 0f) continue;
                    float phase = 2f * Mathf.PI * notes[note] * age;
                    float envelope = Mathf.Min(1f, age * 110f) * Mathf.Exp(-age * (slow ? 7f : 13f));
                    amplitude += envelope * (Mathf.Sin(phase) + 0.20f * Mathf.Sin(phase * 2f) + 0.08f * Mathf.Sin(phase * 3f));
                }
                samples[i] = amplitude / notes.Length * 0.45f * Mathf.SmoothStep(0f, 1f, (duration - time) / 0.07f);
            }
            var clip = AudioClip.Create("Terminal_" + cue, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
