using TheLastBell.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Player
{
    [DisallowMultipleComponent]
    public sealed class DeveloperCaptureCamera : MonoBehaviour
    {
        public struct Shot
        {
            public Pose pose;
            public float fov;

            public Shot(Vector3 position, Quaternion rotation, float fov)
            {
                pose = new Pose(position, rotation);
                this.fov = fov;
            }
        }

        private struct RenderState
        {
            public Renderer renderer;
            public bool hidden;
            public ShadowCastingMode shadows;
        }

        public static bool Active { get; private set; }
        private Camera source;
        private RoomAtmosphere atmosphere;
        private RenderState[] playerVisuals;
        private bool ownsSession, rendering, previousAudioPause, previousCursorVisible;
        private CursorLockMode previousCursorLock;
        private float previousScale, previousFixedStep;
        private Vector3 velocity;
        private Vector2 look;
        private bool manuallyAimed;
        private Shot shot, savedView, pathStart, pathEnd;
        private float pathAge, pathDuration;

        public Shot Current => shot;
        public bool PathPlaying { get; private set; }
        public bool PlayerVisible { get; set; }

        public bool Begin(Camera camera, Transform actor)
        {
            if (Active || !DeveloperTestSession.MenuEnabled || actor == null || camera == null || !camera.isActiveAndEnabled) return false;
            source = camera;
            atmosphere = camera.GetComponent<RoomAtmosphere>();
            previousScale = Time.timeScale;
            previousFixedStep = Time.fixedDeltaTime;
            previousAudioPause = AudioListener.pause;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var renderers = actor.GetComponentsInChildren<Renderer>(true);
            playerVisuals = new RenderState[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) playerVisuals[i].renderer = renderers[i];
            ownsSession = Active = true;
            Camera.onPreCull += BeforeCamera;
            Camera.onPostRender += AfterCamera;
            MatchGameplay();
            return true;
        }

        public void End()
        {
            if (!ownsSession) return;
            Camera.onPreCull -= BeforeCamera;
            Camera.onPostRender -= AfterCamera;
            RestoreCamera();
            if (atmosphere != null) atmosphere.SetCaptureView(null);
            Time.timeScale = previousScale;
            Time.fixedDeltaTime = previousFixedStep;
            AudioListener.pause = previousAudioPause;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            PathPlaying = false;
            ownsSession = Active = false;
        }

        public void MatchGameplay()
        {
            if (source != null)
                Frame(new Shot(source.transform.position, source.transform.rotation, source.fieldOfView));
        }

        public void Frame(Shot value)
        {
            shot = value;
            look = new Vector2(Mathf.DeltaAngle(0f,value.pose.rotation.eulerAngles.x), value.pose.rotation.eulerAngles.y);
            velocity = Vector3.zero;
            manuallyAimed = false;
            PathPlaying = false;
            atmosphere?.SetCaptureView(shot.pose);
        }

        public void SetFov(float value)
        {
            shot.fov = Mathf.Clamp(value,20f,100f);
        }

        public void SetSceneRate(float value)
        {
            if (!ownsSession) return;
            float rate = Mathf.Clamp01(value);
            Time.timeScale = rate;
            Time.fixedDeltaTime = previousFixedStep * Mathf.Max(.25f,rate);
            AudioListener.pause = previousAudioPause || rate <= 0f;
        }

        public void Play(Shot from, Shot to, float seconds)
        {
            Frame(from);
            pathStart = from;
            pathEnd = to;
            pathDuration = Mathf.Clamp(seconds,1f,30f);
            pathAge = 0f;
            PathPlaying = true;
        }

        public void StopPath() => Frame(shot);

        public void Advance(Vector3 direction, Vector2 degrees, float speed, float realSeconds)
        {
            if (!ownsSession || realSeconds <= 0f) return;
            if (PathPlaying)
            {
                pathAge = Mathf.Min(pathAge + realSeconds,pathDuration);
                shot = Sample(pathStart,pathEnd,pathAge/pathDuration);
                if (pathAge >= pathDuration) StopPath();
            }
            else
            {
                float dt = Mathf.Min(.1f,realSeconds);
                float blend = 1f - Mathf.Exp(-12f * dt);
                if (degrees != Vector2.zero)
                {
                    look.x = Mathf.Clamp(look.x-degrees.y,-89f,89f);
                    look.y = Mathf.Repeat(look.y+degrees.x,360f);
                    manuallyAimed = true;
                }
                if (manuallyAimed)
                    shot.pose.rotation = Quaternion.Slerp(shot.pose.rotation,Quaternion.Euler(look.x,look.y,0f),blend);
                Vector3 move = shot.pose.rotation * new Vector3(direction.x,0f,direction.z) + Vector3.up*direction.y;
                velocity = Vector3.Lerp(velocity,Vector3.ClampMagnitude(move,1f)*speed,blend);
                if (velocity.sqrMagnitude < .00001f) velocity = Vector3.zero;
                shot.pose.position += velocity * dt;
            }
            atmosphere?.SetCaptureView(shot.pose);
        }

        public static Shot Sample(Shot from, Shot to, float progress)
        {
            float t = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress));
            return new Shot(Vector3.Lerp(from.pose.position,to.pose.position,t),
                Quaternion.Slerp(from.pose.rotation,to.pose.rotation,t),Mathf.Lerp(from.fov,to.fov,t));
        }

        private void BeforeCamera(Camera camera)
        {
            if (camera != source || rendering) return;
            var view = source.transform;
            savedView = new Shot(view.position,view.rotation,source.fieldOfView);
            rendering = true;
            view.SetPositionAndRotation(shot.pose.position,shot.pose.rotation);
            source.fieldOfView = shot.fov;
            for (int i = 0; i < playerVisuals.Length; i++)
            {
                var entry = playerVisuals[i];
                if (entry.renderer == null) continue;
                entry.hidden = entry.renderer.forceRenderingOff;
                entry.shadows = entry.renderer.shadowCastingMode;
                playerVisuals[i] = entry;
                if (!PlayerVisible) entry.renderer.forceRenderingOff = true;
                else if (entry.shadows == ShadowCastingMode.ShadowsOnly)
                    entry.renderer.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        private void AfterCamera(Camera camera)
        {
            if (camera == source) RestoreCamera();
        }

        private void RestoreCamera()
        {
            if (!rendering) return;
            if (source != null)
            {
                source.transform.SetPositionAndRotation(savedView.pose.position,savedView.pose.rotation);
                source.fieldOfView = savedView.fov;
            }
            foreach (var entry in playerVisuals)
            {
                if (entry.renderer == null) continue;
                entry.renderer.forceRenderingOff = entry.hidden;
                entry.renderer.shadowCastingMode = entry.shadows;
            }
            rendering = false;
        }

        private void OnDisable() => End();
    }
}
