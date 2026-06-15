using System.Collections.Generic;
using UnityEngine;
using OutRunGame.Core;

namespace OutRunGame.GameLoop
{
    /// <summary>
    /// Trajeto da corrida como polilinha (lista de pontos em ordem). Serve para:
    ///   • o rival e o tráfego seguirem o percurso (PointAtDistance / DirectionAtDistance);
    ///   • ranquear posições comparando "distância ao longo do trajeto" (DistanceAlong).
    ///
    /// Os pontos vêm dos filhos deste GameObject (um Transform por waypoint, em ordem),
    /// suavizados por Catmull-Rom. A densidade da polilinha fina é por COMPRIMENTO DE ARCO
    /// (fineStep), então independe de quão espaçados estão os waypoints — previsível e enxuto.
    ///
    /// Lookups por distância usam BUSCA BINÁRIA (O(log n)): tráfego e rival consultam o path
    /// todo frame, então isso mantém o custo baixo mesmo com pista longa.
    /// </summary>
    public class RacePath : MonoBehaviour
    {
        [Header("Config (RoadConfig.asset)")]
        public RoadConfig roadConfig;
        [Tooltip("Comprimento alvo (m) de cada segmento da polilinha fina. Fallback se " +
                 "roadConfig não estiver atribuído.")]
        public float fineStep = 4f;

        [Header("Fonte do traçado (opcional)")]
        [Tooltip("Se atribuído, os waypoints vêm deste asset CONGELADO em vez dos filhos. " +
                 "Imune a mudanças no gerador procedural. Vazio = usa os Transforms filhos.")]
        public TrackData sourceTrack;

        readonly List<Vector3> _pts = new(); // polilinha FINA já suavizada
        readonly List<float>   _cum = new(); // distância acumulada até cada ponto fino

        public float TotalLength { get; private set; }
        public int   Count => _pts.Count;

        void Awake() => Rebuild();

        /// <summary>
        /// Lê os waypoints (filhos) como pontos de controle e gera uma polilinha FINA
        /// suavizada por Catmull-Rom. Cada segmento de controle é subdividido por
        /// comprimento de arco (fineStep), garantindo densidade uniforme.
        /// </summary>
        public void Rebuild()
        {
            _pts.Clear();
            _cum.Clear();

            var ctrl = new List<Vector3>();
            if (sourceTrack != null && sourceTrack.waypoints != null && sourceTrack.waypoints.Length >= 2)
                ctrl.AddRange(sourceTrack.waypoints); // traçado congelado do asset
            else
                foreach (Transform child in transform)
                    ctrl.Add(child.position);

            if (ctrl.Count < 2)
            {
                _pts.AddRange(ctrl);
            }
            else
            {
                float step = Mathf.Max(0.5f, roadConfig != null ? roadConfig.fineStep : fineStep);
                int last = ctrl.Count - 1;
                for (int i = 0; i < last; i++)
                {
                    Vector3 p0 = ctrl[Mathf.Max(i - 1, 0)];
                    Vector3 p1 = ctrl[i];
                    Vector3 p2 = ctrl[i + 1];
                    Vector3 p3 = ctrl[Mathf.Min(i + 2, last)];

                    // Subdivisões por comprimento de arco (aprox. pela corda do segmento).
                    float chord = Vector3.Distance(p1, p2);
                    int steps = Mathf.Clamp(Mathf.CeilToInt(chord / step), 1, 64);
                    for (int k = 0; k < steps; k++)
                        _pts.Add(CatmullRom(p0, p1, p2, p3, k / (float)steps));
                }
                _pts.Add(ctrl[last]); // garante o último ponto exato
            }

            float acc = 0f;
            for (int i = 0; i < _pts.Count; i++)
            {
                if (i > 0) acc += Vector3.Distance(_pts[i - 1], _pts[i]);
                _cum.Add(acc);
            }
            TotalLength = acc;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public Vector3 PointAtStart => _pts.Count > 0 ? _pts[0] : transform.position;

        // Índice i (1..Count-1) do segmento que contém 'dist': _cum[i-1] <= dist <= _cum[i].
        int SegmentIndex(float dist)
        {
            int lo = 1, hi = _pts.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (_cum[mid] < dist) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        /// <summary>Ponto no trajeto a uma distância (arc-length) do início. O(log n).</summary>
        public Vector3 PointAtDistance(float dist)
        {
            if (_pts.Count == 0) return transform.position;
            if (_pts.Count == 1) return _pts[0];
            dist = Mathf.Clamp(dist, 0f, TotalLength);

            int i = SegmentIndex(dist);
            float segLen = _cum[i] - _cum[i - 1];
            float t = segLen > 1e-4f ? (dist - _cum[i - 1]) / segLen : 0f;
            return Vector3.Lerp(_pts[i - 1], _pts[i], t);
        }

        /// <summary>
        /// Direção (horizontal, normalizada) na distância dada, por DIFERENÇA CENTRAL —
        /// tangente suave que não "facetada" nas junções de segmento. O(log n).
        /// </summary>
        public Vector3 DirectionAtDistance(float dist)
        {
            if (_pts.Count < 2) return transform.forward;
            const float h = 2f;
            Vector3 a = PointAtDistance(Mathf.Max(0f, dist - h));
            Vector3 b = PointAtDistance(Mathf.Min(TotalLength, dist + h));
            Vector3 d = b - a;
            d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : transform.forward;
        }

        /// <summary>
        /// Projeta uma posição no trajeto e devolve a distância (arc-length) do início
        /// até o ponto projetado. Usado para ranquear jogador × rival. O(n).
        /// </summary>
        public float DistanceAlong(Vector3 worldPos)
        {
            if (_pts.Count < 2) return 0f;
            float bestDist = 0f;
            float bestSqr  = float.MaxValue;

            for (int i = 1; i < _pts.Count; i++)
            {
                Vector3 a = _pts[i - 1], b = _pts[i];
                Vector3 ab = b - a;
                float segLenSqr = ab.sqrMagnitude;
                float t = segLenSqr > 1e-6f
                    ? Mathf.Clamp01(Vector3.Dot(worldPos - a, ab) / segLenSqr)
                    : 0f;
                Vector3 proj = a + ab * t;
                float sqr = (worldPos - proj).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr  = sqr;
                    bestDist = _cum[i - 1] + Mathf.Sqrt(segLenSqr) * t;
                }
            }
            return bestDist;
        }

        void OnDrawGizmos()
        {
            // Desenha a partir dos filhos (mesmo fora de Play).
            Gizmos.color = Color.cyan;
            Transform prev = null;
            foreach (Transform child in transform)
            {
                Gizmos.DrawWireSphere(child.position, 1.5f);
                if (prev != null) Gizmos.DrawLine(prev.position, child.position);
                prev = child;
            }
        }
    }
}
