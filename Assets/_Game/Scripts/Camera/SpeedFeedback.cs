using UnityEngine;
using OutRunGame.Vehicle;

namespace OutRunGame.CameraRig
{
    /// <summary>
    /// Realimentação visual de velocidade: o "tempero" do OutRun.
    ///   • FOV abre conforme a velocidade (e abre mais ainda no boost de drift).
    ///   • Screen shake sutil em alta velocidade / no drift.
    ///
    /// Anexe à mesma Camera (ou referencie uma). Blur de borda/linhas de velocidade
    /// ficam para o Milestone 2 (Renderer Feature URP).
    ///
    /// TESTE ISOLADO:
    ///   • FOV deve abrir ao acelerar e voltar ao parar; tremor só em alta velocidade.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SpeedFeedback : MonoBehaviour
    {
        [Header("Alvo")]
        public ArcadeCarController car;

        [Header("FOV")]
        public float baseFov = 60f;
        public float maxFov = 78f;
        [Tooltip("FOV extra somado quando há boost de drift ativo.")]
        public float boostFovKick = 6f;
        public float fovLerp = 6f;

        [Header("Shake")]
        public float shakeStartSpeed01 = 0.6f;
        public float shakeAmplitude = 0.06f;
        public float shakeFrequency = 22f;

        Camera _cam;
        float _shakeSeed;
        Vector3 _shakeOffset;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _shakeSeed = Random.value * 100f;
        }

        void LateUpdate()
        {
            if (car == null) return;
            float dt = Time.deltaTime;

            // ── FOV ──
            float boost01 = Mathf.Clamp01(car.ExtraSpeed / 8f);
            float targetFov = Mathf.Lerp(baseFov, maxFov, car.Speed01) + boostFovKick * boost01;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovLerp * dt);

            // ── Shake (aplicado como offset local, removido no fim) ──
            transform.localPosition -= _shakeOffset; // desfaz o offset anterior
            float intensity = Mathf.InverseLerp(shakeStartSpeed01, 1f, car.Speed01);
            if (intensity > 0f)
            {
                float t = Time.time * shakeFrequency;
                _shakeOffset = new Vector3(
                    (Mathf.PerlinNoise(_shakeSeed, t) - 0.5f),
                    (Mathf.PerlinNoise(_shakeSeed + 10f, t) - 0.5f),
                    0f) * (shakeAmplitude * intensity);
            }
            else _shakeOffset = Vector3.zero;
            transform.localPosition += _shakeOffset;
        }
    }
}
