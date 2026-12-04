using UnityEngine;

namespace TheLastBell.Player
{
    [DefaultExecutionOrder(165)]
    public sealed class OpeningWetReflection : MonoBehaviour
    {
        public const string ReflectableLayer = "OpeningReflection";
        [SerializeField] private Renderer asphalt;
        [SerializeField] private LayerMask reflectables;
        [SerializeField] private float surfaceHeight;
        private static readonly int ImageId = Shader.PropertyToID("_YardReflection");
        private static readonly int MatrixId = Shader.PropertyToID("_YardReflectionVP");
        private static readonly int WeightId = Shader.PropertyToID("_YardReflectionWeight");
        private MaterialPropertyBlock state;
        private Camera source, reflection;
        private RoomAtmosphere atmosphere;
        private RenderTexture target;
        private bool hasReflection;
        private float nextUpdate, lastUpdate;
        private Vector3 lastPosition;
        private Quaternion lastRotation;

        public void Configure(Renderer receiver, LayerMask mask, float waterline)
        {
            asphalt = receiver;
            reflectables = mask;
            surfaceHeight = waterline;
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f && !DeveloperCaptureCamera.Active) return;
            if (source == null)
            {
                source = Camera.main;
                atmosphere = source != null ? source.GetComponent<RoomAtmosphere>() : null;
            }
            if (source == null || QualitySettings.GetQualityLevel() <= 1)
            {
                ClearReflection();
                return;
            }
            Pose pose = new Pose(source.transform.position,source.transform.rotation);
            if (atmosphere != null && atmosphere.CaptureView.HasValue) pose = atmosphere.CaptureView.Value;
            float z = pose.position.z;
            if (z >= .12f || z <= -27f || Mathf.Abs(pose.position.x) > 16f || pose.position.y <= surfaceHeight+.08f)
            {
                ClearReflection();
                return;
            }

            float now = Time.unscaledTime;
            if (now < nextUpdate) return;
            nextUpdate = now + .115f;
            if (hasReflection && now-lastUpdate < .55f &&
                (pose.position-lastPosition).sqrMagnitude < .005f && Quaternion.Angle(pose.rotation,lastRotation) < 1.1f) return;
            RenderView(source,pose);
            lastUpdate = now;
            lastPosition = pose.position;
            lastRotation = pose.rotation;
        }

        public void RenderPreview(Camera view)
        {
            if (view != null) RenderView(view,new Pose(view.transform.position,view.transform.rotation));
        }

        private void RenderView(Camera view, Pose pose)
        {
            if (asphalt == null || reflectables.value == 0) return;
            if (reflection == null)
            {
                var cameraObject = new GameObject("Opening_Pavement_Reflection",typeof(Camera));
                cameraObject.hideFlags = HideFlags.HideAndDontSave;
                reflection = cameraObject.GetComponent<Camera>();
                reflection.enabled = false;
                target = new RenderTexture(384,192,16,RenderTextureFormat.ARGB32)
                {
                    name = "Opening courtyard reflections",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                state = new MaterialPropertyBlock();
            }

            reflection.CopyFrom(view);
            reflection.enabled = false;
            reflection.targetTexture = target;
            reflection.rect = new Rect(0,0,1,1);
            reflection.cullingMask = reflectables.value;
            reflection.clearFlags = CameraClearFlags.Skybox;
            reflection.allowHDR = reflection.allowMSAA = false;
            reflection.useOcclusionCulling = false;
            reflection.depthTextureMode = DepthTextureMode.None;
            var mirror = Matrix4x4.Scale(new Vector3(1,-1,1));
            mirror.m13 = 2*surfaceHeight;
            var viewTransform = Matrix4x4.TRS(pose.position,pose.rotation,new Vector3(1,1,-1)).inverse;
            reflection.transform.SetPositionAndRotation(mirror.MultiplyPoint(pose.position),pose.rotation);
            reflection.worldToCameraMatrix = viewTransform * mirror;
            reflection.projectionMatrix = view.projectionMatrix;
            Matrix4x4 projected = reflection.projectionMatrix * reflection.worldToCameraMatrix;
            bool previous = GL.invertCulling;
            try
            {
                GL.invertCulling = !previous;
                reflection.Render();
            }
            finally
            {
                GL.invertCulling = previous;
            }
            asphalt.GetPropertyBlock(state);
            state.SetTexture(ImageId,target);
            state.SetMatrix(MatrixId,projected);
            state.SetFloat(WeightId,1f);
            asphalt.SetPropertyBlock(state);
            hasReflection = true;
        }

        private void ClearReflection()
        {
            if (!hasReflection || asphalt == null) return;
            asphalt.GetPropertyBlock(state);
            state.SetFloat(WeightId,0f);
            state.SetTexture(ImageId,Texture2D.blackTexture);
            asphalt.SetPropertyBlock(state);
            hasReflection = false;
        }

        public void Release()
        {
            ClearReflection();
            if (reflection != null)
            {
                reflection.targetTexture = null;
                Dispose(reflection.gameObject);
                reflection = null;
            }
            if (target != null)
            {
                target.Release();
                Dispose(target);
                target = null;
            }
        }

        private static void Dispose(Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        private void OnDisable() => Release();
    }
}
