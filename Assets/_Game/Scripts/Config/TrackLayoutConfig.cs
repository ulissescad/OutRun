using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Parâmetros do SISTEMA de geração de pista (TrackLayout). Em vez de constantes
    /// hardcoded, o sistema lê deste asset — então você pode tunar a "personalidade" da
    /// pista, salvar presets e referenciá-los por estágio/bioma (Etapa 6).
    ///
    /// A geração continua determinística: mesmo asset + mesmo 'stage' → mesma pista.
    /// Editado no Inspector sem rebuild; sobrevive ao rebuild de cena.
    /// </summary>
    [CreateAssetMenu(fileName = "TrackLayoutConfig", menuName = "OutRun/Track Layout Config")]
    public class TrackLayoutConfig : ScriptableObject
    {
        [Header("Densidade / suavidade")]
        [Tooltip("Espaçamento (m) entre pontos de controle. Menor = curva mais resolvida.")]
        public float ctrlSpacing = 22f;

        [Header("Elevação (ladeiras)")]
        [Tooltip("Amplitude (m) da ondulação vertical do eixo.")]
        public float elevAmp  = 3.5f;
        [Tooltip("Frequência da elevação. ~0.0016 ≈ ladeiras de ~3900 m de período (suave).")]
        public float elevFreq = 0.0016f;

        [Header("Seed determinística")]
        [Tooltip("Base do seed. Pista final = f(seedBase + stage * seedStageStride).")]
        public int seedBase        = 917;
        public int seedStageStride = 31;

        [Header("Largada / chegada")]
        [Tooltip("Reta inicial (m): tempo de acelerar até o cruzeiro.")]
        public float startStraight  = 300f;
        [Tooltip("Reta final (m) até a chegada.")]
        public float finishStraight = 240f;

        [Header("Curvas")]
        [Tooltip("Quantas curvas driftáveis no estágio (mínimo recomendado 3).")]
        public int cornerCount = 5;
        [Tooltip("Faixa de ângulo da curva (graus). Sinal alterna automaticamente.")]
        public Vector2 turnDegRange         = new(62f, 92f);
        [Tooltip("Faixa de comprimento da curva (m).")]
        public Vector2 cornerLengthRange    = new(130f, 180f);
        [Tooltip("Faixa de reta entre curvas (m).")]
        public Vector2 straightBetweenRange = new(240f, 320f);

        [Header("Sequência em S (drift encadeado)")]
        [Tooltip("Índice da curva que vira sequência em S (duas opostas coladas). -1 = nenhuma.")]
        public int   sCornerIndex = 2;
        [Tooltip("Escala do comprimento de cada metade da S em relação à curva normal.")]
        public float sLengthScale = 0.75f;
        [Tooltip("Escala do ângulo de cada metade da S.")]
        public float sTurnScale   = 0.85f;
    }
}
