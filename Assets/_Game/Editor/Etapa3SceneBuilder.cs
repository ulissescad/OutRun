#if UNITY_EDITOR
// Builder da Etapa 3 — "Corrida jogável".
// Monta Scene_Race: percurso em S por waypoints, checkpoints com timer regressivo
// (estilo OutRun), linha de chegada, RIVAL rubber-band e HUD de corrida.
// Reusa o núcleo do feel (mesmo carro da Etapa 1). Só primitivas, sem arte.
//
// Uso: menu  OutRun → Etapa 3 - Build Cena de Corrida  (idempotente).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using OutRunGame.Core;
using OutRunGame.Vehicle;
using OutRunGame.Input;
using OutRunGame.CameraRig;
using OutRunGame.UI;
using OutRunGame.GameLoop;
using OutRunGame.Track;

namespace OutRunGame.EditorTools
{
    public static class Etapa3SceneBuilder
    {
        const string GameDir    = "Assets/_Game";
        const string ConfigPath = GameDir + "/Config/GameConfig.asset";
        const string ScenePath  = GameDir + "/Scenes/Scene_Race.unity";

        const int StageIndex = 0;  // estágio a montar (Etapa 6 vai variar isso)
        const int GateCount  = 8;  // checkpoints distribuídos por distância (último = chegada)

        // ─── Rebuilds parciais (cena aberta) ─────────────────────────────────────
        [MenuItem("OutRun/Rebuild/Pista (Road)")]
        static void RebuildRoad()
        {
            var rr = Object.FindFirstObjectByType<RoadRibbon>();
            if (rr == null) { Debug.LogWarning("[Rebuild] RoadRibbon não encontrado na cena."); return; }
            rr.Generate();
            EditorUtility.SetDirty(rr.gameObject);
            EditorSceneManager.MarkSceneDirty(rr.gameObject.scene);
            Debug.Log("[Rebuild] Road regenerado.");
        }

        [MenuItem("OutRun/Rebuild/Waypoints (RacePath)")]
        static void RebuildRacePath()
        {
            var racePath = Object.FindFirstObjectByType<RacePath>();
            if (racePath == null) { Debug.LogWarning("[Rebuild] RacePath não encontrado na cena."); return; }
            for (int i = racePath.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(racePath.transform.GetChild(i).gameObject);
            var prefabs = AssetDatabase.LoadAssetAtPath<GamePrefabs>(PrefabFactory.PrefabsPath);
            var pts = TrackLayout.Generate(StageIndex, prefabs?.trackLayoutConfig, out _);
            for (int i = 0; i < pts.Count; i++)
            {
                var wp = new GameObject($"WP_{i}");
                wp.transform.SetParent(racePath.transform);
                wp.transform.position = pts[i];
            }
            racePath.Rebuild();
            EditorUtility.SetDirty(racePath.gameObject);
            EditorSceneManager.MarkSceneDirty(racePath.gameObject.scene);
            Debug.Log($"[Rebuild] RacePath regenerado ({racePath.TotalLength:0} m).");
        }

        [MenuItem("OutRun/Rebuild/Geometria da pista (Waypoints + Road)")]
        static void RebuildTrackGeometry()
        {
            RebuildRacePath();
            RebuildRoad();
            Debug.Log("[Rebuild] Geometria da pista regenerada na cena atual.");
        }

        // ─── Build completo (nova cena) ───────────────────────────────────────────
        [MenuItem("OutRun/Etapa 3 - Build Cena de Corrida")]
        public static void Build()
        {
            // Garante que todos os prefabs existam antes de montar a cena
            var prefabs = PrefabFactory.EnsureAll();
            var config  = GetOrCreateConfig();
            var scene   = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();

            // Eixo do estágio: retas + curvas projetadas, com ≥3 zonas de drift.
            var pts = TrackLayout.Generate(StageIndex, prefabs?.trackLayoutConfig, out var driftZones);

            var path = CreateRacePath(pts, prefabs);
            var racePath = path.GetComponent<RacePath>();
            racePath.Rebuild(); // popula a polilinha fina já no editor (gates por distância)

            CreateRoad(racePath, prefabs);
            CreateProps(racePath, prefabs);
            var checkpoints = CreateGates(racePath, prefabs, GateCount);

            Vector3    startDir   = racePath.DirectionAtDistance(0f);
            Quaternion startRot   = Quaternion.LookRotation(startDir, Vector3.up);
            Vector3    startRight = Vector3.Cross(Vector3.up, startDir).normalized;
            Vector3    startPos   = racePath.PointAtStart;
            var car   = CreatePlayerCar(config, prefabs, startPos + startRight * 4f + Vector3.up * 1f, startRot);
            var rival = CreateRival(prefabs, startPos + startRight * 4f, startRot);

            CreateTraffic(racePath, car.GetComponent<ArcadeCarController>(), prefabs);

            var off = new GameObject("OffTrack").AddComponent<OffTrackSlowdown>();
            off.path   = racePath;
            off.car    = car.GetComponent<ArcadeCarController>();
            off.config = prefabs?.roadConfig;

            CreateCamera(car, prefabs);
            CreateControlCanvas(car.GetComponent<TouchInputProvider>());

            var mgrGo = new GameObject("RaceManager");
            var timer = mgrGo.AddComponent<LapTimer>();
            timer.config = prefabs?.raceConfig;
            var race  = mgrGo.AddComponent<RaceManager>();
            race.player      = car.GetComponent<ArcadeCarController>();
            race.rival       = rival.GetComponent<RivalController>();
            race.timer       = timer;
            race.checkpoints = checkpoints;
            race.path        = racePath;

            var hud = mgrGo.AddComponent<RaceHUD>();
            hud.race  = race;
            hud.timer = timer;

            var rivalCtl = rival.GetComponent<RivalController>();
            rivalCtl.path   = racePath;
            rivalCtl.player = car.GetComponent<ArcadeCarController>();
            rivalCtl.config = prefabs?.raceConfig;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log($"[Etapa3] Cena de corrida montada em {ScenePath} " +
                      $"({racePath.TotalLength:0} m, {driftZones.Count} zonas de drift). Dê Play. " +
                      "Vença o rival até a chegada antes do tempo zerar. R reinicia.");
            EditorUtility.DisplayDialog("Etapa 3 + 4",
                "Cena de Corrida (com tráfego) criada e salva.\n\nAbra Scene_Race e dê Play.\n\n" +
                "Cruze os checkpoints (somam tempo), desvie do tráfego (bater = perde\n" +
                "velocidade), arranque postes, chegue à frente do rival.\n" +
                "Tempo zerou = game over. R reinicia.",
                "Beleza");
        }

        // ─── Trajeto ─────────────────────────────────────────────────────────────
        static GameObject CreateRacePath(List<Vector3> pts, GamePrefabs prefabs)
        {
            var root = new GameObject("RacePath");
            for (int i = 0; i < pts.Count; i++)
            {
                var wp = new GameObject($"WP_{i}");
                wp.transform.SetParent(root.transform);
                wp.transform.position = pts[i];
            }
            root.AddComponent<RacePath>().roadConfig = prefabs?.roadConfig;
            return root;
        }

        // Portões distribuídos por DISTÂNCIA (independe da densidade de waypoints).
        // Último = chegada. Posição/direção lidas direto da spline já reconstruída.
        static Checkpoint[] CreateGates(RacePath path, GamePrefabs prefabs, int count)
        {
            var gates     = new List<Checkpoint>();
            var gatesRoot = new GameObject("Gates");
            float length  = path.TotalLength;

            for (int g = 1; g <= count; g++)
            {
                bool  isFinish = g == count;
                float d        = length * (g / (float)count);
                if (isFinish) d = Mathf.Max(0f, length - 1f); // dentro da malha

                Vector3 pos = path.PointAtDistance(d);
                Vector3 dir = path.DirectionAtDistance(d);
                var gate = CreateGate(pos, dir, g - 1, isFinish, prefabs);
                gate.transform.SetParent(gatesRoot.transform);
                gates.Add(gate.GetComponent<Checkpoint>());
            }
            return gates.ToArray();
        }

        static GameObject CreateGate(Vector3 pos, Vector3 dir, int order, bool isFinish, GamePrefabs prefabs)
        {
            var prefab = isFinish ? prefabs?.finishGate : prefabs?.checkpointGate;
            GameObject gate;

            if (prefab != null)
            {
                gate = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                gate.name = isFinish ? "Finish" : $"Checkpoint_{order}";
                gate.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir, Vector3.up));
                gate.GetComponent<Checkpoint>().order = order;
                return gate;
            }

            // Fallback: criação inline
            gate = new GameObject(isFinish ? "Finish" : $"Checkpoint_{order}");
            gate.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir, Vector3.up));
            var trigger = gate.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size   = new Vector3(20f, 6f, 1.5f);
            trigger.center = new Vector3(0f, 3f, 0f);
            var cp = gate.AddComponent<Checkpoint>();
            cp.order = order; cp.isFinish = isFinish; cp.timeBonus = isFinish ? 0f : 8f;
            Color col = isFinish ? new Color(0.4f, 1f, 0.5f) : new Color(0.3f, 0.6f, 1f);
            MakeBeam(gate.transform, new Vector3(-9f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), col);
            MakeBeam(gate.transform, new Vector3( 9f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), col);
            MakeBeam(gate.transform, new Vector3( 0f, 6f, 0f), new Vector3(18.5f, 0.6f, 0.5f), col);
            return gate;
        }

        static void MakeBeam(Transform parent, Vector3 localPos, Vector3 size, Color color)
        {
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = localPos;
            beam.transform.localScale    = size;
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            ApplyColor(beam, color);
        }

        // ─── Mundo ───────────────────────────────────────────────────────────────
        static void CreateLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void CreateRoad(RacePath path, GamePrefabs prefabs)
        {
            var go = new GameObject("Road");
            var rr = go.AddComponent<RoadRibbon>();
            rr.path   = path;
            rr.config = prefabs?.roadConfig;
        }

        static void CreateProps(RacePath path, GamePrefabs prefabs)
        {
            var go = new GameObject("PropScatter");
            var ps = go.AddComponent<PropScatter>();
            ps.path        = path;
            ps.gamePrefabs = prefabs;
            ps.config      = prefabs?.propScatterConfig;
        }

        // ─── Carro do jogador ─────────────────────────────────────────────────────
        static GameObject CreatePlayerCar(GameConfig config, GamePrefabs prefabs, Vector3 pos, Quaternion rot)
        {
            GameObject car;
            if (prefabs?.playerCar != null)
            {
                car = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.playerCar);
                var ctrl  = car.GetComponent<ArcadeCarController>();
                var drift = car.GetComponent<DriftModule>();
                if (ctrl  != null && ctrl.config  == null) ctrl.config  = config;
                if (drift != null && drift.config == null) drift.config = config;
            }
            else
            {
                // Fallback inline
                car = new GameObject("PlayerCar"); car.tag = "Player";
                var rb = car.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
                var box = car.AddComponent<BoxCollider>();
                box.size = new Vector3(1.8f, 0.6f, 4f); box.center = new Vector3(0f, 0.3f, 0f);
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body"; body.transform.SetParent(car.transform);
                body.transform.localScale = new Vector3(1.8f, 0.6f, 4f);
                body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                Object.DestroyImmediate(body.GetComponent<BoxCollider>());
                ApplyColor(body, new Color(0.85f, 0.16f, 0.16f));
                var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
                nose.name = "Nose"; nose.transform.SetParent(body.transform);
                nose.transform.localScale = new Vector3(0.5f, 1.1f, 0.25f);
                nose.transform.localPosition = new Vector3(0f, 0.4f, 0.45f);
                Object.DestroyImmediate(nose.GetComponent<BoxCollider>());
                ApplyColor(nose, Color.white);
                car.AddComponent<KeyboardInputProvider>(); car.AddComponent<TouchInputProvider>();
                var ctrl = car.AddComponent<ArcadeCarController>(); ctrl.config = config; ctrl.body = body.transform;
                var drift = car.AddComponent<DriftModule>(); drift.config = config;
                car.AddComponent<DriftVisuals>();
            }
            car.transform.SetPositionAndRotation(pos, rot);
            return car;
        }

        static GameObject CreateRival(GamePrefabs prefabs, Vector3 pos, Quaternion rot)
        {
            GameObject rival;
            if (prefabs?.rivalCar != null)
            {
                rival = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.rivalCar);
            }
            else
            {
                rival = new GameObject("Rival");
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "RivalBody"; body.transform.SetParent(rival.transform);
                body.transform.localScale = new Vector3(1.8f, 0.6f, 4f);
                body.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                Object.DestroyImmediate(body.GetComponent<BoxCollider>());
                ApplyColor(body, new Color(0.95f, 0.65f, 0.1f));
                rival.AddComponent<RivalController>();
            }
            rival.transform.SetPositionAndRotation(pos, rot);
            return rival;
        }

        static void CreateTraffic(RacePath path, ArcadeCarController player, GamePrefabs prefabs)
        {
            var go = new GameObject("Traffic");
            var sp = go.AddComponent<TrafficSpawner>();
            sp.path        = path;
            sp.player      = player;
            sp.gamePrefabs = prefabs;
            sp.config      = prefabs?.trafficConfig;
        }

        // ─── Atribuição de configs a todos os componentes da cena ────────────────
        static void CreateCamera(GameObject car, GamePrefabs prefabs)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<Camera>().fieldOfView = 60f;
            go.AddComponent<AudioListener>();
            var follow = go.AddComponent<OutRunCamera>();
            follow.target = car.GetComponent<ArcadeCarController>();
            follow.config = prefabs?.cameraConfig;
            go.transform.position = car.transform.position + new Vector3(0f, 3f, -6f);
        }

        // ─── UI de controle (botões) ─────────────────────────────────────────────
        static void CreateControlCanvas(TouchInputProvider provider)
        {
            EnsureEventSystem();
            var canvasGo = new GameObject("ControlCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); // paisagem
            scaler.matchWidthOrHeight = 0.5f;

            MakeButton(canvas.transform, provider, ButtonInputView.Action.Left,  "◄",
                new Vector2(0f, 0f), new Vector2(50f, 50f),   new Color(0.20f, 0.45f, 0.85f, 0.75f));
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Right, "►",
                new Vector2(0f, 0f), new Vector2(270f, 50f),  new Color(0.20f, 0.45f, 0.85f, 0.75f));
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Drift, "DRIFT",
                new Vector2(1f, 0f), new Vector2(-270f, 50f), new Color(0.85f, 0.55f, 0.15f, 0.75f));
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Brake, "FREIO",
                new Vector2(1f, 0f), new Vector2(-50f, 50f),  new Color(0.80f, 0.20f, 0.20f, 0.75f));
        }

        static void MakeButton(Transform parent, TouchInputProvider provider,
            ButtonInputView.Action action, string label, Vector2 anchor, Vector2 anchoredPos, Color color)
        {
            var go = new GameObject($"Btn_{action}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.sizeDelta = new Vector2(200f, 200f);
            rt.anchoredPosition = anchoredPos;
            go.GetComponent<Image>().color = color;

            var view = go.AddComponent<ButtonInputView>();
            view.provider = provider;
            view.action   = action;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<Text>();
            text.text = label; text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 48; text.color = Color.white; text.raycastTarget = false;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            // InputSystemUIInputModule (não StandaloneInputModule): entrega eventos de TOQUE
            // no Android com o Input System novo ativo. AssignDefaultActions liga point/click.
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
            go.AddComponent<UIInputBootstrap>(); // reforça as ações em runtime no device
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────
        static GameConfig GetOrCreateConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.maxSpeed = 66.6f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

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

        static void AddSceneToBuild(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
