using System.Collections.Generic;
using UnityEngine;
using OutRunGame.Core;
using OutRunGame.GameLoop;

namespace OutRunGame.Track
{
    /// <summary>
    /// Espalha props e edificações ao longo do RacePath.
    /// Parâmetros de densidade e layout vêm de PropScatterConfig (asset persistente —
    /// não perde ajustes no rebuild). Prefabs de props fornecem GPU instancing.
    /// </summary>
    public class PropScatter : MonoBehaviour
    {
        [Header("Referências")]
        public RacePath path;
        public GamePrefabs gamePrefabs;

        [Header("Config (PropScatterConfig.asset)")]
        public PropScatterConfig config;

        [Header("Colisão")]
        public LayerMask roadMask = ~0;

        void Start() => Generate();

        public void Generate()
        {
            if (path == null) path = GetComponentInParent<RacePath>();
            if (path == null || config == null)
            {
                Debug.LogWarning("[PropScatter] faltam RacePath ou PropScatterConfig.", this);
                return;
            }
            path.Rebuild();
            float length = path.TotalLength;
            if (length < 1f) return;

            float globalMul = config.densityMultiplier;
            if (Application.isMobilePlatform) globalMul *= config.mobileDensityScale;
            globalMul = Mathf.Max(0.01f, globalMul);

            var propsRoot = new GameObject("Props").transform;
            propsRoot.SetParent(transform, false);
            if (config.bands != null)
                for (int bi = 0; bi < config.bands.Length; bi++)
                    ScatterBand(config.bands[bi], bi, globalMul, length, propsRoot);

            var bldRoot = new GameObject("Buildings").transform;
            bldRoot.SetParent(transform, false);
            if (config.buildingRows != null)
                for (int ri = 0; ri < config.buildingRows.Length; ri++)
                    ScatterBuildings(config.buildingRows[ri], ri, length, bldRoot);
        }

        // ─── Props laterais ──────────────────────────────────────────────────────
        void ScatterBand(PropScatterConfig.Band band, int bandIndex, float globalMul, float length, Transform parent)
        {
            if (band == null) return;
            var rng     = new System.Random(config.seed ^ (bandIndex * 0x6B43));
            float spacing = band.baseSpacing / Mathf.Max(0.01f, globalMul * band.densityScale);
            spacing = Mathf.Max(4f, spacing);

            for (float d = spacing; d < length; d += spacing)
            {
                Vector3 c       = path.PointAtDistance(d);
                Vector3 forward = path.DirectionAtDistance(d);
                Vector3 right   = Vector3.Cross(Vector3.up, forward).normalized;

                int sides = band.bothSides ? 2 : 1;
                for (int s = 0; s < sides; s++)
                {
                    int   side    = s == 0 ? -1 : 1;
                    float lat     = Mathf.Lerp(band.lateralMin, band.lateralMax, (float)rng.NextDouble());
                    Vector3 basePos = c + right * (side * lat);
                    if (!SnapToSurface(ref basePos)) continue;
                    Quaternion rot = OrientFor(band.kind, right, side, rng);
                    BuildProp(band, basePos, rot, parent);
                }
            }
        }

        // Estruturas (poste, parada) viram para a pista; orgânicos giram aleatório.
        static Quaternion OrientFor(PropScatterConfig.Kind kind, Vector3 right, int side, System.Random rng)
        {
            // Direção horizontal do prop em direção ao centro da pista.
            Vector3 toRoad = (-side * right).normalized;
            switch (kind)
            {
                case PropScatterConfig.Kind.Post:
                    // Braço da luminária (local +X) aponta para a pista.
                    return Quaternion.LookRotation(toRoad, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
                case PropScatterConfig.Kind.BusStop:
                    // Abertura (local +Z) voltada para a pista; corpo paralelo à via.
                    return Quaternion.LookRotation(toRoad, Vector3.up);
                default: // Tree, Bin — variação natural
                    return Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
        }

        void BuildProp(PropScatterConfig.Band band, Vector3 pos, Quaternion rot, Transform parent)
        {
            var prefab = PrefabFor(band.kind);
            if (prefab != null)
            {
                var go = Instantiate(prefab, pos, rot, parent);
                if (!band.breakable)
                {
                    var bp = go.GetComponent<BreakableProp>();
                    if (bp != null) Destroy(bp);
                    var col = go.GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                }
                return;
            }
            BuildPropProcedural(band.kind, pos, rot, band.breakable, parent);
        }

        GameObject PrefabFor(PropScatterConfig.Kind kind) => kind switch
        {
            PropScatterConfig.Kind.Post    => gamePrefabs?.propPost,
            PropScatterConfig.Kind.Tree    => gamePrefabs?.propTree,
            PropScatterConfig.Kind.Bin     => gamePrefabs?.propBin,
            PropScatterConfig.Kind.BusStop => gamePrefabs?.propBusStop,
            _                              => null,
        };

        void BuildPropProcedural(PropScatterConfig.Kind kind, Vector3 pos, Quaternion rot, bool breakable, Transform parent)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(pos, rot);

            Vector3 colSize; Vector3 colCenter;
            switch (kind)
            {
                case PropScatterConfig.Kind.Tree:
                    colSize = new Vector3(2f, 5f, 2f); colCenter = new Vector3(0f, 2.5f, 0f);
                    Cyl(go.transform, new Vector3(0f, 1f, 0f), 0.5f, 2f, new Color(0.4f, 0.27f, 0.15f));
                    Sphere(go.transform, new Vector3(0f, 3f, 0f), 2.4f, new Color(0.2f, 0.5f, 0.2f));
                    break;
                case PropScatterConfig.Kind.Bin:
                    colSize = new Vector3(0.8f, 1.2f, 0.8f); colCenter = new Vector3(0f, 0.6f, 0f);
                    Box(go.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.7f, 1.2f, 0.7f), new Color(0.3f, 0.35f, 0.3f));
                    break;
                case PropScatterConfig.Kind.BusStop:
                    colSize = new Vector3(3f, 2.6f, 1.4f); colCenter = new Vector3(0f, 1.3f, 0f);
                    Box(go.transform, new Vector3(0f, 2.5f, 0f),    new Vector3(3f,   0.2f, 1.4f), new Color(0.3f, 0.4f, 0.6f));
                    Box(go.transform, new Vector3(-1.3f, 1.1f, 0f), new Vector3(0.2f, 2.2f, 1.2f), new Color(0.5f, 0.5f, 0.55f));
                    Box(go.transform, new Vector3( 1.3f, 1.1f, 0f), new Vector3(0.2f, 2.2f, 1.2f), new Color(0.5f, 0.5f, 0.55f));
                    break;
                default: // Post
                    colSize = new Vector3(0.6f, 4f, 0.6f); colCenter = new Vector3(0f, 2f, 0f);
                    Cyl(go.transform, new Vector3(0f, 2f, 0f), 0.18f, 4f, new Color(0.6f, 0.6f, 0.62f));
                    Box(go.transform, new Vector3(0.5f, 3.8f, 0f), new Vector3(1.1f, 0.18f, 0.18f), new Color(0.6f, 0.6f, 0.62f));
                    break;
            }

            if (breakable)
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = colSize; box.center = colCenter;
                go.AddComponent<BreakableProp>();
            }
        }

        // ─── Edificações ─────────────────────────────────────────────────────────
        void ScatterBuildings(PropScatterConfig.BuildingRow row, int rowIndex, float length, Transform parent)
        {
            if (row == null) return;
            var rng = new System.Random(config.seed ^ (0x1234 + rowIndex * 0x99));
            float spacing = Mathf.Max(8f, row.spacing);

            for (float d = spacing * 0.5f; d < length; d += spacing)
            {
                Vector3 c       = path.PointAtDistance(d);
                Vector3 forward = path.DirectionAtDistance(d);
                Vector3 right   = Vector3.Cross(Vector3.up, forward).normalized;
                foreach (int side in new[] { -1, 1 })
                {
                    float lat     = row.lateral + (float)rng.NextDouble() * 6f;
                    Vector3 basePos = c + right * (side * lat);
                    if (!SnapToSurface(ref basePos)) basePos.y = c.y;

                    float h     = Mathf.Lerp(row.heightRange.x, row.heightRange.y, (float)rng.NextDouble());
                    float w     = Mathf.Lerp(row.widthRange.x,  row.widthRange.y,  (float)rng.NextDouble());
                    float depth = w * Mathf.Lerp(0.7f, 1.3f, (float)rng.NextDouble());
                    // Fachada paralela à via (frente para a pista) + leve desalinhamento.
                    float jitter = ((float)rng.NextDouble() - 0.5f) * 12f;
                    Quaternion rot = Quaternion.LookRotation(-side * right, Vector3.up)
                                   * Quaternion.Euler(0f, jitter, 0f);

                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = "Building";
                    b.transform.SetParent(parent);
                    b.transform.SetPositionAndRotation(basePos + Vector3.up * (h * 0.5f), rot);
                    b.transform.localScale = new Vector3(w, h, depth);
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    ApplyColor(b, row.color * Mathf.Lerp(0.85f, 1.1f, (float)rng.NextDouble()));
                }
            }
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────
        bool SnapToSurface(ref Vector3 pos)
        {
            if (Physics.Raycast(pos + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f,
                                roadMask, QueryTriggerInteraction.Ignore))
            {
                pos = hit.point;
                return true;
            }
            return false;
        }

        static void Box(Transform parent, Vector3 localPos, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            ApplyColor(go, color);
        }

        static void Cyl(Transform parent, Vector3 localPos, float radius, float height, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            ApplyColor(go, color);
        }

        static void Sphere(Transform parent, Vector3 localPos, float diameter, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = Vector3.one * diameter;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            ApplyColor(go, color);
        }

        static readonly Dictionary<int, Material> _matCache = new();

        static void ApplyColor(GameObject go, Color color)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            int key = (Mathf.RoundToInt(color.r * 20f) << 16)
                    ^ (Mathf.RoundToInt(color.g * 20f) << 8)
                    ^  Mathf.RoundToInt(color.b * 20f);
            if (!_matCache.TryGetValue(key, out var mat) || mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color"))     mat.SetColor("_Color", color);
                mat.enableInstancing = true;
                _matCache[key] = mat;
            }
            rend.sharedMaterial = mat;
        }
    }
}
