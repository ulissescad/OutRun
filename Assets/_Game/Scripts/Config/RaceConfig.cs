using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Parâmetros da corrida — timer, rival rubber-band e checkpoint bonus.
    /// Editado no Inspector sem rebuild de cena.
    /// </summary>
    [CreateAssetMenu(fileName = "RaceConfig", menuName = "OutRun/Race Config")]
    public class RaceConfig : ScriptableObject
    {
        // ─── Timer (LapTimer) ────────────────────────────────────────────────────
        [Header("Timer (LapTimer)")]
        [Tooltip("Tempo inicial em segundos ao largar.")]
        public float startTime = 15f;
        [Tooltip("Teto de tempo acumulável (0 = sem teto).")]
        public float maxTime   = 0f;

        // ─── Checkpoint ──────────────────────────────────────────────────────────
        [Header("Checkpoints")]
        [Tooltip("Segundos adicionados ao cruzar cada checkpoint intermediário.")]
        public float checkpointBonus = 8f;

        // ─── Rival (RivalController) ─────────────────────────────────────────────
        [Header("Rival — Velocidade (m/s)")]
        public float rivalBaseSpeed = 48f;
        public float rivalMinSpeed  = 30f;
        public float rivalMaxSpeed  = 70f;
        [Tooltip("Aceleração/desaceleração do rival (m/s²).")]
        public float rivalAccel     = 25f;

        [Header("Rival — Largada")]
        [Tooltip("Dianteira (m) do rival no trajeto ao largar.")]
        public float startLead = 90f;

        [Header("Rival — Rubber-band")]
        [Tooltip("Ganho de velocidade (m/s) por metro de vantagem do jogador.")]
        public float rubberBandGain = 0.12f;
        [Tooltip("Limite (m/s) que o rubber-band pode somar/subtrair da velocidade base.")]
        public float rubberBandSpan = 20f;

        [Header("Rival — Visual")]
        [Tooltip("Velocidade de giro do rival para alinhar com o trajeto.")]
        public float rivalTurnLerp = 8f;
    }
}
