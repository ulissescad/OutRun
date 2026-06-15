using UnityEngine;

namespace OutRunGame.Input
{
    /// <summary>
    /// Provider de DEBUG para testar no editor com teclado.
    ///   • A / D  ou  ← / →  → esterça
    ///   • Shift            → drift
    ///   • Espaço ou ↓ / S  → freio
    ///
    /// Usa o Input Manager clássico (Active Input Handling = Old ou Both).
    ///
    /// TESTE ISOLADO:
    ///   • Adicione a um GameObject vazio, dê Play, ative "logValues".
    ///   • Validação: o Console mostra Steer/DriftHeld/BrakeHeld respondendo às teclas.
    /// </summary>
    public class KeyboardInputProvider : MonoBehaviour, IVehicleInput
    {
        [Tooltip("Suavização do esterçamento (0 = instantâneo).")]
        [Range(0f, 20f)] public float steerSmoothing = 10f;

        [Tooltip("Imprime os valores no Console a cada frame (debug).")]
        public bool logValues = false;

        float _steer;

        public float Steer => _steer;
        public bool DriftHeld { get; private set; }
        public bool BrakeHeld { get; private set; }

        void Update()
        {
            float raw = UnityEngine.Input.GetAxisRaw("Horizontal");
            _steer = steerSmoothing > 0f
                ? Mathf.MoveTowards(_steer, raw, steerSmoothing * Time.deltaTime)
                : raw;

            DriftHeld = UnityEngine.Input.GetKey(KeyCode.LeftShift)
                     || UnityEngine.Input.GetKey(KeyCode.RightShift);

            BrakeHeld = UnityEngine.Input.GetKey(KeyCode.Space)
                     || UnityEngine.Input.GetKey(KeyCode.DownArrow)
                     || UnityEngine.Input.GetKey(KeyCode.S);

            if (logValues)
                Debug.Log($"[Input] steer={_steer:F2} drift={DriftHeld} brake={BrakeHeld}");
        }
    }
}
