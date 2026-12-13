using System;
using System.Collections;
using TheLastBell.Cinematics;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Gameplay
{
    [DefaultExecutionOrder(-80)]
    public sealed partial class MetroJourney : MonoBehaviour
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
        [SerializeField] private AudioClip engine, railFriction, impact, fall, wakeConcern, wakeUp;
        private FirstPersonController driver;
        private InteractionFocus focus;
        private CameraModeController view;
        private FlashlightController flashlight;
        private MetroDialogue narration;
        private ProtagonistAnimationController rig;
        private GameObject blackout;
        private AudioSource wakeSpeaker;
        [SerializeField] private AudioClip doorTravel, tension, glassStrike;
        [SerializeField] private AudioSource carriageDoorAudio;
        [SerializeField] private AudioClip carriageDoorClose;

        public void ConfigureCarriageDoorAudio(AudioSource source, AudioClip close)
        {
            carriageDoorAudio = source;
            carriageDoorClose = close;
        }
        private AudioSource tensionSource;
        public void ConfigureExtraAudio(AudioClip door,AudioClip music,AudioClip strike)
        { doorTravel=door; tension=music; glassStrike=strike; }
        private AudioLowPassFilter wakeFilter;
        private Vector3 origin, stepExtended;
        private bool stepBound;
        private float position, speed, elapsed;
        private bool running, retired, ownCamera;
        private bool doorsOpen, doorsMoving;
        private bool backgrounded, wakePaused, rideAudioPaused;
        private Vector3 shotEye;
        private Quaternion shotLook;
        private ChapterDialogue wakeCaptions;
        private readonly SubtitleSegment[] wakeSubtitle = new SubtitleSegment[1];
        public AudioSource CarriageSpeaker => carriageSpeaker;
        public float Elapsed => elapsed;
        // Boarding must wait until the doors and threshold have finished opening. Without this
        // interlock a restore or a passenger already inside can start Depart during OpenDoors
        // and the two coroutines fight over the same leaves and step.
        public bool DoorsMoving => doorsMoving;
        public bool BoardingReady => doorsOpen && !doorsMoving && !running;
        public int ActiveTunnelSegments => tunnel != null ? tunnel.ActiveSegments : 0;
        public int TunnelCapacity => tunnel != null ? tunnel.Capacity : 0;

        public void Configure(Transform root, Transform car, Transform window, Transform grabLeft, Transform grabRight,
            Transform step, GameObject gate, MetroMechanism[] doorLeaves, Light[] lamps, GameObject[] retirement, MetroTunnel tracks,
            TifasCrawl mascot, ParticleSystem sparkEmitter, AudioSource pa, AudioSource railway,
            AudioClip motor, AudioClip scraping, AudioClip impactClip, AudioClip collapse, AudioClip concern, AudioClip wake)
        {
            train = root; passengerCar = car; incidentWindow = window; handLeft = grabLeft; handRight = grabRight;
            frontStep = step; boardingGate = gate; leaves = doorLeaves; interiorLamps = lamps; retireAfterDeparture = retirement;
            tunnel = tracks; tifas = mascot; sparks = sparkEmitter; carriageSpeaker = pa; railAudio = railway;
            engine = motor; railFriction = scraping; impact = impactClip; fall = collapse;
            wakeConcern = concern; wakeUp = wake;
        }

        [SerializeField] private ForgottenTransit previousTransit;
        [SerializeField] private GameObject[] previousArea;
        [SerializeField] private GameObject[] schoolOwners;
        private bool[] previousActive;
        private bool arrivalRetired;

        public void RetireAtStation()
        {
            if (arrivalRetired || DeveloperTestSession.Active || DeveloperTestSession.LabMode) return;
            arrivalRetired = true;
            var reception = previousTransit != null ? previousTransit.gameObject : null;
            if (reception != null)
            {
                // These directors share the hall transform with the active station
                // hierarchy. Their side effects must stop before their props are removed.
                var contact = reception.GetComponent<MatenFirstContact>();
                if (contact != null) Destroy(contact);
                var route = reception.GetComponent<ClassroomRoute>();
                if (route != null) Destroy(route);
                var lighting = reception.GetComponentInParent<MatenLighting>();
                if (lighting != null) Destroy(lighting);
                reception.GetComponentInParent<ChapterFinale>()?.RetireAfterStationArrival();
            }
            var obsolete = new System.Collections.Generic.List<GameObject>();
            if (previousArea != null) obsolete.AddRange(previousArea);
            if (schoolOwners != null) obsolete.AddRange(schoolOwners);
            SectorRetirement.ReleaseSet(obsolete.ToArray());
            ReleaseArrivalSpeech();
        }

        public void ConfigureSchoolOwners(GameObject[] owners) => schoolOwners = owners;

        public void ConfigurePreviousArea(ForgottenTransit transit, GameObject[] area)
        { previousTransit = transit; previousArea = area; }

        private void RetirePreviousArea()
        {
            if (previousActive != null || previousArea == null) return;
            previousActive = new bool[previousArea.Length];
            for (int n=0;n<previousArea.Length;n++)
            {
                var obj = previousArea[n];
                if (obj == null || obj.GetComponentInChildren<SectorRetirement>(true) != null) continue;
                previousActive[n] = obj.activeSelf;
                obj.SetActive(false);
            }
        }

        public void RestorePreviousArea()
        {
            if (arrivalRetired) return;
            RestorePriorSpeech();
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
            doorsMoving = true;
            doorsOpen = false;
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
            doorsMoving = false;
            doorsOpen = true;
        }

        public IEnumerator Ride(Transform actor, MetroDialogue dialogue, bool preview, Action departed, Action incident, Action ended)
        {
            Vector3 p = passengerCar.InverseTransformPoint(actor.position);
            if (Mathf.Abs(p.x) > 1.10f) yield break;
            // Never close the doors while the boarding sequence is still opening them.
            doorsOpen = false;
            doorsMoving = true;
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
            doorsMoving = false;
            if (previousTransit != null) yield return previousTransit.SealForMetro();
            RetirePreviousArea();
            focus?.End();
            focus = null;
            origin = train.position;
            speed = position = elapsed = 0f;
            tunnel.ResetPool();
            railAudio.clip = engine;
            railAudio.loop = true;
            railAudio.pitch = .91f;
            railAudio.spatialBlend = .32f;
            if (engine != null) railAudio.Play();
            running = true;
            departed();
            if (ContainsPassenger(actor.position)) ReleasePriorSpeech();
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
            yield return Fade();
            ended();
        }

        private void Update()
        {
            UpdateRideAudioPause();
            if (!running || backgrounded || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            speed = Mathf.MoveTowards(speed, 8.4f, 1.3f * dt);
            if (blackout == null)
                railAudio.volume = Mathf.MoveTowards(railAudio.volume,
                    narration != null && narration.IsPlaying ? .25f : .57f, .87f * dt);
            position += speed * dt;
            Vector3 previous = train.position;
            train.position = origin + train.forward * position;
            Physics.SyncTransforms();
            if (driver != null) driver.ApplyMetroPlatformDelta(train.position - previous);
            if (ownCamera) SetShotPose(shotEye,shotLook);
            tunnel.Follow(train);
            view?.SetFreightVibration(elapsed < 40f ? .14f : .58f);
            if (!retired && position >= 149f)
            {
                retired = true;
                if (DeveloperTestSession.Active || DeveloperTestSession.LabMode)
                {
                    foreach (GameObject obj in retireAfterDeparture)
                        if (obj != null) obj.SetActive(false);
                }
                else
                {
                    // Once the last carriage is deep in the tunnel, Journey/Scrape
                    // dialogue uses the on-board source. No station owner is needed.
                    SectorRetirement.ReleaseSet(retireAfterDeparture);
                }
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
            AudioClip motion = to < from && carriageDoorClose != null ? carriageDoorClose : doorTravel;
            if (motion != null)
            {
                AudioSource source = carriageDoorAudio != null ? carriageDoorAudio : railAudio;
                source.PlayOneShot(motion, .62f);
            }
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
            while (focus == null)
            {
                focus = InteractionFocus.Begin(actor.gameObject,incidentWindow,this);
                if (focus == null) yield return null;
            }
            // Keep ownership of the first-person view, but let this sequence track
            // the bogie instead of the generic interaction gaze chasing the window.
            focus.UseManualGaze();
            flashlight = actor.GetComponentInChildren<FlashlightController>();
            var camera = Camera.main;
            Vector3 eyeOffset = passengerCar.InverseTransformVector(
                (camera != null ? camera.transform.position : actor.position + Vector3.up * 1.6f) - actor.position);
            eyeOffset.x = Mathf.Clamp(eyeOffset.x,-.18f,.18f);
            eyeOffset.z = Mathf.Clamp(eyeOffset.z,-.18f,.18f);
            eyeOffset.y = Mathf.Clamp(eyeOffset.y,1.14f,1.67f);
            Quaternion startLook = Quaternion.Inverse(passengerCar.rotation) * (camera != null ? camera.transform.rotation : actor.rotation);
            Vector3 localWindow = passengerCar.InverseTransformPoint(incidentWindow.position);
            Vector3 bogie = new(2.89f,.26f,localWindow.z+.34f);
            Vector3 current = passengerCar.InverseTransformPoint(actor.position);
            Vector3 aisle = new(0f,current.y,localWindow.z-.12f);
            Vector3 windowStand = new(.69f,current.y,aisle.z);

            Sound(railFriction,.72f);
            sparks?.Play();
            var entry = new Vector3(0f,current.y,current.z);
            yield return WalkShot(actor,entry,eyeOffset,bogie,startLook,1.65f);
            yield return WalkShot(actor,aisle,eyeOffset,bogie,CurrentCarriageView(actor),12f);
            yield return WalkShot(actor,windowStand,eyeOffset,bogie,CurrentCarriageView(actor),2.1f);

            driver?.SetScriptedGazeOverride(false,0f,0f);
            Vector3 standingEye = passengerCar.InverseTransformPoint(Camera.main != null ? Camera.main.transform.position :
                actor.position+Vector3.up*eyeOffset.y);
            Vector3 leaningEye = new(Mathf.Min(.94f, standingEye.x+.19f),standingEye.y-.18f,standingEye.z);
            Quaternion down = LookAtLocal(leaningEye,bogie);
            Quaternion actualLook=CurrentCarriageView(actor);
            yield return EyeMove(standingEye,leaningEye,actualLook,down,.85f);
            sparks?.Play();
            yield return HoldEye(leaningEye,down,.62f);

            tifas.gameObject.SetActive(true);
            Vector3 facePoint = new(localWindow.x+.38f,leaningEye.y-.12f,localWindow.z);
            Quaternion faceLook = LookAtLocal(leaningEye,facePoint);
            rig?.TriggerStartle(.95f);
            rig?.SetFearLevel(.85f);
            BeginWindow();
            Vector3 retreatStart=passengerCar.InverseTransformPoint(actor.position);
            Vector3 lastEye=leaningEye;
            Quaternion lastLook=down;
            bool reacted=false;
            if (tension != null)
            {
                if (tensionSource == null)
                {
                    tensionSource=gameObject.AddComponent<AudioSource>();
                    tensionSource.playOnAwake=false;
                    tensionSource.spatialBlend=0f;
                    tensionSource.outputAudioMixerGroup=railAudio.outputAudioMixerGroup;
                }
                tensionSource.clip=tension;
                tensionSource.volume=.32f;
                tensionSource.Play();
            }
            while (nextBlow < blows.Length)
            {
                float impulse=StepWindow();
                float t=windowTime;
                float retreat=Mathf.SmoothStep(0f,1f,(t-.70f)/1.65f)*.30f;
                for (int i=0;i<nextBlow;i++)
                    retreat+=.044f*blows[i].force*Mathf.SmoothStep(0f,1f,(t-blows[i].time)/.29f);
                Vector3 before=passengerCar.InverseTransformPoint(actor.position);
                float desiredX=retreatStart.x-retreat;
                if (driver!=null && Time.deltaTime>0f)
                    driver.MoveForInteraction(passengerCar.TransformVector(new Vector3(desiredX-before.x,0f,0f)),Time.deltaTime);
                float actualRetreat=passengerCar.InverseTransformPoint(actor.position).x-retreatStart.x;
                lastEye=leaningEye+Vector3.right*actualRetreat+Vector3.up*(retreat*.12f);
                Vector3 aim=tifas.Face!=null ? passengerCar.InverseTransformPoint(tifas.Face.position) : facePoint;
                faceLook=LookAtLocal(lastEye,aim);
                lastLook=Quaternion.Slerp(lastLook,Quaternion.Slerp(down,faceLook,Mathf.SmoothStep(0f,1f,t/1.6f)),
                    1f-Mathf.Exp(-6f*Time.deltaTime));
                SetShotPose(lastEye,lastLook*Quaternion.Euler(-1.7f*impulse,0f,impulse*((nextBlow&1)==0 ? 1.35f : -1.35f)));
                if (!reacted && t>1.65f) { reacted=true; narration?.PlayIncidentReaction(); }
                if (t > .6f && flashlight != null && flashlight.IsOn)
                    flashlight.AimForSequence(tifas.Face,Vector3.zero,Vector3.zero);
                yield return null;
            }
            for (int i = 1; i < interiorLamps.Length; i += 2) interiorLamps[i].enabled = false;
            var floorEye = new Vector3(-.45f,passengerCar.InverseTransformPoint(actor.position).y+.24f,leaningEye.z);
            Quaternion floorLook = LookAtLocal(floorEye,facePoint+Vector3.up*.20f) * Quaternion.Euler(-7f,0f,-18f);
            rig?.TriggerStumble(.23f);
            yield return HoldEye(lastEye,lastLook*Quaternion.Euler(-3f,0f,4f),.22f);
            rig?.TriggerFall(.86f);
            driver?.SetInteractionHeading(false);
            // The fall camera follows its own collision-safe carriage-local path. Body geometry
            // must stay outside the view even if a locomotion blend is still active.
            view?.SetActorHiddenDuringShot(true);
            yield return EyeMove(lastEye,floorEye,lastLook,floorLook,.86f,true,true);
            Sound(fall,.82f);
            yield return EyeMove(floorEye,floorEye+Vector3.up*.016f,floorLook,floorLook*Quaternion.Euler(2f,0f,3f),.16f,true);
        }

        private Quaternion CurrentCarriageView(Transform actor)
        {
            var camera = Camera.main;
            return Quaternion.Inverse(passengerCar.rotation) * (camera != null ? camera.transform.rotation : actor.rotation);
        }

        private IEnumerator WalkShot(Transform actor, Vector3 target, Vector3 eyeOffset, Vector3 gaze, Quaternion initialLook, float limit)
        {
            ownCamera=false;
            view?.ClearFinaleEyePose();
            for (float t = 0f; t < limit; t += Time.deltaTime)
            {
                Vector3 from = passengerCar.InverseTransformPoint(actor.position);
                Vector3 delta = Vector3.ProjectOnPlane(target-from,Vector3.up);
                if (delta.sqrMagnitude < .0016f) yield break;
                if (Time.deltaTime > 0f)
                {
                    Vector3 step = Vector3.ClampMagnitude(delta,1.04f*Time.deltaTime);
                    Vector3 worldStep = passengerCar.TransformVector(step);
                    driver?.SetInteractionHeading(true,Mathf.Atan2(worldStep.x,worldStep.z)*Mathf.Rad2Deg);
                    driver?.MoveForInteraction(worldStep,Time.deltaTime);
                }
                // During walking use the real player's moving camera and body heading, not an
                // independently translated world-space eye override.
                Vector3 eye = from + eyeOffset;
                if ((gaze - eye).sqrMagnitude > .01f)
                {
                    Quaternion look = Quaternion.Slerp(initialLook, LookAtLocal(eye,gaze), Mathf.SmoothStep(0f,1f,t/.85f));
                    Vector3 forward = passengerCar.TransformDirection(look * Vector3.forward);
                    float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Atan2(forward.y, new Vector2(forward.x, forward.z).magnitude) * Mathf.Rad2Deg;
                    driver?.SetScriptedGazeOverride(true,yaw,pitch);
                }
                yield return null;
            }
        }

        private Quaternion LookAtLocal(Vector3 eye, Vector3 target) => Quaternion.LookRotation(target-eye,Vector3.up);

        private IEnumerator HoldEye(Vector3 eye, Quaternion look, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (nextBlow==blows.Length) StepWindow();
                SetShotPose(eye,look);
                yield return null;
            }
        }

        private IEnumerator EyeMove(Vector3 from, Vector3 to, Quaternion fromLook, Quaternion toLook, float duration,
            bool holdMascot = false, bool fallBack = false)
        {
            float actorX = fallBack && driver != null ? passengerCar.InverseTransformPoint(driver.transform.position).x : 0f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float f = Mathf.SmoothStep(0f,1f,t/duration);
                Vector3 displacement = new(Mathf.Sin(t*39f)*.013f*(1f-f),0f,0f);
                SetShotPose(Vector3.Lerp(from,to,f)+displacement,Quaternion.Slerp(fromLook,toLook,f));
                if (fallBack && driver != null && Time.deltaTime > 0f)
                {
                    float x = passengerCar.InverseTransformPoint(driver.transform.position).x;
                    float backStep = Mathf.Lerp(actorX,-.29f,f)-x;
                    driver.MoveForInteraction(passengerCar.TransformVector(new Vector3(backStep,0f,0f)),Time.deltaTime);
                }
                if (holdMascot) StepWindow();
                yield return null;
            }
            SetShotPose(to,toLook);
        }

        private IEnumerator Fade()
        {
            blackout = new GameObject("Metro_End_Blackout",typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
            // A root overlay canvas must not inherit the station's transformed hierarchy.
            blackout.transform.SetParent(null,false);
            var canvas = blackout.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2900;
            var scaler = blackout.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            var group = blackout.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = false;
            var screen = new GameObject("Fade",typeof(RectTransform),typeof(Image));
            screen.transform.SetParent(blackout.transform,false);
            var rect = (RectTransform)screen.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f,.5f);
            rect.localScale=Vector3.one;
            rect.offsetMax = rect.offsetMin = Vector2.zero;
            var image = screen.GetComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = false;
            var upperLid = BuildEyelid(screen.transform, "UpperEyelid");
            var lowerLid = BuildEyelid(screen.transform, "LowerEyelid");

            if (wakeSpeaker == null)
            {
                var relay = new GameObject("Metro_Fading_Maten_Voice");
                relay.transform.SetParent(carriageSpeaker.transform,false);
                wakeSpeaker = relay.AddComponent<AudioSource>();
                wakeSpeaker.playOnAwake = false;
                wakeSpeaker.outputAudioMixerGroup = carriageSpeaker.outputAudioMixerGroup;
                wakeSpeaker.spatialBlend = .32f;
                wakeSpeaker.minDistance = 3f;
                wakeSpeaker.maxDistance = 14f;
                wakeFilter = relay.AddComponent<AudioLowPassFilter>();
            }
            wakeFilter.cutoffFrequency = 1090f;
            wakeSpeaker.volume = .82f;
            PlayWakeLine(wakeConcern,"İyi misin?");
            float wakeAt = (wakeConcern != null ? wakeConcern.length : .9f)+.28f;
            float duration = Mathf.Max(3.1f,wakeAt+(wakeUp != null ? wakeUp.length : .7f)+.5f);
            bool secondLine = false;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (!secondLine && t >= wakeAt)
                {
                    secondLine = true;
                    PlayWakeLine(wakeUp,"Uyan.");
                }
                bool pause = backgrounded || Time.timeScale <= 0f;
                if (pause != wakePaused)
                {
                    wakePaused = pause;
                    if (pause) wakeSpeaker.Pause();
                    else wakeSpeaker.UnPause();
                }
                float closure = Mathf.SmoothStep(0f,1f,t/1.55f)*.5f;
                upperLid.anchorMin = new Vector2(0f,1f-closure);
                upperLid.anchorMax = Vector2.one;
                lowerLid.anchorMax = new Vector2(1f,closure);
                railAudio.volume = .54f*(1f-closure*2f);
                wakeFilter.cutoffFrequency = Mathf.Lerp(1090f,260f,t/duration);
                wakeSpeaker.volume = (wakeCaptions != null ? wakeCaptions.DialogueVolume : 1f)*Mathf.Lerp(.82f,.42f,t/duration);
                StepWindow();
                yield return null;
            }
            wakeCaptions?.ShowSpatialSubtitles(null,null);
            EndWindow();
            railAudio.Stop();
            if (tensionSource != null) tensionSource.Stop();
            flashlight?.ClearSequenceAim();
            running = false;
            image.color = Color.black;
            upperLid.gameObject.SetActive(false);
            lowerLid.gameObject.SetActive(false);

            var title = new GameObject("Question",typeof(RectTransform),typeof(Text));
            title.transform.SetParent(screen.transform,false);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.pivot=new Vector2(.5f,.5f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            var label = title.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 65;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = "İyi misin?";
            label.raycastTarget = false;
            for (float t = 0f; t < 1.08f; t += Time.deltaTime)
            {
                float white = Mathf.SmoothStep(0f,1f,t/1.08f);
                image.color = Color.Lerp(Color.black,Color.white,white);
                label.color = new Color(.04f,.04f,.04f,white);
                yield return null;
            }
            image.color = Color.white;
            label.color = new Color(.04f,.04f,.04f);
        }

        private static RectTransform BuildEyelid(Transform parent, string name)
        {
            var lid = new GameObject(name,typeof(RectTransform),typeof(Image));
            lid.transform.SetParent(parent,false);
            var image = lid.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void SetShotPose(Vector3 eye, Quaternion look)
        {
            ownCamera = true;
            shotEye = eye;
            shotLook = look;
            view?.SetFinaleEyePose(passengerCar.TransformPoint(eye),passengerCar.rotation*look);
        }

        private void PlayWakeLine(AudioClip clip, string subtitle)
        {
            if (clip == null) return;
            if (wakeCaptions == null) wakeCaptions = FindFirstObjectByType<ChapterDialogue>();
            wakeSpeaker.clip = clip;
            wakeSpeaker.Play();
            wakeSubtitle[0] = new SubtitleSegment { start=0f, end=clip.length, text="Maten: "+subtitle };
            wakeCaptions?.ShowSpatialSubtitles(wakeSpeaker,wakeSubtitle,large:true);
        }

        private void OnApplicationPause(bool paused)
        {
            backgrounded = paused;
            UpdateRideAudioPause();
        }

        private void UpdateRideAudioPause()
        {
            if (!running) return;
            bool pause = backgrounded || Time.timeScale <= 0f;
            if (pause == rideAudioPaused) return;
            rideAudioPaused = pause;
            if (railAudio != null)
            {
                if (pause) railAudio.Pause(); else railAudio.UnPause();
            }
            if (tensionSource != null)
            {
                if (pause) tensionSource.Pause(); else tensionSource.UnPause();
            }
        }

        private void Sound(AudioClip clip, float gain) { if (clip != null) railAudio.PlayOneShot(clip, gain); }

        public void ResetJourney()
        {
            StopAllCoroutines();
            OnDisable();
            if (position > 0f) train.position = origin;
            position = 0f;
            if (retired) foreach (GameObject obj in retireAfterDeparture) if (obj != null) obj.SetActive(true);
            RestorePreviousArea();
            retired = false;
            doorsOpen = false;
            doorsMoving = false;
            foreach (var leaf in leaves) leaf.Set(0f);
            foreach (var lamp in interiorLamps) lamp.enabled = false;
            boardingGate.SetActive(true);
            tifas.gameObject.SetActive(false);
            tunnel.ResetPool();
        }

        private void OnDisable()
        {
            running = ownCamera = wakePaused = rideAudioPaused = false;
            // A stopped coroutine cannot clear this, so release the boarding gate here. The open
            // state is kept: a restore must not replay a door animation that already finished.
            doorsMoving = false;
            wakeCaptions?.ShowSpatialSubtitles(null,null);
            // Drop any forced fall/get-up pose so the actor can never come back prone.
            rig?.ResetAnimationState();
            focus?.End();
            focus = null;
            driver?.SetInteractionHeading(false);
            driver?.SetScriptedGazeOverride(false,0f,0f);
            if (tensionSource != null) tensionSource.Stop();
            EndWindow();
            nextBlow=0;
            view?.ClearFinaleEyePose();
            view?.SetActorHiddenDuringShot(false);
            if (wakeSpeaker != null) wakeSpeaker.Stop();
            view?.SetFreightVibration(0f);
            flashlight?.ClearSequenceAim();
            if (railAudio != null) railAudio.Stop();
            if (blackout != null) { Destroy(blackout); blackout=null; }
        }
    }
}
