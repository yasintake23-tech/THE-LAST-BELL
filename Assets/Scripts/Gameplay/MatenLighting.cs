using System;
using System.Collections;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class MatenLighting : MonoBehaviour
    {
        public const float Gain = 1.8f;

        [Serializable]
        public sealed class Circuit
        {
            public Light[] Lamps;
            public float[] Baseline;
            public Renderer[] Diffusers;
            public float DiffuserGain = 1f;
            public bool RequiresReceptionPower;
            public AudioSource Relay;
        }

        [SerializeField] private Circuit[] circuits;
        [SerializeField] private AudioClip relayClip;
        [SerializeField] private AudioClip lampClip;
        private Coroutine restoration;
        public bool IsRestored { get; private set; }
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock values;

        public void Configure(Circuit[] layout, AudioClip relay, AudioClip fluorescent)
        {
            circuits = layout;
            relayClip = relay;
            lampClip = fluorescent;
        }

        private void OnEnable() => Refresh();
        private void OnDisable() => restoration = null;

        public void Refresh()
        {
            if (restoration != null)
            {
                StopCoroutine(restoration);
                restoration = null;
            }
            if (circuits == null) return;
            bool powered = HattesProgress.Has(MatenActivation.Lighting);
            IsRestored = powered;
            bool receptionPowered = HattesProgress.Has(HattesProgress.Started);
            foreach (var circuit in circuits)
                if (receptionPowered || !circuit.RequiresReceptionPower) SetOutput(circuit, powered ? Gain : 1f);
        }

        public void StartRestoration()
        {
            if (restoration == null && isActiveAndEnabled && circuits?.Length > 0)
            {
                IsRestored = false;
                restoration = StartCoroutine(Restore());
            }
        }

        private IEnumerator Restore()
        {
            bool receptionPowered = HattesProgress.Has(HattesProgress.Started);
            foreach (var circuit in circuits)
            {
                if (circuit.RequiresReceptionPower && !receptionPowered) continue;
                if (circuit.Relay != null && circuit.Relay.isActiveAndEnabled)
                {
                    if (relayClip != null) circuit.Relay.PlayOneShot(relayClip, .74f);
                    if (lampClip != null) circuit.Relay.PlayOneShot(lampClip, .32f);
                    for (float t = 0f; t < .52f; t += Time.deltaTime)
                    {
                        SetOutput(circuit, Mathf.Lerp(1f, Gain, Mathf.SmoothStep(0f, 1f, t / .52f)));
                        yield return null;
                    }
                }
                SetOutput(circuit, Gain);
            }
            IsRestored = true;
            restoration = null;
        }

        private void SetOutput(Circuit circuit, float gain)
        {
            for (int i = 0; i < circuit.Lamps.Length; i++)
            {
                var lamp = circuit.Lamps[i];
                if (lamp == null) continue;
                lamp.intensity = circuit.Baseline[i] * gain;
            }
            foreach (var diffuser in circuit.Diffusers)
            {
                if (diffuser == null) continue;
                values ??= new MaterialPropertyBlock();
                diffuser.GetPropertyBlock(values);
                values.SetColor(Emission, diffuser.sharedMaterial.GetColor(Emission) * (gain * circuit.DiffuserGain));
                diffuser.SetPropertyBlock(values);
            }
        }
    }
}
