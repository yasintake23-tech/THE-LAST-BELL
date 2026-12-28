using UnityEngine;

namespace TheLastBell.Cinematics
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class OpeningGrade : MonoBehaviour
    {
        public bool driving, mobile;
        private Material material;
        private void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(!material){
                var shader=Resources.Load<Shader>("OpeningGrade");
                if(shader&&shader.isSupported)material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            }
            if(!material){Graphics.Blit(source,destination);return;}
            material.SetFloat("_Drive",driving?1:0);
            material.SetFloat("_Occlusion",mobile?.26f:.46f);
            Graphics.Blit(source,destination,material);
        }
        private void OnDisable(){if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);material=null;}}
    }
}
