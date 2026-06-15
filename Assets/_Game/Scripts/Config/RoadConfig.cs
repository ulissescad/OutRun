using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Parâmetros de geração da pista — RacePath (densidade da polilinha fina) e
    /// RoadRibbon (sampleStep, larguras, banking, cores).
    /// Editado no Inspector sem rebuild de cena.
    /// </summary>
    [CreateAssetMenu(fileName = "RoadConfig", menuName = "OutRun/Road Config")]
    public class RoadConfig : ScriptableObject
    {
        // ─── RacePath ────────────────────────────────────────────────────────────
        [Header("Polilinha fina (RacePath)")]
        [Tooltip("Comprimento alvo (m) de cada segmento da polilinha fina. Menor = mais " +
                 "suave e mais caro nos lookups. ~4 m é um bom equilíbrio.")]
        public float fineStep = 4f;

        // ─── Malha da pista (RoadRibbon) ─────────────────────────────────────────
        [Header("Malha (RoadRibbon)")]
        [Tooltip("Distância (m) entre amostras da malha (menor = mais suave, mais vértices).")]
        public float sampleStep = 2f;

        [Header("Larguras (m)")]
        public float roadHalfWidth  = 8f;
        public float shoulderWidth  = 4f;
        [Tooltip("Meia-largura da grama lateral.")]
        public float grassHalfWidth = 50f;
        [Tooltip("Quanto a grama fica abaixo da borda do acostamento (m).")]
        public float grassDrop      = 0.4f;

        [Header("Banking")]
        [Tooltip("Graus de banking por grau/metro de curvatura.")]
        public float bankFactor      = 55f;
        [Tooltip("Banking máximo (graus).")]
        public float maxBank         = 20f;
        [Tooltip("Distância (m) de suavização do banking na entrada/saída das curvas. " +
                 "Maior = rampa mais longa e macia (menos 'torção' do asfalto). ~35 m.")]
        public float bankSmoothMeters = 35f;
        [Tooltip("+1 inclina para dentro da curva; -1 inverte.")]
        public float bankSign        = 1f;

        [Header("Materiais da pista (recebem texturas — nunca sobrescritos pelo builder)")]
        [Tooltip("Criado pelo PrefabFactory. Pode receber textura/shader personalizado.")]
        public Material matAsphalt;
        [Tooltip("Criado pelo PrefabFactory. Pode receber textura/shader personalizado.")]
        public Material matShoulder;
        [Tooltip("Criado pelo PrefabFactory. Pode receber textura/shader personalizado.")]
        public Material matGrass;

        [Header("Cores fallback (usadas só se os materiais acima forem null)")]
        public Color asphalt    = new(0.20f, 0.21f, 0.23f);
        public Color shoulder   = new(0.42f, 0.42f, 0.45f);
        public Color grass      = new(0.24f, 0.36f, 0.20f);
        public Color edgeLine   = Color.white;
        public Color centerLine = new(0.95f, 0.85f, 0.2f);

        // ─── Off-track ───────────────────────────────────────────────────────────
        [Header("Off-track slowdown")]
        [Tooltip("Meia-largura navegável (m). Além disso = grama.")]
        public float trackHalfWidth = 10f;
        [Tooltip("Desaceleração fora da pista (m/s²).")]
        public float offTrackDrag   = 14f;
        [Tooltip("Frames entre verificações de off-track (performance).")]
        public int   checkInterval  = 3;
    }
}
