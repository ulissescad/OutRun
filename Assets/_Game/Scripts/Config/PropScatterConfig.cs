using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Todos os parâmetros de geração de props e edificações.
    /// Editado no Inspector sem rebuild de cena.
    /// </summary>
    [CreateAssetMenu(fileName = "PropScatterConfig", menuName = "OutRun/Prop Scatter Config")]
    public class PropScatterConfig : ScriptableObject
    {
        public enum Kind { Post, Tree, Bin, BusStop }

        [System.Serializable]
        public class Band
        {
            public string label     = "Band";
            public Kind   kind      = Kind.Post;
            [Tooltip("Distância lateral mínima/máxima do centro da pista (m).")]
            public float  lateralMin = 9f;
            public float  lateralMax = 11f;
            [Tooltip("Espaçamento base (m) entre props a densidade = 1.")]
            public float  baseSpacing = 40f;
            [Tooltip("DIAL de densidade desta banda (0–3).")]
            [Range(0f, 3f)] public float densityScale = 1f;
            public bool   bothSides = true;
            public bool   breakable = true;
        }

        [System.Serializable]
        public class BuildingRow
        {
            [Tooltip("Distância lateral do centro da pista (m).")]
            public float   lateral     = 28f;
            public float   spacing     = 32f;
            public Vector2 heightRange = new(8f, 22f);
            public Vector2 widthRange  = new(8f, 16f);
            public Color   color       = new(0.5f, 0.52f, 0.58f);
        }

        [Header("Geração")]
        public int seed = 12345;

        [Header("Densidade GLOBAL")]
        [Range(0.1f, 5f)] public float densityMultiplier  = 1f;
        [Tooltip("Multiplicador extra no Android (0.6 = 40% menos props).")]
        [Range(0.2f, 1f)] public float mobileDensityScale = 0.6f;

        [Header("Bandas de props (dial por tipo)")]
        public Band[] bands =
        {
            new Band { label = "Postes",  kind = Kind.Post,    lateralMin = 9f,   lateralMax = 10.5f, baseSpacing = 38f,  densityScale = 1f },
            new Band { label = "Árvores", kind = Kind.Tree,    lateralMin = 15f,  lateralMax = 23f,   baseSpacing = 26f,  densityScale = 1f },
            new Band { label = "Lixeiras",kind = Kind.Bin,     lateralMin = 9.5f, lateralMax = 10.5f, baseSpacing = 90f,  densityScale = 1f },
            new Band { label = "Ponto de ônibus", kind = Kind.BusStop, lateralMin = 11f, lateralMax = 12f, baseSpacing = 160f, densityScale = 1f, bothSides = false },
        };

        [Header("Edificações em camadas (sem colisão)")]
        public BuildingRow[] buildingRows =
        {
            new BuildingRow { lateral = 28f, spacing = 30f, heightRange = new(8f,  18f), widthRange = new(8f,  14f), color = new(0.50f, 0.52f, 0.58f) },
            new BuildingRow { lateral = 42f, spacing = 38f, heightRange = new(14f, 30f), widthRange = new(10f, 18f), color = new(0.42f, 0.45f, 0.52f) },
        };
    }
}
