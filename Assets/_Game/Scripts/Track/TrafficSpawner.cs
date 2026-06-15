using System.Collections.Generic;
using UnityEngine;
using OutRunGame.Core;
using OutRunGame.GameLoop;
using OutRunGame.Vehicle;

namespace OutRunGame.Track
{
    /// <summary>
    /// Cria o tráfego em 4 faixas ao longo do RacePath usando parâmetros de TrafficConfig
    /// (asset persistente — não perde ajustes no rebuild).
    /// </summary>
    public class TrafficSpawner : MonoBehaviour
    {
        [Header("Referências")]
        public RacePath path;
        public ArcadeCarController player;
        public GamePrefabs gamePrefabs;

        [Header("Config (TrafficConfig.asset)")]
        public TrafficConfig config;

        readonly List<TrafficCar> _cars = new();
        System.Random _rng;

        void Start()
        {
            if (path == null || config == null) return;
            if (config.lanes == null || config.lanes.Length == 0) return;
            _rng = new System.Random(12345);

            float usable = Mathf.Max(1f, path.TotalLength - config.startClearance);

            for (int i = 0; i < config.carCount; i++)
            {
                int laneIdx = i % config.lanes.Length;
                var lane    = config.lanes[laneIdx];

                float t    = (i / (float)config.carCount) + (float)_rng.NextDouble() * (0.5f / config.carCount);
                float dist = config.startClearance + Mathf.Repeat(t, 1f) * usable;

                var car = CreateCar(out float cruise);
                _cars.Add(car);
                car.config = config;
                car.Init(path, _cars, laneIdx, lane.offset, lane.dir, cruise, dist);
            }
        }

        TrafficCar CreateCar(out float cruise)
        {
            var size = (TrafficCar.Size)_rng.Next(3);
            cruise = config.CruiseFor((int)size);

            var prefab = PrefabFor(size);
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab);
                go.name = $"Traffic_{size}";
                return go.GetComponent<TrafficCar>();
            }

            // Fallback procedural
            var (scale, color) = VisualFor(size);
            var fallback = new GameObject($"Traffic_{size}");
            var box = fallback.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size   = scale;
            box.center = new Vector3(0f, scale.y * 0.5f, 0f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(fallback.transform, false);
            body.transform.localScale    = scale;
            body.transform.localPosition = new Vector3(0f, scale.y * 0.5f, 0f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            ApplyColor(body, color);
            return fallback.AddComponent<TrafficCar>();
        }

        GameObject PrefabFor(TrafficCar.Size size) => size switch
        {
            TrafficCar.Size.Compact => gamePrefabs?.trafficCompact,
            TrafficCar.Size.Medium  => gamePrefabs?.trafficMedium,
            _                       => gamePrefabs?.trafficLarge,
        };

        static (Vector3 scale, Color color) VisualFor(TrafficCar.Size size) => size switch
        {
            TrafficCar.Size.Compact => (new Vector3(1.7f, 0.6f, 3.4f), new Color(0.3f,  0.7f,  0.9f)),
            TrafficCar.Size.Medium  => (new Vector3(2.0f, 0.8f, 4.4f), new Color(0.4f,  0.8f,  0.4f)),
            _                       => (new Vector3(2.5f, 1.3f, 7.0f), new Color(0.55f, 0.55f, 0.6f)),
        };

        static void ApplyColor(GameObject go, Color color)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color", color);
            rend.sharedMaterial = mat;
        }
    }
}
