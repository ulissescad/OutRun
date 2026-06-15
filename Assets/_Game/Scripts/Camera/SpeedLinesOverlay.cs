using UnityEngine;
using UnityEngine.UI;
using OutRunGame.Vehicle;

namespace OutRunGame.CameraRig
{
    /// <summary>
    /// Vignette de bordas escuras que aumenta com a velocidade.
    /// (Speed lines removidas — serão redesenhadas numa etapa futura.)
    /// </summary>
    public class SpeedLinesOverlay : MonoBehaviour
    {
        [Header("Alvo")]
        public ArcadeCarController car;

        [Header("Vignette")]
        public float vignetteMaxAlpha = 0.5f;
        [Range(0f, 1f)] public float vignetteStart = 0.2f;

        RawImage _vignette;
        float    _vigA;

        void Start()
        {
            var canvasGo = new GameObject("VignetteCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;
            canvasGo.AddComponent<CanvasScaler>();

            // Textura radial: preto nas bordas, transparente no centro
            int sz  = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x / (float)sz - 0.5f) * 2f;
                    float dy = (y / (float)sz - 0.5f) * 2f;
                    float r  = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a  = Mathf.SmoothStep(0.35f, 1f, r);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            tex.Apply();

            var go = new GameObject("Vignette", typeof(RawImage));
            go.transform.SetParent(canvasGo.transform, false);
            _vignette = go.GetComponent<RawImage>();
            _vignette.texture = tex;
            _vignette.raycastTarget = false;
            _vignette.color = new Color(1f, 1f, 1f, 0f);
            var rt = _vignette.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (car == null || _vignette == null) return;

            float s      = car.Speed01;
            float boost  = Mathf.Clamp01(car.ExtraSpeed / 12f);
            float target = Mathf.Max(Mathf.InverseLerp(vignetteStart, 1f, s), boost * 0.4f);

            _vigA = Mathf.Lerp(_vigA, target * vignetteMaxAlpha, 6f * Time.deltaTime);
            var c = _vignette.color; c.a = _vigA; _vignette.color = c;
        }
    }
}
