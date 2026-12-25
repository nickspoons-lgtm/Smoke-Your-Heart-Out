using UnityEngine;

namespace SmokeYourHeartOut
{
    [RequireComponent(typeof(Camera))]
    public sealed class FarmPostProcess : MonoBehaviour
    {
        private Material _material;
        private Camera _view;
        private static readonly int SunViewport = Shader.PropertyToID("_SunViewport");
        private static readonly int ScatterTex = Shader.PropertyToID("_ScatterTex");
        private static readonly int BlurDirection = Shader.PropertyToID("_BlurDirection");
        private static readonly int BloomTex = Shader.PropertyToID("_BloomTex");

        private void Awake()
        {
            _view = GetComponent<Camera>();
            Shader shader = Resources.Load<Shader>("FarmGrade");
            if (shader != null) _material = new Material(shader) { name = "Farm Camera Grade" };
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (_material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            _material.SetFloat("_Saturation", 1.18f);
            _material.SetFloat("_Contrast", 1.15f);
            _material.SetFloat("_Vignette", .09f);
            _material.SetFloat("_Grain", .0025f);
            _material.SetFloat("_BloomThreshold", .7f);
            _material.SetFloat("_BloomIntensity", .24f);
            _material.SetColor("_ShadowTint", Color.Lerp(Palette.SkyNight, Palette.Purple, .18f));
            _material.SetColor("_HighlightTint", Color.Lerp(Palette.Cream, Palette.Sun, .5f));

            int width = Mathf.Max(1, source.width / 4);
            int height = Mathf.Max(1, source.height / 4);
            RenderTextureFormat format = source.format;
            RenderTexture bright = RenderTexture.GetTemporary(width, height, 0, format);
            RenderTexture blurA = RenderTexture.GetTemporary(width, height, 0, format);
            RenderTexture blurB = RenderTexture.GetTemporary(width, height, 0, format);
            bright.filterMode = blurA.filterMode = blurB.filterMode = FilterMode.Bilinear;

            Graphics.Blit(source, bright, _material, 0);
            _material.SetVector(BlurDirection, new Vector2(1f / width, 0f));
            Graphics.Blit(bright, blurA, _material, 1);
            _material.SetVector(BlurDirection, new Vector2(0f, 1f / height));
            Graphics.Blit(blurA, blurB, _material, 1);
            _material.SetVector(BlurDirection, new Vector2(1f / width, 0f));
            Graphics.Blit(blurB, blurA, _material, 1);
            _material.SetTexture(BloomTex, blurA);
            // Use the sky's direction and the actual projection, including the sprint FOV.
            Light sun = RenderSettings.sun;
            Vector3 point = sun == null ? Vector3.back :
                _view.WorldToViewportPoint(_view.transform.position - sun.transform.forward * 100f);
            float outside = Mathf.Max(Mathf.Abs(point.x-.5f), Mathf.Abs(point.y-.5f));
            RenderTexture rays=null;
            if (point.z > 0 && outside < .68f && DayNightWeather.Night<.5f && sun.intensity>0)
            {
                float weight = (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f,.68f,outside)))
                             * Mathf.Clamp01(sun.intensity)*(1-Mathf.SmoothStep(0,1,DayNightWeather.Night*2));
                _material.SetVector(SunViewport, new Vector4(point.x,point.y, _view.aspect,weight));
                // Sun shafts are low frequency. Keep the plant image and bloom at their original resolutions.
                rays=RenderTexture.GetTemporary(Mathf.Max(1,width/2),Mathf.Max(1,height/2),0,format);
                rays.filterMode=FilterMode.Bilinear;
                Graphics.Blit(bright,rays,_material,3);
                _material.SetTexture(ScatterTex,rays);
            }
            else _material.SetTexture(ScatterTex, Texture2D.blackTexture);
            Graphics.Blit(source, destination, _material, 2);

            if(rays)RenderTexture.ReleaseTemporary(rays);
            RenderTexture.ReleaseTemporary(bright);
            RenderTexture.ReleaseTemporary(blurA);
            RenderTexture.ReleaseTemporary(blurB);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
