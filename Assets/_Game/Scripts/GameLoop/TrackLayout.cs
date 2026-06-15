using System.Collections.Generic;
using UnityEngine;
using OutRunGame.Core;

namespace OutRunGame.GameLoop
{
    /// <summary>
    /// Gera o eixo (centerline) de um estágio como uma SEQUÊNCIA de retas e curvas,
    /// integrando o heading passo a passo. Em vez de somar senóides (imprevisível e cheio
    /// de ondulações), cada curva é projetada com ângulo/comprimento controlados — então
    /// sabemos exatamente onde dá pra derrapar e as transições ficam suaves.
    ///
    /// Garante pelo menos 3 curvas fechadas o suficiente para DRIFT por estágio (na prática
    /// cornerCount curvas + uma sequência em S encadeável).
    ///
    /// Os PARÂMETROS do sistema vêm de TrackLayoutConfig (asset). Sem config, usa os
    /// defaults abaixo (mesmos valores originais) — geração 100% determinística por 'stage'.
    ///
    /// Os pontos retornados viram os waypoints (filhos do RacePath); o Catmull-Rom do
    /// RacePath suaviza o restante.
    /// </summary>
    public static class TrackLayout
    {
        // Um trecho do percurso. turnDeg = 0 → reta; senão curva 'turnDeg' graus ao longo
        // de 'length' metros. 'drift' marca curvas pensadas para derrapagem.
        struct Seg { public float length; public float turnDeg; public bool drift; }

        /// <summary>Trecho (arc-length) onde o drift é recompensador.</summary>
        public struct DriftZone { public float startDist; public float endDist; }

        // ─── Defaults (usados quando o config é null) ────────────────────────────
        const float DefCtrlSpacing = 22f;
        const float DefElevAmp     = 3.5f;
        const float DefElevFreq    = 0.0016f;

        /// <summary>
        /// Centerline do estágio. 'driftZones' recebe os trechos onde dá pra derrapar
        /// (≥ 3). Determinístico por 'stage' + 'cfg'.
        /// </summary>
        public static List<Vector3> Generate(int stage, TrackLayoutConfig cfg, out List<DriftZone> driftZones)
        {
            int   seedBase   = cfg != null ? cfg.seedBase        : 917;
            int   seedStride = cfg != null ? cfg.seedStageStride : 31;
            float ctrlSpace  = cfg != null ? cfg.ctrlSpacing     : DefCtrlSpacing;

            var rng  = new System.Random(seedBase + stage * seedStride);
            var prog = BuildProgram(rng, cfg);

            var pts = new List<Vector3>(256);
            driftZones = new List<DriftZone>();

            float heading = 0f;        // rad; 0 = +Z (frente da largada)
            Vector3 pos   = Vector3.zero;
            float dist    = 0f;
            pts.Add(Elevated(pos, dist, cfg));

            foreach (var s in prog)
            {
                int   steps    = Mathf.Max(1, Mathf.RoundToInt(s.length / ctrlSpace));
                float stepLen  = s.length / steps;
                float dHeading = s.turnDeg * Mathf.Deg2Rad / steps;

                if (s.drift)
                    driftZones.Add(new DriftZone { startDist = dist, endDist = dist + s.length });

                for (int k = 0; k < steps; k++)
                {
                    heading += dHeading;
                    pos     += new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)) * stepLen;
                    dist    += stepLen;
                    pts.Add(Elevated(pos, dist, cfg));
                }
            }
            return pts;
        }

        /// <summary>Sobrecarga sem config — usa os defaults originais.</summary>
        public static List<Vector3> Generate(int stage, out List<DriftZone> driftZones)
            => Generate(stage, null, out driftZones);

        // Programa de segmentos: largada longa, N curvas driftáveis com retas entre elas
        // (uma vira sequência em S encadeável) e reta final até a chegada.
        static List<Seg> BuildProgram(System.Random rng, TrackLayoutConfig cfg)
        {
            float startStraight  = cfg != null ? cfg.startStraight  : 300f;
            float finishStraight = cfg != null ? cfg.finishStraight : 240f;
            int   cornerCount    = cfg != null ? cfg.cornerCount    : 5;
            Vector2 turnRange    = cfg != null ? cfg.turnDegRange         : new Vector2(62f, 92f);
            Vector2 lenRange     = cfg != null ? cfg.cornerLengthRange    : new Vector2(130f, 180f);
            Vector2 straightRng  = cfg != null ? cfg.straightBetweenRange : new Vector2(240f, 320f);
            int   sIndex         = cfg != null ? cfg.sCornerIndex   : 2;
            float sLenScale      = cfg != null ? cfg.sLengthScale   : 0.75f;
            float sTurnScale     = cfg != null ? cfg.sTurnScale     : 0.85f;

            var p = new List<Seg>();
            p.Add(Straight(startStraight)); // largada: tempo de acelerar até o cruzeiro

            int sign = rng.Next(2) == 0 ? 1 : -1;
            for (int c = 0; c < cornerCount; c++)
            {
                float turn = Mathf.Lerp(turnRange.x, turnRange.y, (float)rng.NextDouble()) * sign;
                float len  = Mathf.Lerp(lenRange.x,  lenRange.y,  (float)rng.NextDouble());

                if (c == sIndex)
                {
                    // Sequência em S: duas curvas opostas coladas → drift encadeado (chaining).
                    p.Add(Corner(len * sLenScale,  turn * sTurnScale));
                    p.Add(Corner(len * sLenScale, -turn * sTurnScale));
                }
                else
                {
                    p.Add(Corner(len, turn));
                }

                p.Add(Straight(Mathf.Lerp(straightRng.x, straightRng.y, (float)rng.NextDouble())));
                sign = -sign; // alterna a mão da próxima curva
            }

            p.Add(Straight(finishStraight)); // reta final para a chegada
            return p;
        }

        static Seg Straight(float len)             => new Seg { length = len, turnDeg = 0f,     drift = false };
        static Seg Corner(float len, float turnDeg) => new Seg { length = len, turnDeg = turnDeg, drift = true  };

        static Vector3 Elevated(Vector3 pos, float dist, TrackLayoutConfig cfg)
        {
            float amp  = cfg != null ? cfg.elevAmp  : DefElevAmp;
            float freq = cfg != null ? cfg.elevFreq : DefElevFreq;
            pos.y = amp * Mathf.Sin(dist * freq);
            return pos;
        }
    }
}
