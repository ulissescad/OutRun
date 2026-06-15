using UnityEngine;
using OutRunGame.Vehicle;

namespace OutRunGame.UI
{
    /// <summary>
    /// HUD de DEBUG (IMGUI) para validar o feel na Etapa 1: velocidade, marcha, RPM,
    /// estado do drift e carga/boost. Zero setup de Canvas — desenha via OnGUI.
    /// Remover/desligar quando entrar o HUD real.
    /// </summary>
    public class FeelDebugHUD : MonoBehaviour
    {
        public ArcadeCarController car;
        public DriftModule drift;

        GUIStyle _style;

        void OnGUI()
        {
            if (car == null) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            }

            float kmh = car.Speed * 3.6f;
            bool drifting = drift != null && drift.IsDrifting;

            _style.normal.textColor = drifting ? new Color(1f, 0.6f, 0.1f) : Color.white;

            string s = $"Velocidade: {kmh:F0} km/h\n" +
                       $"Marcha: {car.CurrentGear}/5   RPM: {car.EngineRpm01 * 100f:F0}%\n" +
                       $"DriftAngle: {car.DriftAngle:F0}°\n";
            if (drift != null)
                s += drifting
                    ? $">>> DRIFTANDO <<<  carga {drift.DriftCharge * 100f:F0}%\n"
                    : $"(sem drift)  carga {drift.DriftCharge * 100f:F0}%\n";
            s += $"Boost: +{car.ExtraSpeed:F1} m/s";

            // Sombra para legibilidade sobre qualquer fundo.
            var prev = _style.normal.textColor;
            _style.normal.textColor = Color.black;
            GUI.Label(new Rect(22, 22, 460, 220), s, _style);
            _style.normal.textColor = prev;
            GUI.Label(new Rect(20, 20, 460, 220), s, _style);
        }
    }
}
