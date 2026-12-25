using UnityEngine;

namespace Silence
{
    /// <summary>低成本胶片调色：轻微去饱和、抬黑、冷暖分离、暗角与颗粒。作用于整台相机。</summary>
    [RequireComponent(typeof(Camera))]
    public class FilmGrade : MonoBehaviour
    {
        public float Vignette = 0.24f;
        public float Grain = 0.014f;
        public float Saturation = 0.90f;
        public float Contrast = 1.06f;
        public float Lift = 0.010f;

        Material _mat;

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_mat == null)
            {
                Shader s = Shader.Find("Silence/FilmGrade");
                if (s == null || !s.isSupported)
                {
                    Graphics.Blit(src, dst);
                    enabled = false;
                    return;
                }
                _mat = new Material(s);
                _mat.hideFlags = HideFlags.HideAndDontSave;
            }

            _mat.SetFloat("_Vignette", Vignette);
            _mat.SetFloat("_Grain", Grain);
            _mat.SetFloat("_Sat", Saturation);
            _mat.SetFloat("_Contrast", Contrast);
            _mat.SetFloat("_Lift", Lift);
            _mat.SetFloat("_Seed", Time.unscaledTime * 0.731f);

            Graphics.Blit(src, dst, _mat);
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
