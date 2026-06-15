#if UNITY_EDITOR
// Cria/atualiza todos os prefabs do jogo e o GamePrefabs.asset que os referencia.
// Menu: OutRun → Criar/Atualizar Prefabs
// Os builders (Etapa1, Etapa3) chamam EnsureAll() automaticamente se GamePrefabs.asset
// ainda não existir. Pode ser rodado a qualquer momento para regenerar os prefabs.

using System.IO;
using UnityEditor;
using UnityEngine;
using OutRunGame.Core;
using OutRunGame.Vehicle;
using OutRunGame.Input;
using OutRunGame.Track;
using OutRunGame.GameLoop;

namespace OutRunGame.EditorTools
{
    public static class PrefabFactory
    {
        public const string GameDir      = "Assets/_Game";
        const string MatDir      = GameDir + "/Materials";
        const string PrefabDir   = GameDir + "/Prefabs";
        const string PropDir     = PrefabDir + "/Props";
        const string ConfigPath  = GameDir + "/Config/GameConfig.asset";
        public const string PrefabsPath  = GameDir + "/Config/GamePrefabs.asset";
        const string TrafficCfgPath    = GameDir + "/Config/TrafficConfig.asset";
        const string PropCfgPath       = GameDir + "/Config/PropScatterConfig.asset";
        const string RoadCfgPath       = GameDir + "/Config/RoadConfig.asset";
        const string RaceCfgPath       = GameDir + "/Config/RaceConfig.asset";
        const string CameraCfgPath     = GameDir + "/Config/CameraConfig.asset";
        const string TrackLayoutCfgPath = GameDir + "/Config/TrackLayoutConfig.asset";

        // ─── Ponto de entrada do menu ─────────────────────────────────────────────
        [MenuItem("OutRun/Criar-Atualizar Prefabs")]
        public static void Build()
        {
            EnsureAll();
            EditorUtility.DisplayDialog("Prefabs",
                "Todos os prefabs criados/atualizados em\nAssets/_Game/Prefabs/\n\n" +
                "Materiais salvos em Assets/_Game/Materials/", "OK");
        }

        // ─── Chamado pelos builders para garantir que os prefabs existam ───────────
        public static GamePrefabs EnsureAll()
        {
            EnsureFolders();
            var config = GetOrCreateConfig();

            // Materiais salvos (GPU instancing habilitado nos props)
            var matCarRed    = Mat("Mat_Car_Player",      new Color(0.85f, 0.16f, 0.16f));
            var matCarWhite  = Mat("Mat_Car_Nose",        Color.white);
            var matCarOrange = Mat("Mat_Car_Rival",       new Color(0.95f, 0.65f, 0.1f));
            var matTrfBlue   = Mat("Mat_Traffic_Compact", new Color(0.3f,  0.7f,  0.9f));
            var matTrfGreen  = Mat("Mat_Traffic_Medium",  new Color(0.4f,  0.8f,  0.4f));
            var matTrfGrey   = Mat("Mat_Traffic_Large",   new Color(0.55f, 0.55f, 0.6f));
            var matCkpBlue   = Mat("Mat_Gate_Checkpoint", new Color(0.3f,  0.6f,  1.0f));
            var matFinGreen  = Mat("Mat_Gate_Finish",     new Color(0.4f,  1.0f,  0.5f));
            // Props: GPU instancing = true (várias instâncias, mesmo material → 1 draw call por tipo)
            var matPost      = Mat("Mat_Prop_Post",    new Color(0.6f,  0.6f,  0.62f), instanced: true);
            var matTrunk     = Mat("Mat_Prop_Trunk",   new Color(0.4f,  0.27f, 0.15f), instanced: true);
            var matTreeTop   = Mat("Mat_Prop_TreeTop", new Color(0.2f,  0.5f,  0.2f),  instanced: true);
            var matBin       = Mat("Mat_Prop_Bin",     new Color(0.3f,  0.35f, 0.3f),  instanced: true);
            var matBusRoof   = Mat("Mat_Prop_BusRoof", new Color(0.3f,  0.4f,  0.6f),  instanced: true);
            var matBusWall   = Mat("Mat_Prop_BusWall", new Color(0.5f,  0.5f,  0.55f), instanced: true);
            AssetDatabase.SaveAssets();

            // Prefabs
            var playerPrefab = BuildPlayerCar(config, matCarRed, matCarWhite);
            var rivalPrefab  = BuildRivalCar(matCarOrange);
            var trafC = BuildTrafficCar("TrafficCar_Compact", new Vector3(1.7f, 0.6f, 3.4f), matTrfBlue);
            var trafM = BuildTrafficCar("TrafficCar_Medium",  new Vector3(2.0f, 0.8f, 4.4f), matTrfGreen);
            var trafL = BuildTrafficCar("TrafficCar_Large",   new Vector3(2.5f, 1.3f, 7.0f), matTrfGrey);
            var cpGate  = BuildGate("CheckpointGate", false, matCkpBlue);
            var finGate = BuildGate("FinishGate",     true,  matFinGreen);
            var post    = BuildPropPost(matPost);
            var tree    = BuildPropTree(matTrunk, matTreeTop);
            var bin     = BuildPropBin(matBin);
            var bus     = BuildPropBusStop(matBusRoof, matBusWall);

            // Configs de tuning (criados uma vez, editados no Inspector)
            var trafficCfg = GetOrCreateAsset<TrafficConfig>(TrafficCfgPath);
            var propCfg    = GetOrCreateAsset<PropScatterConfig>(PropCfgPath);
            var roadCfg    = GetOrCreateAsset<RoadConfig>(RoadCfgPath);
            var raceCfg    = GetOrCreateAsset<RaceConfig>(RaceCfgPath);
            var cameraCfg  = GetOrCreateAsset<CameraConfig>(CameraCfgPath);
            var trackCfg   = GetOrCreateAsset<TrackLayoutConfig>(TrackLayoutCfgPath);

            // Materiais persistentes da pista: criados uma vez, nunca sobrescritos.
            // O usuário pode atribuir texturas/shaders e eles sobrevivem ao rebuild.
            var matAsp = MatPersistent("Mat_Road_Asphalt",  new Color(0.20f, 0.21f, 0.23f));
            var matSho = MatPersistent("Mat_Road_Shoulder", new Color(0.42f, 0.42f, 0.45f));
            var matGrs = MatPersistent("Mat_Road_Grass",    new Color(0.24f, 0.36f, 0.20f));
            if (roadCfg.matAsphalt  == null) { roadCfg.matAsphalt  = matAsp; EditorUtility.SetDirty(roadCfg); }
            if (roadCfg.matShoulder == null) { roadCfg.matShoulder = matSho; EditorUtility.SetDirty(roadCfg); }
            if (roadCfg.matGrass    == null) { roadCfg.matGrass    = matGrs; EditorUtility.SetDirty(roadCfg); }
            AssetDatabase.SaveAssets();

            // GamePrefabs.asset
            var gp = AssetDatabase.LoadAssetAtPath<GamePrefabs>(PrefabsPath);
            if (gp == null)
            {
                gp = ScriptableObject.CreateInstance<GamePrefabs>();
                AssetDatabase.CreateAsset(gp, PrefabsPath);
            }
            gp.playerCar      = playerPrefab;
            gp.rivalCar       = rivalPrefab;
            gp.trafficCompact = trafC;
            gp.trafficMedium  = trafM;
            gp.trafficLarge   = trafL;
            gp.checkpointGate = cpGate;
            gp.finishGate     = finGate;
            gp.propPost       = post;
            gp.propTree       = tree;
            gp.propBin        = bin;
            gp.propBusStop    = bus;
            gp.trafficConfig     = trafficCfg;
            gp.propScatterConfig = propCfg;
            gp.roadConfig        = roadCfg;
            gp.raceConfig        = raceCfg;
            gp.cameraConfig      = cameraCfg;
            gp.trackLayoutConfig = trackCfg;
            EditorUtility.SetDirty(gp);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return gp;
        }

        // ─── PlayerCar ───────────────────────────────────────────────────────────
        static GameObject BuildPlayerCar(GameConfig config, Material matBody, Material matNose)
        {
            var root = new GameObject("PlayerCar");
            root.tag = "Player";

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;

            var box = root.AddComponent<BoxCollider>();
            box.size   = new Vector3(1.8f, 0.6f, 4f);
            box.center = new Vector3(0f, 0.3f, 0f);

            root.AddComponent<KeyboardInputProvider>();
            root.AddComponent<TouchInputProvider>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localScale    = new Vector3(1.8f, 0.6f, 4f);
            body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = matBody;

            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            nose.transform.SetParent(body.transform);
            nose.transform.localScale    = new Vector3(0.5f, 1.1f, 0.25f);
            nose.transform.localPosition = new Vector3(0f, 0.4f, 0.45f);
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.GetComponent<Renderer>().sharedMaterial = matNose;

            var ctrl = root.AddComponent<ArcadeCarController>();
            ctrl.config = config;
            ctrl.body   = body.transform;

            var drift = root.AddComponent<DriftModule>();
            drift.config = config;

            root.AddComponent<DriftVisuals>();

            return Save(root, PrefabDir + "/PlayerCar.prefab");
        }

        // ─── RivalCar ────────────────────────────────────────────────────────────
        static GameObject BuildRivalCar(Material mat)
        {
            var root = new GameObject("Rival");

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "RivalBody";
            body.transform.SetParent(root.transform);
            body.transform.localScale    = new Vector3(1.8f, 0.6f, 4f);
            body.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = mat;

            root.AddComponent<RivalController>(); // path/player wired pelo builder

            return Save(root, PrefabDir + "/RivalCar.prefab");
        }

        // ─── TrafficCar (3 tamanhos) ─────────────────────────────────────────────
        static GameObject BuildTrafficCar(string name, Vector3 scale, Material mat)
        {
            var root = new GameObject(name);

            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size   = scale;
            box.center = new Vector3(0f, scale.y * 0.5f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localScale    = scale;
            body.transform.localPosition = new Vector3(0f, scale.y * 0.5f, 0f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = mat;

            root.AddComponent<TrafficCar>(); // Init() wired pelo TrafficSpawner em runtime

            return Save(root, PrefabDir + "/" + name + ".prefab");
        }

        // ─── Checkpoint / Finish Gate ─────────────────────────────────────────────
        static GameObject BuildGate(string name, bool isFinish, Material mat)
        {
            var root = new GameObject(name);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size   = new Vector3(20f, 6f, 1.5f);
            trigger.center = new Vector3(0f, 3f, 0f);

            var cp = root.AddComponent<Checkpoint>();
            cp.isFinish  = isFinish;
            cp.timeBonus = isFinish ? 0f : 8f;
            // cp.order preenchido pelo builder por instância

            // Vigas visuais marcadas como BatchingStatic (portões nunca se movem)
            Beam(root.transform, new Vector3(-9f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), mat);
            Beam(root.transform, new Vector3( 9f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f), mat);
            Beam(root.transform, new Vector3( 0f, 6f, 0f), new Vector3(18.5f, 0.6f, 0.5f), mat);

            // Root também estático (portão não se move)
            GameObjectUtility.SetStaticEditorFlags(root,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

            return Save(root, PrefabDir + "/" + name + ".prefab");
        }

        static void Beam(Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Beam";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        // ─── Props ────────────────────────────────────────────────────────────────
        static GameObject BuildPropPost(Material mat)
        {
            var root = PropRoot("Prop_Post", new Vector3(0.6f, 4f, 0.6f), new Vector3(0f, 2f, 0f));
            Cyl(root.transform, new Vector3(0f, 2f, 0f), 0.18f, 4f, mat);
            Box(root.transform, new Vector3(0.5f, 3.8f, 0f), new Vector3(1.1f, 0.18f, 0.18f), mat);
            return Save(root, PropDir + "/Prop_Post.prefab");
        }

        static GameObject BuildPropTree(Material matTrunk, Material matTop)
        {
            var root = PropRoot("Prop_Tree", new Vector3(2f, 5f, 2f), new Vector3(0f, 2.5f, 0f));
            Cyl(root.transform, new Vector3(0f, 1f, 0f), 0.5f, 2f, matTrunk);
            Sph(root.transform, new Vector3(0f, 3f, 0f), 2.4f, matTop);
            return Save(root, PropDir + "/Prop_Tree.prefab");
        }

        static GameObject BuildPropBin(Material mat)
        {
            var root = PropRoot("Prop_Bin", new Vector3(0.8f, 1.2f, 0.8f), new Vector3(0f, 0.6f, 0f));
            Box(root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.7f, 1.2f, 0.7f), mat);
            return Save(root, PropDir + "/Prop_Bin.prefab");
        }

        static GameObject BuildPropBusStop(Material matRoof, Material matWall)
        {
            var root = PropRoot("Prop_BusStop", new Vector3(3f, 2.6f, 1.4f), new Vector3(0f, 1.3f, 0f));
            Box(root.transform, new Vector3(0f, 2.5f, 0f),     new Vector3(3f,   0.2f, 1.4f), matRoof);
            Box(root.transform, new Vector3(-1.3f, 1.1f, 0f),  new Vector3(0.2f, 2.2f, 1.2f), matWall);
            Box(root.transform, new Vector3( 1.3f, 1.1f, 0f),  new Vector3(0.2f, 2.2f, 1.2f), matWall);
            return Save(root, PropDir + "/Prop_BusStop.prefab");
        }

        static GameObject PropRoot(string name, Vector3 colSize, Vector3 colCenter)
        {
            var root = new GameObject(name);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size   = colSize;
            box.center = colCenter;
            root.AddComponent<BreakableProp>();
            return root;
        }

        // ─── Helpers de primitivas ───────────────────────────────────────────────
        static void Box(Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void Cyl(Transform parent, Vector3 localPos, float radius, float height, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void Sph(Transform parent, Vector3 localPos, float diameter, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale    = Vector3.one * diameter;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // ─── Material helper ─────────────────────────────────────────────────────
        // Cria/atualiza material; sempre sobrescreve a cor (usado em props/carros/gates).
        static Material Mat(string name, Color color, bool instanced = false)
        {
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color", color);
            mat.enableInstancing = instanced;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Cria material SEM sobrescrever após a primeira criação — o usuário pode
        // aplicar texturas/shaders sem perder no próximo rebuild de prefabs.
        static Material MatPersistent(string name, Color defaultColor)
        {
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat; // preserva tudo que o usuário configurou
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", defaultColor);
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color", defaultColor);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // Salva o GameObject como prefab e destrói o temporário
        static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // Cria o asset se não existir; nunca sobrescreve (preserva ajustes do Inspector)
        static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolders()
        {
            foreach (var dir in new[] { GameDir + "/Config", MatDir, PrefabDir, PropDir })
                Directory.CreateDirectory(dir);
        }

        static GameConfig GetOrCreateConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.maxSpeed = 66.6f;
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }
    }
}
#endif
