using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class MetroVentMotor : MonoBehaviour
    {
        [SerializeField] private Transform rotor;
        [SerializeField] private AudioSource ventilation;
        private float speed;
        private bool powered;

        public void Configure(Transform movingBlades, AudioSource sound)
        {
            rotor = movingBlades;
            ventilation = sound;
        }

        public void SetPowered(bool value)
        {
            powered = value;
            if (!value || !isActiveAndEnabled) return;
            if (!ventilation.isPlaying && ventilation.clip != null) ventilation.Play();
        }

        private void OnEnable() => SetPowered(powered);

        private void Update()
        {
            if (Time.timeScale <= 0f) { ventilation.Pause(); return; }
            if (powered) ventilation.UnPause();
            speed = Mathf.MoveTowards(speed, powered ? 430f : 0f, 260f * Time.deltaTime);
            if (speed > .01f) rotor.Rotate(Vector3.forward, speed * Time.deltaTime, Space.Self);
            ventilation.volume = speed / 430f * .24f;
            if (!powered && speed <= 0f && ventilation.isPlaying) ventilation.Stop();
        }
    }
}
