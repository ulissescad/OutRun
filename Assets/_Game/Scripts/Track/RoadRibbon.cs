using System.Collections.Generic;
using UnityEngine;
using OutRunGame.Core;
using OutRunGame.GameLoop;

namespace OutRunGame.Track
{
    /// <summary>
    /// Gera a malha da pista seguindo o RacePath: 4 lanes + acostamentos + grama +
    /// marcações + banking. Parâmetros vêm de RoadConfig (asset persistente).
    ///
    /// REQUIRED PACKAGES: URP.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class RoadRibbon : MonoBehaviour
    {
        [Header("Referências")]
        public RacePath path;

        [Header("Config (RoadConfig.asset)")]
        public RoadConfig config;

        void Awake() => Generate();

        public void Generate()
        {
            if (path == null) path = GetComponentInParent<RacePath>();
            if (path == null || config == null)
            {
                Debug.LogWarning("[RoadRibbon] faltam RacePath ou RoadConfig.", this);
                return;
            }
            path.Rebuild();
            float length = path.TotalLength;
            if (length < 1f) return;

            int segs = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Max(0.5f, config.sampleStep)));
            int n = segs + 1;

            var center = new Vector3[n];
            var rightF = new Vector3[n];
            var dir    = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float d   = Mathf.Min(length, i * (length / segs));
                center[i] = path.PointAtDistance(d);
                dir[i]    = path.DirectionAtDistance(d);
                rightF[i] = Vector3.Cross(Vector3.up, dir[i]).normalized;
            }

            var bank = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, n - 1);
                Vector3 da = Flatten(dir[a]), db = Flatten(dir[b]);
                float seg    = Mathf.Max(1f, Vector3.Distance(center[a], center[b]));
                float signed = Vector3.SignedAngle(da, db, Vector3.up);
                float rate   = signed / seg;
                bank[i] = Mathf.Clamp(rate * config.bankFactor, -config.maxBank, config.maxBank);
            }
            // Suaviza por JANELA DE DISTÂNCIA: o bank entra/sai numa rampa longa (~bankSmoothMeters),
            // evitando que seções vizinhas fiquem roladas em ângulos muito diferentes (torção).
            // Duas passadas → kernel triangular (pontas mais macias).
            int radius = Mathf.Max(1, Mathf.RoundToInt(config.bankSmoothMeters / Mathf.Max(0.5f, config.sampleStep)));
            SmoothWindow(bank, radius);
            SmoothWindow(bank, radius);

            var rightB = new Vector3[n];
            var upB    = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float turnSign = Mathf.Sign(bank[i] == 0f ? 0.0001f : bank[i]);
                float ang      = Mathf.Abs(bank[i]) * Mathf.Deg2Rad;
                Vector3 toCenter = rightF[i] * turnSign * Mathf.Sign(config.bankSign);
                upB[i]    = (Vector3.up * Mathf.Cos(ang) + toCenter * Mathf.Sin(ang)).normalized;
                rightB[i] = Vector3.Cross(upB[i], dir[i]).normalized;
            }

            BuildRoadMesh(center, rightF, rightB, n);
            // Faixas removidas de propósito: o asfalto recebe textura (incluindo marcações) depois.
        }

        // ─── Pista + acostamentos + grama ────────────────────────────────────────
        void BuildRoadMesh(Vector3[] center, Vector3[] rightF, Vector3[] rightB, int n)
        {
            float outer  = config.roadHalfWidth + config.shoulderWidth;
            var verts    = new List<Vector3>(n * 6);

            for (int i = 0; i < n; i++)
            {
                Vector3 grassY = center[i] + Vector3.down * config.grassDrop;
                verts.Add(grassY + rightF[i] * -config.grassHalfWidth);
                verts.Add(center[i] + rightB[i] * -outer);
                verts.Add(center[i] + rightB[i] * -config.roadHalfWidth);
                verts.Add(center[i] + rightB[i] *  config.roadHalfWidth);
                verts.Add(center[i] + rightB[i] *  outer);
                verts.Add(grassY + rightF[i] *  config.grassHalfWidth);
            }

            var road = new List<int>(); var shoulders = new List<int>(); var grassT = new List<int>();
            for (int i = 0; i < n - 1; i++)
            {
                int b = i * 6, m = (i + 1) * 6;
                Strip(grassT,    b+0, b+1, m+0, m+1);
                Strip(shoulders, b+1, b+2, m+1, m+2);
                Strip(road,      b+2, b+3, m+2, m+3);
                Strip(shoulders, b+3, b+4, m+3, m+4);
                Strip(grassT,    b+4, b+5, m+4, m+5);
            }

            var mesh = NewMesh("RoadMesh", verts);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(road, 0);
            mesh.SetTriangles(shoulders, 1);
            mesh.SetTriangles(grassT, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                config.matAsphalt  != null ? config.matAsphalt  : Mat(config.asphalt),
                config.matShoulder != null ? config.matShoulder : Mat(config.shoulder),
                config.matGrass    != null ? config.matGrass    : Mat(config.grass),
            };
            var mc = GetComponent<MeshCollider>();
            mc.sharedMesh = null;
            mc.sharedMesh = mesh;
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────
        static void Strip(List<int> tris, int li, int ri, int ln, int rn)
        {
            tris.Add(li); tris.Add(ln); tris.Add(ri);
            tris.Add(ri); tris.Add(ln); tris.Add(rn);
        }

        static Vector3 Flatten(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        // Média móvel por janela (±radius amostras) em uma passada O(n) via soma de prefixos.
        static void SmoothWindow(float[] a, int radius)
        {
            int n = a.Length;
            if (n < 3 || radius < 1) return;
            var prefix = new float[n + 1];
            for (int i = 0; i < n; i++) prefix[i + 1] = prefix[i] + a[i];
            for (int i = 0; i < n; i++)
            {
                int lo = Mathf.Max(0, i - radius);
                int hi = Mathf.Min(n - 1, i + radius);
                a[i] = (prefix[hi + 1] - prefix[lo]) / (hi - lo + 1);
            }
        }

        static Mesh NewMesh(string name, List<Vector3> verts)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            return mesh;
        }

        static Material Mat(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color", color);
            return mat;
        }
    }
}
