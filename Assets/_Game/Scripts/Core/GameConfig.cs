using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Asset central de tuning. Mantém todos os números do "feel" num único lugar
    /// para iterar sem recompilar. Crie via Assets → Create → OutRun → Game Config.
    ///
    /// TESTE ISOLADO:
    ///   • Crie o asset, ajuste valores no Inspector.
    ///   • Validação: outros módulos (ArcadeCarController, DriftModule) leem estes
    ///     valores e mudam de comportamento ao editá-los em Play Mode.
    /// </summary>
    [CreateAssetMenu(menuName = "OutRun/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Velocidade (auto-acelera)")]
        [Tooltip("Velocidade de cruzeiro alvo, em m/s")]
        public float maxSpeed = 45f;
        [Tooltip("Aceleração até a velocidade alvo, m/s²")]
        public float acceleration = 14f;
        [Tooltip("Desaceleração ao segurar freio, m/s²")]
        public float brakeForce = 30f;
        [Tooltip("Velocidade mínima mantida ao frear (nunca para de todo no arcade)")]
        public float minSpeedWhileBraking = 8f;

        [Header("Marchas (simulação)")]
        [Tooltip("Liga a simulação de marchas (carro parte parado e troca marchas até o cruzeiro).")]
        public bool simulateGears = true;
        [Tooltip("Número de marchas.")]
        [Range(2, 8)] public int gearCount = 5;
        [Tooltip("Pausa de aceleração na troca de marcha (s).")]
        public float shiftDuration = 0.18f;
        [Tooltip("Multiplicador de aceleração no início da marcha (torque baixo-giro).")]
        public float gearTorqueLow = 1.3f;
        [Tooltip("Multiplicador de aceleração perto do topo da marcha (torque alto-giro).")]
        public float gearTorqueHigh = 0.45f;
        [Tooltip("Distribuição das marchas (menor = primeiras marchas mais curtas).")]
        [Range(0.5f, 1f)] public float gearSpacing = 0.85f;

        [Header("Câmera (feel de velocidade)")]
        [Tooltip("FOV em velocidade baixa / parado.")]
        public float fovBase = 60f;
        [Tooltip("FOV na velocidade máxima (Speed01 = 1). Maior = mais sensação de velocidade.")]
        public float fovTop = 85f;
        [Tooltip("Suavidade da transição do FOV (maior = responde mais rápido).")]
        public float fovLerpSpeed = 4f;
        [Tooltip("Intensidade do motion blur (0–1). Requer Volume URP com Motion Blur. CARO no mobile — medir.")]
        [Range(0f, 1f)] public float motionBlurIntensity = 0.5f;
        [Tooltip("Amplitude do screen shake (m) em alta velocidade / impacto.")]
        public float screenShakeAmount = 0.15f;

        [Header("Esterçamento")]
        [Tooltip("Graus/seg de giro do nariz em baixa velocidade")]
        public float turnSpeedLow = 95f;
        [Tooltip("Graus/seg de giro do nariz em alta velocidade")]
        public float turnSpeedHigh = 55f;

        [Header("Aderência (slip arcade)")]
        [Tooltip("Quão rápido a direção do movimento alcança o nariz em condução normal. " +
                 "Alto = grudado; baixo = escorrega.")]
        public float baseGrip = 9f;

        [Header("Gravidade & Piso")]
        [Tooltip("Altura acima do carro de onde parte a sonda de chão. Maior = não perde " +
                 "o piso em ladeiras/curvas com FPS baixo.")]
        public float groundProbeHeight = 3f;
        [Tooltip("Alcance da sonda ABAIXO do pivô do carro.")]
        public float groundRayLength = 1.4f;
        public float gravityForce = 25f;
        public LayerMask groundLayers = ~0;
        public float groundAlignSpeed = 10f;
        [Tooltip("Altura do pivô acima do ponto de contato com o chão")]
        public float rideHeight = 0.0f;

        [Header("Boost de Largada")]
        [Tooltip("ExtraSpeed concedido no PERFECT (indicador na zona verde).")]
        public float launchBoostPerfect     = 22f;
        [Tooltip("ExtraSpeed concedido no GOOD (zona amarela).")]
        public float launchBoostGood        = 11f;
        [Tooltip("Velocidade de oscilação inicial do indicador (Hz).")]
        public float launchOscillationBase  = 1.2f;
        [Tooltip("Velocidade de oscilação no fim da contagem (Hz).")]
        public float launchOscillationMax   = 2.8f;
        [Tooltip("Onde começa a zona GOOD (0 = centro, 1 = topo da barra).")]
        [Range(0f, 1f)] public float launchGoodZone    = 0.55f;
        [Tooltip("Onde começa a zona PERFECT.")]
        [Range(0f, 1f)] public float launchPerfectZone = 0.80f;

        [Header("Body Animation")]
        [Tooltip("Roll (graus) máximo nas curvas.")]
        public float bodyRollAmount   = 10f;
        [Tooltip("Yaw visual extra (graus) no drift.")]
        public float bodyDriftYaw     = 12f;
        [Tooltip("Pitch (graus) ao acelerar/frear.")]
        public float bodyPitchAmount  = 4f;
        [Tooltip("Amplitude do bounce vertical.")]
        public float bodyBounceAmount = 0.05f;
        public float bodyBounceSpeed  = 14f;
        [Tooltip("Suavidade geral das animações do corpo.")]
        public float bodyLerpSpeed    = 10f;

        [Header("Drift (powerslide)")]
        [Tooltip("Velocidade mínima para o drift engatar")]
        public float driftMinSpeed = 14f;
        [Tooltip("Janela (s) após soltar o drift onde re-engajar preserva a carga (chaining).")]
        public float driftChainWindow = 0.35f;
        [Tooltip("Multiplicador de aderência durante o drift (menor = mais deslize)")]
        public float driftGripMultiplier = 0.4f;
        [Tooltip("Multiplicador de giro do nariz durante o drift (maior = vira mais)")]
        public float driftTurnMultiplier = 1.35f;
        [Tooltip("Ângulo máximo de derrapagem (graus). Limita para o carro não rodar.")]
        public float maxDriftAngle = 42f;
        [Tooltip("Steer mínimo para iniciar drift ao segurar o botão")]
        public float driftSteerThreshold = 0.15f;
        [Tooltip("Tempo (s) de drift contínuo para encher a carga máxima")]
        public float driftChargeTime = 1.8f;
        [Tooltip("Velocidade extra concedida no boost ao sair de um drift carregado, m/s")]
        public float driftBoostSpeed = 16f;
        [Tooltip("Quão rápido o boost decai de volta ao normal, m/s²")]
        public float driftBoostDecay = 14f;
    }
}
