using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Traçado de pista CONGELADO num asset: os waypoints (eixo) e as zonas de drift
    /// já resolvidos, independentes do gerador procedural. Serve para:
    ///   • preservar uma pista que você gostou mesmo que o TrackLayout mude depois;
    ///   • referenciar/versionar estágios (Etapa 6: loop de estágios);
    ///   • permitir ajuste manual fino dos waypoints sem rerodar o gerador.
    ///
    /// Gerado pelo menu OutRun → Track → Salvar pista atual como asset.
    /// Consumido por RacePath (campo sourceTrack).
    /// </summary>
    [CreateAssetMenu(fileName = "TrackData", menuName = "OutRun/Track Data")]
    public class TrackData : ScriptableObject
    {
        [System.Serializable]
        public struct DriftZone { public float startDist; public float endDist; }

        [Tooltip("Pontos de controle (waypoints) do eixo da pista, em ordem. " +
                 "RacePath os suaviza por Catmull-Rom.")]
        public Vector3[] waypoints;

        [Tooltip("Trechos (arc-length, em metros) marcados para drift.")]
        public DriftZone[] driftZones;

        [Tooltip("Comprimento aproximado (m) do traçado — informativo.")]
        public float approxLength;

        [TextArea]
        [Tooltip("Origem/observações (ex.: 'TrackLayout stage 0, assado em 2026-06-14').")]
        public string note;
    }
}
