#if UNITY_EDITOR
// Builder da Etapa 1 — "Cena de Feel jogável".
// Monta, do zero, uma cena dirigível usando APENAS o núcleo do feel migrado:
//   ArcadeCarController + DriftModule + OutRunCamera + input (teclado/toque) + GameConfig.
// Sem packs de arte: carro e props são primitivas (cubos).
//
// REQUIRED PACKAGES: URP (com.unity.render-pipelines.universal), UGUI (com.unity.ugui),
//                    Input System (com.unity.inputsystem) — todos já no projeto.
//
// Uso: menu  OutRun → Etapa 1 - Build Cena de Feel  (idempotente: recria a cena).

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

namespace OutRunGame.EditorTools
{
    public static class Etapa1SceneBuilder
    {
        const string GameDir    = "Assets/_Game";
        const string ConfigPath = GameDir + "/Config/GameConfig.asset";
        const string ScenePath  = GameDir + "/Scenes/Scene_Feel.unity";

        [MenuItem("OutRun/Etapa 1 - Build Cena de Feel")]
        public static void Build()
        {
            // Garante que os prefabs existam antes de montar a cena
            var prefabs = PrefabFactory.EnsureAll();
            var config  = GetOrCreateConfig();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            CreateGround();
            CreateSpeedReference();
            var car = CreateCar(config, prefabs);
            CreateCamera(car, prefabs);
            CreateControlCanvas(car.GetComponent<TouchInputProvider>());

            // Salva a cena e registra no Build Settings.
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Etapa1] Cena de feel montada e salva em {ScenePath}. Dê Play. " +
                      "Teclado: A/D ou ←/→ esterça, Shift = drift, Espaço = freio. " +
                      "No mobile use os botões na tela.");
            EditorUtility.DisplayDialog("Etapa 1",
                "Cena de Feel criada e salva.\n\nAbra Scene_Feel e dê Play.\n\n" +
                "Teclado: A/D ou ←/→ = esterçar, Shift = drift, Espaço = freio.",
                "Beleza");
        }

        // ─── GameConfig ────────────────────────────────────────────────────────
        static GameConfig GetOrCreateConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            var config = ScriptableObject.CreateInstance<GameConfig>();
            // Carro base do GDD: 240 km/h ≈ 66.6 m/s. Demais números ficam nos defaults
            // do GameConfig; afinação fina é a Etapa 2.
            config.maxSpeed = 66.6f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        // ─── Cena: luz, chão, referência de velocidade ───────────────────────────
        static void CreateLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static GameObject CreateGround()
        {
            // Plano 10x10m → escala 60 = 600m de lado. Tem MeshCollider (raycast de chão).
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            ApplyColor(ground, new Color(0.32f, 0.34f, 0.36f)); // asfalto cinza
            return ground;
        }

        // Postes-cubo nas duas beiras de um "corredor" central, espaçados em Z.
        // Servem só de referência visual para validar a SENSAÇÃO DE VELOCIDADE.
        static void CreateSpeedReference()
        {
            var root = new GameObject("SpeedReference");
            var postColor = new Color(0.85f, 0.78f, 0.30f);
            const int   count   = 22;
            const float spacing = 25f;     // m entre postes
            const float lateral = 8f;      // distância lateral do centro
            const float startZ  = -250f;   // dentro do chão (±300m)

            for (int i = 0; i < count; i++)
            {
                float z = startZ + i * spacing;
                foreach (int side in new[] { -1, 1 })
                {
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = $"Post_{i}_{(side < 0 ? "L" : "R")}";
                    post.transform.SetParent(root.transform);
                    post.transform.localScale = new Vector3(0.4f, 3f, 0.4f);
                    post.transform.position = new Vector3(side * lateral, 1.5f, z);
                    // Sem colisão nesta fase (referência visual apenas).
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                    ApplyColor(post, postColor);
                }
            }
        }

        // ─── Carro (instancia do prefab) ─────────────────────────────────────────
        static GameObject CreateCar(GameConfig config, GamePrefabs prefabs)
        {
            GameObject car;
            if (prefabs?.playerCar != null)
            {
                car = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.playerCar);
                // Config já está no prefab; só garante caso o asset tenha mudado
                var ctrl  = car.GetComponent<ArcadeCarController>();
                var drift = car.GetComponent<DriftModule>();
                if (ctrl  != null && ctrl.config  == null) ctrl.config  = config;
                if (drift != null && drift.config == null) drift.config = config;
            }
            else
            {
                // Fallback caso PrefabFactory ainda não tenha rodado
                car = CreateCarFallback(config);
            }

            car.transform.position = new Vector3(0f, 1f, -90f);

            // FeelDebugHUD é exclusivo da Etapa 1 (não entra no prefab)
            var hudCtrl  = car.GetComponent<ArcadeCarController>();
            var hudDrift = car.GetComponent<DriftModule>();
            var hud = car.AddComponent<FeelDebugHUD>();
            hud.car   = hudCtrl;
            hud.drift = hudDrift;

            return car;
        }

        static GameObject CreateCarFallback(GameConfig config)
        {
            var car = new GameObject("PlayerCar");
            car.tag = "Player";
            var rb = car.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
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
            car.AddComponent<KeyboardInputProvider>();
            car.AddComponent<TouchInputProvider>();
            var controller = car.AddComponent<ArcadeCarController>();
            controller.config = config; controller.body = body.transform;
            var drift = car.AddComponent<DriftModule>(); drift.config = config;
            car.AddComponent<DriftVisuals>();
            return car;
        }

        // ─── Câmera ──────────────────────────────────────────────────────────────
        static GameObject CreateCamera(GameObject car, GamePrefabs prefabs)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<Camera>().fieldOfView = 60f;
            go.AddComponent<AudioListener>();

            var follow = go.AddComponent<OutRunCamera>();
            follow.target  = car.GetComponent<ArcadeCarController>();
            follow.config  = prefabs?.cameraConfig;

            // Posição inicial atrás do carro (o LateUpdate ajusta a cada frame).
            go.transform.position = car.transform.position + new Vector3(0f, 3f, -6f);
            return go;
        }

        // ─── Canvas de controle (botões ◄ ► / Drift / Freio) ─────────────────────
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

            // Cantos inferiores: esquerda/direita à esquerda; drift/freio à direita.
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Left,
                "◄", new Vector2(0f, 0f), new Vector2(50f, 50f),
                new Color(0.20f, 0.45f, 0.85f, 0.75f));
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Right,
                "►", new Vector2(0f, 0f), new Vector2(270f, 50f),
                new Color(0.20f, 0.45f, 0.85f, 0.75f));
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Drift,
                "DRIFT", new Vector2(1f, 0f), new Vector2(-270f, 50f),
                new Color(0.85f, 0.55f, 0.15f, 0.75f));
            MakeButton(canvas.transform, provider, ButtonInputView.Action.Brake,
                "FREIO", new Vector2(1f, 0f), new Vector2(-50f, 50f),
                new Color(0.80f, 0.20f, 0.20f, 0.75f));
        }

        static void MakeButton(Transform parent, TouchInputProvider provider,
            ButtonInputView.Action action, string label, Vector2 anchor, Vector2 anchoredPos,
            Color color)
        {
            var go = new GameObject($"Btn_{action}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;                       // ancora no canto correspondente
            rt.sizeDelta = new Vector2(200f, 200f);
            rt.anchoredPosition = anchoredPos;

            var img = go.GetComponent<Image>();
            img.color = color;                        // raycast target = true por padrão

            var view = go.AddComponent<ButtonInputView>();
            view.provider = provider;
            view.action   = action;

            // Rótulo
            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 48;
            text.color = Color.white;
            text.raycastTarget = false;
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
        static void ApplyColor(GameObject go, Color color)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            // URP usa _BaseColor; Built-in usa _Color. Setar ambos é seguro.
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
