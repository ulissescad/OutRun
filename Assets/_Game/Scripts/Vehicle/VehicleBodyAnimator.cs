using UnityEngine;

namespace OutRunGame.Vehicle
{
    /// <summary>
    /// Anima APENAS o corpo visual do carro (um filho), sem tocar na física.
    /// Inclinações que vendem o feel:
    ///   • Roll lateral nas curvas e, exagerado, no drift.
    ///   • Yaw visual extra no drift (o nariz "aponta" mais para dentro).
    ///   • Pitch ao acelerar/frear.
    ///   • Bounce sutil em velocidade.
    ///
    /// HIERARQUIA:
    ///   CarRoot (ArcadeCarController + DriftModule)
    ///   └── CarBody (mesh — arraste em "body")
    ///
    /// TESTE ISOLADO:
    ///   • Com o carro andando, o corpo deve inclinar nas curvas e "jogar" no drift,
    ///     enquanto a colisão/raiz permanece estável.
    /// </summary>
    public class VehicleBodyAnimator : MonoBehaviour
    {
        [Header("Referências")]
        [Tooltip("Transform do mesh visual (filho).")]
        public Transform body;
        public ArcadeCarController car;
        public DriftModule drift; // opcional

        [Header("Inclinações")]
        [Tooltip("Roll (graus) por unidade de derrapagem normalizada.")]
        public float rollAmount = 10f;
        [Tooltip("Yaw visual extra (graus) no drift.")]
        public float driftYawAmount = 12f;
        [Tooltip("Pitch (graus) por aceleração instantânea.")]
        public float pitchAmount = 4f;
        [Tooltip("Amplitude do bounce vertical.")]
        public float bounceAmount = 0.05f;
        public float bounceSpeed = 14f;
        [Tooltip("Suavidade geral.")]
        public float lerpSpeed = 10f;

        Vector3 _bodyPosOrigin;
        float _prevSpeed;
        float _bounceTimer;

        void Awake()
        {
            if (car == null) car = GetComponent<ArcadeCarController>();
            if (drift == null) drift = GetComponent<DriftModule>();
            if (body != null) _bodyPosOrigin = body.localPosition;
        }

        void LateUpdate()
        {
            if (body == null || car == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Normaliza a derrapagem para -1..1 (≈45° = total).
            float slip01 = Mathf.Clamp(car.DriftAngle / 45f, -1f, 1f);
            bool drifting = drift != null && drift.IsDrifting;

            float targetRoll = -slip01 * rollAmount * (drifting ? 1.4f : 1f);
            float targetYaw = drifting ? slip01 * driftYawAmount : 0f;

            float accel = (car.Speed - _prevSpeed) / dt;
            _prevSpeed = car.Speed;
            float targetPitch = Mathf.Clamp(-accel * pitchAmount * 0.05f, -pitchAmount, pitchAmount);

            Quaternion targetRot = Quaternion.Euler(targetPitch, targetYaw, targetRoll);
            body.localRotation = Quaternion.Slerp(body.localRotation, targetRot, lerpSpeed * dt);

            // Bounce proporcional à velocidade, só no chão.
            Vector3 targetPos = _bodyPosOrigin;
            if (car.IsGrounded && car.Speed > 1f)
            {
                _bounceTimer += dt * bounceSpeed;
                targetPos += Vector3.up * Mathf.Sin(_bounceTimer) * bounceAmount * car.Speed01;
            }
            body.localPosition = Vector3.Lerp(body.localPosition, targetPos, lerpSpeed * dt);
        }
    }
}
