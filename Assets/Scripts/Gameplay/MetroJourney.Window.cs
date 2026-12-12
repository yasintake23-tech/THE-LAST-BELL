using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed partial class MetroJourney
    {
        private readonly struct Blow
        {
            public readonly float time, wind, rise, force;
            public readonly int side; // -1 left, +1 right, 0 paired
            public Blow(float at, int arm, float anticipation, float height, float weight)
            {
                time=at; side=arm; wind=anticipation; rise=height; force=weight;
            }
        }

        private static readonly Blow[] blows = {
            new(2.63f, 1,.73f,.30f,.62f),
            new(4.21f,-1,.52f,.21f,.72f),
            new(5.38f, 1,.43f,.36f,.67f),
            new(7.93f, 0,.94f,.28f,.91f),
            new(9.68f,-1,.59f,.34f,.76f),
            new(10.74f,1,.45f,.23f,.71f),
            new(13.48f,0,1.12f,.38f,1f)
        };

        [SerializeField] private AudioSource windowVoice, windowContact;
        [SerializeField] private AudioClip growl, roar, servo, knockA, knockB;
        private int nextBlow;
        private float windowTime;
        private bool windowPaused;
        private Light windowPractical;
        private float fixtureOutput;
        public int WindowContactFaults { get; private set; }
        public int WindowBlows => nextBlow;
        public static int ExpectedBlows => blows.Length;

        public void ConfigureWindow(AudioSource voice, AudioSource contact, AudioClip warning,
            AudioClip shout, AudioClip motor, AudioClip first, AudioClip second)
        {
            windowVoice=voice; windowContact=contact; growl=warning; roar=shout;
            servo=motor; knockA=first; knockB=second;
        }

        private void BeginWindow()
        {
            nextBlow=0;
            WindowContactFaults=0;
            windowTime=0f;
            windowPaused=false;
            // Use the nearest surviving overhead practical, not a lamp floating outside.
            float best=float.PositiveInfinity;
            for (int i=0;i<interiorLamps.Length;i+=2)
            {
                var lamp=interiorLamps[i];
                float distance=(lamp.transform.position-incidentWindow.position).sqrMagnitude;
                if (distance>=best) continue;
                best=distance;
                windowPractical=lamp;
            }
            // Only the lamp output changes. The housing stays mounted where the builder put it,
            // because a rotating ceiling fixture reads as broken geometry, not as light.
            if (windowPractical!=null) fixtureOutput=windowPractical.intensity;
            windowVoice.PlayOneShot(growl,.59f);
        }

        private void EndWindow()
        {
            if (windowPractical!=null)
            {
                windowPractical.intensity=fixtureOutput;
                windowPractical=null;
            }
            windowVoice?.Stop();
            windowContact?.Stop();
            windowPaused=false;
        }

        private void PauseWindow(bool paused)
        {
            if (paused==windowPaused || windowVoice==null) return;
            windowPaused=paused;
            if (paused) { windowVoice.Pause(); windowContact.Pause(); }
            else { windowVoice.UnPause(); windowContact.UnPause(); }
        }

        // Advance once, sampling each contact exactly even if a slow frame crosses its marker.
        private float StepWindow()
        {
            PauseWindow(backgrounded || Time.timeScale<=0f);
            if (windowPaused) return 0f;
            float previous=windowTime;
            windowTime+=Time.deltaTime;
            if (previous<6.1f && windowTime>=6.1f || previous<11.28f && windowTime>=11.28f)
                windowVoice.PlayOneShot(roar,.57f);
            if (previous<8.68f && windowTime>=8.68f) windowVoice.PlayOneShot(growl,.41f);
            float impulse=0f;
            bool struck=false;
            // Consume every marker this frame crosses. A stall, a long first frame or a load spike
            // must not compress several blows into one instant or drop their anticipation cues.
            while (nextBlow<blows.Length)
            {
                Blow b=blows[nextBlow];
                if (previous<b.time-b.wind && windowTime>=b.time-b.wind)
                    windowContact.PlayOneShot(servo,.16f*b.force);
                if (windowTime<b.time) break;
                PoseWindow(b.time);
                windowContact.transform.position=incidentWindow.TransformPoint(.30f*b.side,b.rise-.18f,-.03f);
                windowContact.PlayOneShot((nextBlow&1)==0 ? knockB : knockA,.72f*b.force);
                windowContact.PlayOneShot(glassStrike,.39f*b.force);
                if (b.side==0) sparks?.Play();
                nextBlow++;
                struck=true;
                impulse=Mathf.Max(impulse,b.force);
                if (!(tifas.WindowGap<=.06f && tifas.WindowMinGap>=0f)) WindowContactFaults++;
                if (Debug.isDebugBuild)
                    Debug.Log($"Metro window strike {nextBlow} at {b.time:F2}s, hand {b.side}, digit clearance {tifas.WindowGap:F3}m");
            }
            // Keep the contact pose on a strike frame; otherwise follow the timeline.
            if (struck) return impulse;
            PoseWindow(windowTime);
            if (nextBlow==0) return 0f;
            Blow last=blows[nextBlow-1];
            return last.force*Mathf.Exp(-13f*(windowTime-last.time));
        }

        private void PoseWindow(float t)
        {
            float lift=Mathf.SmoothStep(0f,1f,t/1.45f);
            float leftCatch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .85f, t));
            float rightCatch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.36f, 1.17f, t));
            // Pull up on the near hand first, then catch the other edge. The arms
            // reach from below the window on separate arcs as the cabinet rises.
            Vector3 left = handLeft.position - Vector3.up * ((1f - leftCatch) * .74f)
                - incidentWindow.forward * (Mathf.Sin(leftCatch * Mathf.PI) * .15f);
            Vector3 right = handRight.position - Vector3.up * ((1f - rightCatch) * .83f)
                - incidentWindow.forward * (Mathf.Sin(rightCatch * Mathf.PI) * .21f);
            float tension=0f, drive=0f, recoil=0f, twist=0f;
            int side=0;
            foreach (var b in blows)
            {
                float dt=t-b.time;
                if (dt < -b.wind || dt>.63f) continue;
                side=b.side;
                float prepare=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-b.wind,-.16f,dt));
                float thrust=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-.16f,0f,dt));
                float release=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.045f,.31f,dt));
                float reset=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.29f,.63f,dt));
                tension=prepare*(1f-thrust)*b.force;
                drive=thrust*(1f-release)*b.force;
                recoil=release*(1f-reset)*b.force;
                twist=b.side*(drive-tension);
                Vector3 arc=incidentWindow.up*(b.rise*prepare*(1f-reset))
                    -incidentWindow.forward*(.34f*tension+.17f*recoil);
                float inward=.12f*thrust*(1f-reset);
                if (side<=0) left+=arc+incidentWindow.right*inward;
                if (side>=0) right+=arc-incidentWindow.right*inward;
                // Load the opposite shoulder and keep one digit chain on the sill
                // during a single-handed strike. Recovery carries diagonal momentum.
                float braceShift = .039f * tension - .018f * recoil;
                if (side < 0) right -= incidentWindow.up * braceShift;
                else if (side > 0) left -= incidentWindow.up * braceShift;
                break;
            }
            float roarOpen=Mathf.Max(Pulse(t,6.1f),Pulse(t,11.28f));
            float breath=Mathf.Sin(t*4.4f);
            float initialLoad = (leftCatch - rightCatch) * (1f - lift);
            float shoulderRoll = -9f * initialLoad + 5.5f * twist + breath * 1.1f * lift;
            Vector3 originPoint=incidentWindow.position-incidentWindow.forward*(.78f+.105f*tension+.063f*recoil-.04f*drive)
                -Vector3.up*2.35f+incidentWindow.right*(.042f*Mathf.Sin(t*2.63f)+.06f*twist-.13f*initialLoad);
            Vector3 gaze=incidentWindow.InverseTransformPoint(passengerCar.TransformPoint(shotEye));
            float tracking=Mathf.Clamp(Mathf.Atan2(gaze.x,Mathf.Max(.4f,gaze.z+.78f))*Mathf.Rad2Deg,-13f,13f);
            float pitch=Mathf.Clamp(-gaze.y*13f,-9f,18f);
            tifas.PerformWindow(originPoint,incidentWindow,lift*1.56f+.027f*breath-.053f*tension,
                1.5f+3.3f*drive-3f*recoil,pitch+breath*2f-6f*roarOpen,
                tracking+3.6f*Mathf.Sin(t*3.1f)-twist*9f,8f+lift*(5f+breath*3f+roarOpen*17f+drive*5f),
                left,right,Mathf.Max(leftCatch,rightCatch)*(.85f-.52f*tension-.38f*drive),
                .31f*drive-.22f*recoil,side,shoulderRoll);
            if (windowPractical==null) return;
            float blend=Mathf.SmoothStep(0f,1f,t/1.2f);
            windowPractical.intensity=fixtureOutput*(1f+blend*(1.8f-.74f*drive));
        }

        private static float Pulse(float time,float onset) =>
            Mathf.SmoothStep(0f,1f,(time-onset)/.34f)*(1f-Mathf.SmoothStep(0f,1f,(time-onset-1.22f)/.95f));
    }
}
