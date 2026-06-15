using UnityEngine;

namespace OutRunGame.Input
{
    /// <summary>
    /// Fonte de input para MOBILE: recebe estados dos botões na tela e os expõe
    /// como IVehicleInput. Não conhece a UI — o ButtonInputView é quem chama os
    /// métodos Set*. Isso mantém input e UI desacoplados e testáveis.
    ///
    /// O acelerador é automático; aqui só há esquerda, direita, drift e freio.
    ///
    /// TESTE ISOLADO:
    ///   • Chame SetLeft/SetRight/SetDrift/SetBrake por código ou pela UI.
    ///   • Validação: Steer vai a -1/+1 e os bools acompanham os botões.
    /// </summary>
    public class TouchInputProvider : MonoBehaviour, IVehicleInput
    {
        [Tooltip("Suavização do esterçamento ao apertar/soltar os botões.")]
        [Range(0f, 20f)] public float steerSmoothing = 12f;

        bool _left, _right;
        float _steer;

        public float Steer => _steer;
        public bool DriftHeld { get; private set; }
        public bool BrakeHeld { get; private set; }

        // ── Chamados pela UI (ButtonInputView) ──
        public void SetLeft(bool held) => _left = held;
        public void SetRight(bool held) => _right = held;
        public void SetDrift(bool held) => DriftHeld = held;
        public void SetBrake(bool held) => BrakeHeld = held;

        void Update()
        {
            float target = (_right ? 1f : 0f) - (_left ? 1f : 0f);
            _steer = steerSmoothing > 0f
                ? Mathf.MoveTowards(_steer, target, steerSmoothing * Time.deltaTime)
                : target;
        }
    }
}
