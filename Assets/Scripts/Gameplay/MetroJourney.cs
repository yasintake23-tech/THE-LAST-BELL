using System;
using System.Collections;
using TheLastBell.Cinematics;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Gameplay
{
    [DefaultExecutionOrder(-80)]
    public sealed class MetroJourney : MonoBehaviour
    {
        [SerializeField] private Transform train, passengerCar, incidentWindow, frontStep;
        [SerializeField] private GameObject boardingGate;
        [SerializeField] private Transform handLeft, handRight;
        [SerializeField] private MetroMechanism[] leaves;
        [SerializeField] private Light[] interiorLamps;
        [SerializeField] private GameObject[] retireAfterDeparture;
        [SerializeField] private MetroTunnel tunnel;
        [SerializeField] private TifasCrawl tifas;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource carriageSpeaker, railAudio;
        [SerializeField] private AudioClip engine, railFriction, impact, fall;
        private FirstPersonController driver;
        private InteractionFocus focus;
        private CameraModeController view;
        private FlashlightController flashlight;
        private MetroDialogue narration;
        private ProtagonistAnimationController rig;
        private GameObject blackout;
        private Vector3 origin, stepExtended;
        private bool stepBound;
        private float position, speed, elapsed;
        private bool running, retired;
        public AudioSource CarriageSpeaker => carriageSpeaker;
        public float Elapsed => elapsed;
        public int ActiveTunnelSegments => tunnel != null ? tunnel.ActiveSegments : 0;
        public int TunnelCapacity => tunnel != null ? tunnel.Capacity : 0;

        public void Configure(Transform root, Transform car, Transform window, Transform grabLeft, Transform grabRight,
            Transform step, GameObject gate, MetroMechanism[] doorLeaves, Light[] lamps, GameObject[] retirement, MetroTunnel tracks,
            TifasCrawl mascot, ParticleSystem sparkEmitter, AudioSource pa, AudioSource railway,
            AudioClip motor, AudioClip scraping, AudioClip impactClip, AudioClip collapse)
        {
            train = root; passengerCar = car; incidentWindow = window; handLeft = grabLeft; handRight = grabRight;
            frontStep = step; boardingGate = gate; leaves = doorLeaves; interiorLamps = lamps; retireAfterDeparture = retirement;
            tunnel = tracks; tifas = mascot; sparks = sparkEmitter; carriageSpeaker = pa; railAudio = railway;
            engine = motor; railFriction = scraping; impact = impactClip; fall = collapse;
        }

        [SerializeField] private ForgottenTransit previousTransit;
        [SerializeField] private GameObject[] previousArea;
        private bool[] previousActive;

        public void ConfigurePreviousArea(ForgottenTransit transit, GameObject[] area)
        { previousTransit = transit; previousArea = area; }

        private void RetirePreviousArea()
        {
            if (previousActive != null || previousArea == null) return;
            previousActive = new bool[previousArea.Length];
            for (int n=0;n<previousArea.Length;n++)
            {
                var obj = previousArea[n];
                if (obj == null) continue;
                previousActive[n] = obj.activeSelf;
                obj.SetActive(false);
            }
        }

        public void RestorePreviousArea()
        {
            if (previousActive != null && previousArea != null)
                for (int n=0;n<previousArea.Length;n++)
                    if (previousArea[n] != null) previousArea[n].SetActive(previousActive[n]);
            previousActive = null;
            if (previousTransit != null) previousTransit.RestoreMetroAccess();
        }

        public void PrepareStationTunnel() => tunnel.ResetPool();

        public bool ContainsPassenger(Vector3 world)
        {
            Vector3 local = passengerCar.InverseTransformPoint(world);
            return Mathf.Abs(local.x) < .94f && Mathf.Abs(local.z) < 8.2f && local.y > .9f && local.y < 1.7f;
        }

        public IEnumerator OpenDoors()
        {
            foreach (Light lamp in interiorLamps) lamp.enabled = true;
            foreach (MetroMechanism leaf in leaves) leaf.Set(0f);
            if (!stepBound)
            {
                stepExtended = frontStep.localPosition;
                stepBound = true;
            }
            frontStep.localPosition = stepExtended + Vector3.right * .27f;
            frontStep.gameObject.SetActive(true);
            yield return MoveDoors(0f, 1f);
            yield return MoveStep(1f, 0f);
            boardingGate.SetActive(false);
        }

        public IEnumerator Ride(Transform actor, MetroDialogue dialogue, bool preview, Action departed, Action incident, Action ended)
        {
            Vector3 p = passengerCar.InverseTransformPoint(actor.position);
            if (Mathf.Abs(p.x) > 1.10f) yield break;
            driver = actor.GetComponent<FirstPersonController>();
            narration = dialogue;
            view = actor.GetComponent<CameraModeController>();
            rig = actor.GetComponentInChildren<ProtagonistAnimationController>();
            focus = InteractionFocus.Begin(actor.gameObject, null, this, steerGaze: false);
            // InteractionFocus needs a persistent subject until the door safety lock releases.
            if (focus != null) focus.Follow(incidentWindow);
            yield return MoveDoors(1f, 0f);
            yield return MoveStep(0f, 1f);
            frontStep.gameObject.SetActive(false);
            boardingGate.SetActive(true);
            if (previousTransit != null) yield return previousTransit.SealForMetro();
            RetirePreviousArea();
            focus?.End();
            focus = null;
            origin = train.position;
            speed = position = elapsed = 0f;
            tunnel.ResetPool();
            railAudio.clip = engine;
            railAudio.loop = true;
            if (engine != null) railAudio.Play();
            running = true;
            departed();
            if (preview)
            {
                while (elapsed < 3f) yield return null;
                elapsed = 34f;
            }
            else
            {
                while (elapsed < 15f) yield return null;
                yield return dialogue.Play("Journey", actor, carriageSpeaker);
            }
            while (elapsed < 25f) yield return null;
            Sound(railFriction, .28f);
            while (elapsed < 35f) yield return null;
            Sound(railFriction, .76f);
            Coroutine exchange = StartCoroutine(dialogue.Play("Scrape", actor, carriageSpeaker));
            while (elapsed < 40f) yield return null;
            incident();
            yield return Reveal(actor);
            yield return exchange;
            ended();
        }

        private void Update()
        {
            if (!running || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            speed = Mathf.MoveTowards(speed, 8.4f, 1.3f * dt);
            if (elapsed < 49f)
                railAudio.volume = Mathf.MoveTowards(railAudio.volume,
                    narration != null && narration.IsPlaying ? .25f : .57f, .87f * dt);
            position += speed * dt;
            Vector3 previous = train.position;
            train.position = origin + train.forward * position;
            Physics.SyncTransforms();
            if (driver != null) driver.ApplyMetroPlatformDelta(train.position - previous);
            tunnel.Follow(train);
            view?.SetFreightVibration(elapsed < 40f ? .14f : .58f);
            if (!retired && position >= 149f)
            {
                retired = true;
                foreach (GameObject obj in retireAfterDeparture) obj.SetActive(false);
            }
        }

        private IEnumerator MoveStep(float from, float to)
        {
            if (!stepBound)
            {
                stepExtended = frontStep.localPosition;
                stepBound = true;
            }
            for (float elapsedStep = 0f; elapsedStep < .38f; elapsedStep += Time.deltaTime)
            {
                float f = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, elapsedStep / .38f));
                frontStep.localPosition = stepExtended + Vector3.right * (.27f * f);
                yield return null;
            }
            frontStep.localPosition = stepExtended + Vector3.right * (.27f * to);
        }

        private IEnumerator MoveDoors(float from, float to)
        {
            Sound(railFriction, .35f);
            for (float t = 0f; t < 1.48f; t += Time.deltaTime)
            {
                float step = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 1.48f));
                foreach (MetroMechanism leaf in leaves) leaf.Set(step);
                yield return null;
            }
            foreach (MetroMechanism leaf in leaves) leaf.Set(to);
        }

        private IEnumerator Reveal(Transform actor)
        {
            focus = InteractionFocus.Begin(actor.gameObject, incidentWindow, this);
            if (focus == null) focus = actor.GetComponent<InteractionFocus>();
            var anim = actor.GetComponentInChildren<ProtagonistAnimationController>();
            flashlight = actor.GetComponentInChildren<FlashlightController>();
            var camera = Camera.main;
            Vector3 eye = passengerCar.InverseTransformPoint(camera != null ? camera.transform.position : actor.position + Vector3.up * 1.6f);
            Quaternion q = camera != null ? camera.transform.rotation : actor.rotation;
            Vector3 floorEye = new(Mathf.Clamp(eye.x, -.72f, .72f), 1.35f, Mathf.Clamp(eye.z, -7f, 7f));
            Sound(impact, .83f);
            sparks?.Play();
            anim?.TriggerStumble(.46f);
            for (int i = 1; i < interiorLamps.Length; i += 3) interiorLamps[i].enabled = false;
            yield return EyeMove(eye, eye + new Vector3(.035f,-.048f,0f), q, q * Quaternion.Euler(1f,0,-6f), .18f);
            for (int i = 1; i < interiorLamps.Length; i += 3) interiorLamps[i].enabled = true;
            yield return new WaitForSeconds(.16f);
            // Body and camera share one fall duration; the old 1.18 s fall with a 0.78 s
            // camera drop made the player land after the view had already settled.
            anim?.TriggerFall(.78f);
            yield return EyeMove(eye, floorEye, q, q * Quaternion.Euler(18f, 0f, -10f), .78f);
            Sound(fall, .66f);
            yield return new WaitForSeconds(.37f);
            anim?.TriggerGetUp(1.44f);
            Vector3 rise = Vector3.Lerp(floorEye, eye, .62f);
            // Keep the camera with the body for the whole get-up instead of arriving early.
            yield return EyeMove(floorEye, rise, q * Quaternion.Euler(18f, 0f, -10f), q, 1.44f);
            Sound(impact, .92f);
            Sound(railFriction, .82f);
            sparks?.Play();
            for (int i = 0; i < interiorLamps.Length; i++) if (i % 3 != 0) interiorLamps[i].enabled = false;
            anim?.TriggerFall(.92f);
            Quaternion look = Quaternion.LookRotation(incidentWindow.position - passengerCar.TransformPoint(floorEye), Vector3.up);
            yield return EyeMove(rise, floorEye, q, look, .94f);
            for (float t = 0f; t < .85f; t += Time.deltaTime)
            {
                view?.SetFinaleEyePose(passengerCar.TransformPoint(floorEye), look);
                yield return null;
            }
            tifas.gameObject.SetActive(true);
            for (float t = 0f; t < 4.4f; t += Time.deltaTime)
            {
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - .61f) / 2.9f));
                Vector3 sill = incidentWindow.position;
                Vector3 basePoint = sill - incidentWindow.forward * .78f - Vector3.up * 2.35f;
                Vector3 palmDrop = Vector3.down * (1f - Mathf.SmoothStep(0f, 1f, t / .71f)) * .56f;
                tifas.Perform(basePoint, incidentWindow.forward, lift * 1.56f, 1.5f, -6f, 0f,
                    Mathf.Lerp(5f, 16f, lift), handLeft.position + palmDrop, handRight.position + palmDrop,
                    Mathf.SmoothStep(0f, 1f, t / .71f), true, true);
                Vector3 eyeWorld = passengerCar.TransformPoint(floorEye);
                if (lift > .30f && flashlight != null && flashlight.IsOn)
                    flashlight.AimForSequence(tifas.Face, Vector3.zero, Vector3.zero);
                view?.SetFinaleEyePose(eyeWorld, Quaternion.Slerp(look,
                    Quaternion.LookRotation(tifas.Face.position - eyeWorld, Vector3.up), lift * .72f));
                yield return null;
            }
            yield return Fade();
        }

        private IEnumerator EyeMove(Vector3 from, Vector3 to, Quaternion fromLook, Quaternion toLook, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float f = Mathf.SmoothStep(0f, 1f, t / duration);
                float jolt = 1f - f;
                Vector3 displacement = new(Mathf.Sin(t * 39f) * .016f * jolt, Mathf.Cos(t * 43f) * .009f * jolt, 0f);
                view?.SetFinaleEyePose(passengerCar.TransformPoint(Vector3.Lerp(from, to, f) + displacement),
                    Quaternion.Slerp(fromLook, toLook, f));
                yield return null;
            }
        }

        private IEnumerator Fade()
        {
            blackout = new GameObject("Metro_End_Blackout", typeof(Canvas), typeof(CanvasGroup));
            blackout.transform.SetParent(transform, false);
            var canvas = blackout.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2900;
            var group = blackout.GetComponent<CanvasGroup>();
            var image = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            image.transform.SetParent(blackout.transform, false);
            var rt = (RectTransform)image.transform;
            rt.anchorMax = Vector2.one;
            rt.offsetMax = rt.offsetMin = Vector2.zero;
            image.GetComponent<Image>().color = Color.black;
            for (float t = 0f; t < 2.3f; t += Time.deltaTime)
            {
                group.alpha = Mathf.SmoothStep(0f, 1f, t / 2.3f);
                railAudio.volume = Mathf.Lerp(.65f, 0f, group.alpha);
                yield return null;
            }
            group.alpha = 1f;
            railAudio.Stop();
            flashlight?.ClearSequenceAim();
            running = false;
        }

        private void Sound(AudioClip clip, float gain) { if (clip != null) railAudio.PlayOneShot(clip, gain); }

        public void ResetJourney()
        {
            StopAllCoroutines();
            OnDisable();
            if (position > 0f) train.position = origin;
            position = 0f;
            if (retired) foreach (GameObject obj in retireAfterDeparture) obj.SetActive(true);
            RestorePreviousArea();
            retired = false;
            foreach (var leaf in leaves) leaf.Set(0f);
            foreach (var lamp in interiorLamps) lamp.enabled = false;
            boardingGate.SetActive(true);
            tifas.gameObject.SetActive(false);
            tunnel.ResetPool();
        }

        private void OnDisable()
        {
            running = false;
            // Drop any forced fall/get-up pose so the actor can never come back prone.
            rig?.ResetAnimationState();
            focus?.End();
            focus = null;
            view?.ClearFinaleEyePose();
            view?.SetFreightVibration(0f);
            flashlight?.ClearSequenceAim();
            if (railAudio != null) railAudio.Stop();
            if (blackout != null) Destroy(blackout);
        }
    }
}
