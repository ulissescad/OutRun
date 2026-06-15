#if UNITY_EDITOR
// Congela o traçado da pista da cena aberta num asset TrackData reutilizável.
// Menu: OutRun → Track → Salvar pista atual como asset
//
// Captura os waypoints do RacePath da cena (exatamente o que você vê) e, quando o
// traçado ainda corresponde à saída procedural, também grava as zonas de drift.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using OutRunGame.Core;
using OutRunGame.GameLoop;

namespace OutRunGame.EditorTools
{
    public static class TrackBaker
    {
        const string TracksDir = "Assets/_Game/Tracks";
        const int    StageIndex = 0; // mesmo estágio que o Etapa3SceneBuilder monta

        [MenuItem("OutRun/Track/Salvar pista atual como asset")]
        public static void BakeCurrent()
        {
            var racePath = Object.FindFirstObjectByType<RacePath>();
            if (racePath == null)
            {
                EditorUtility.DisplayDialog("Bake de pista",
                    "Nenhum RacePath na cena aberta. Abra a Scene_Race primeiro.", "OK");
                return;
            }

            // Waypoints = os filhos do RacePath (o traçado exato que está na cena).
            var waypoints = new List<Vector3>();
            foreach (Transform child in racePath.transform)
                waypoints.Add(child.position);

            if (waypoints.Count < 2)
            {
                EditorUtility.DisplayDialog("Bake de pista",
                    "O RacePath tem menos de 2 waypoints — nada a salvar.", "OK");
                return;
            }

            // Zonas de drift: regenera o estágio procedural e usa as zonas SE o número de
            // waypoints bater (prova de que o traçado da cena não foi editado à mão).
            var prefabs = AssetDatabase.LoadAssetAtPath<GamePrefabs>(PrefabFactory.PrefabsPath);
            var procPts = TrackLayout.Generate(StageIndex, prefabs?.trackLayoutConfig, out var genZones);
            var drift = new List<TrackData.DriftZone>();
            string note = $"TrackLayout stage {StageIndex}, assado em {System.DateTime.Now:yyyy-MM-dd}";
            if (procPts.Count == waypoints.Count)
            {
                foreach (var z in genZones)
                    drift.Add(new TrackData.DriftZone { startDist = z.startDist, endDist = z.endDist });
            }
            else
            {
                note += " (waypoints editados à mão — zonas de drift não incluídas)";
                Debug.LogWarning("[TrackBaker] Waypoints da cena diferem da geração procedural; " +
                                 "zonas de drift não foram gravadas.");
            }

            racePath.Rebuild(); // garante TotalLength atualizado

            Directory.CreateDirectory(TracksDir);
            string path = EditorUtility.SaveFilePanelInProject(
                "Salvar pista como TrackData",
                $"Track_Stage{StageIndex}", "asset",
                "Escolha onde salvar o traçado congelado.", TracksDir);
            if (string.IsNullOrEmpty(path)) return; // cancelado

            var asset = AssetDatabase.LoadAssetAtPath<TrackData>(path);
            bool isNew = asset == null;
            if (isNew) asset = ScriptableObject.CreateInstance<TrackData>();

            asset.waypoints    = waypoints.ToArray();
            asset.driftZones   = drift.ToArray();
            asset.approxLength = racePath.TotalLength;
            asset.note         = note;

            if (isNew) AssetDatabase.CreateAsset(asset, path);
            else       EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            EditorGUIUtility.PingObject(asset);
            Debug.Log($"[TrackBaker] Pista salva em {path} " +
                      $"({waypoints.Count} waypoints, {drift.Count} zonas de drift, " +
                      $"{racePath.TotalLength:0} m).");
            EditorUtility.DisplayDialog("Bake de pista",
                $"Pista salva em:\n{path}\n\n{waypoints.Count} waypoints · " +
                $"{drift.Count} zonas de drift · {racePath.TotalLength:0} m\n\n" +
                "Para usá-la: atribua este asset ao campo 'Source Track' do RacePath.",
                "Beleza");
        }
    }
}
#endif
