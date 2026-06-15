using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Todos os parâmetros tunáveis do tráfego — spawn, comportamento e colisão.
    /// Editado no Inspector sem rebuild de cena.
    /// </summary>
    [CreateAssetMenu(fileName = "TrafficConfig", menuName = "OutRun/Traffic Config")]
    public class TrafficConfig : ScriptableObject
    {
        [System.Serializable]
        public struct Lane
        {
            [Tooltip("Deslocamento lateral do centro da pista (m).")]
            public float offset;
            [Tooltip("+1 = mesma mão do jogador, -1 = contramão.")]
            public int dir;
        }

        // ─── Spawn ──────────────────────────────────────────────────────────────
        [Header("Spawn")]
        [Tooltip("Quantidade total de veículos de tráfego na pista.")]
        public int carCount = 32;
        [Tooltip("Distância (m) do início sem tráfego (limpa a largada).")]
        public float startClearance = 70f;

        [Header("Faixas: 2 mão (+1) + 2 contramão (–1)")]
        public Lane[] lanes =
        {
            new Lane { offset = -6f, dir = -1 },
            new Lane { offset = -2f, dir = -1 },
            new Lane { offset =  2f, dir =  1 },
            new Lane { offset =  6f, dir =  1 },
        };

        // ─── Velocidades de cruzeiro ─────────────────────────────────────────────
        [Header("Velocidade de cruzeiro (m/s)")]
        public float cruiseCompact = 36f;
        public float cruiseMedium  = 30f;
        public float cruiseLarge   = 24f;

        // ─── Frenagem por proximidade ────────────────────────────────────────────
        [Header("Frenagem por proximidade")]
        [Tooltip("Distância (m) à frente onde começa a frear atrás do carro da mesma faixa.")]
        public float safeGap    = 16f;
        public float brakeDecel = 28f;
        public float accel      = 10f;

        // ─── Colisão com o jogador ───────────────────────────────────────────────
        [Header("Colisão com o jogador")]
        [Tooltip("Impulso lateral aplicado ao jogador ao bater.")]
        public float hitPush      = 1.2f;
        [Tooltip("Fração da velocidade mantida (0.55 = perde 45%).")]
        [Range(0f, 1f)] public float hitScrub  = 0.55f;
        [Tooltip("Velocidade mínima garantida após colisão (m/s).")]
        public float hitSpeedFloor = 8f;

        public float CruiseFor(int sizeIndex) => sizeIndex switch
        {
            0 => cruiseCompact,
            1 => cruiseMedium,
            _ => cruiseLarge,
        };
    }
}
