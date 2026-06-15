using System.Collections.Generic;
using UnityEngine;
using OutRunGame.Core;
using OutRunGame.GameLoop;
using OutRunGame.Vehicle;

namespace OutRunGame.Track
{
    /// <summary>
    /// Veículo de tráfego on-rails: anda ao longo do RacePath numa faixa, no sentido
    /// MÃO (+1) ou CONTRAMÃO (-1), com FRENAGEM POR PROXIMIDADE do carro à frente na
    /// mesma faixa. O trajeto é LOOP: nunca para nem bloqueia a chegada.
    /// Ao bater no jogador, ele perde velocidade.
    ///
    /// Parâmetros de tuning vêm de TrafficConfig (asset persistente).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TrafficCar : MonoBehaviour
    {
        public enum Size { Compact, Medium, Large }

        [Header("Config (TrafficConfig.asset)")]
        public TrafficConfig config;

        [Header("Alinhamento à pista")]
        public LayerMask roadMask = ~0;

        RacePath _path;
        IReadOnlyList<TrafficCar> _peers;

        public int   LaneIndex { get; private set; }
        public int   DirSign   { get; private set; } = 1;
        public float Progress  => _dist;

        float _laneOffset;
        float _cruise;
        float _dist;
        float _speed;

        public void Init(RacePath path, IReadOnlyList<TrafficCar> peers,
                         int laneIndex, float laneOffset, int dirSign, float cruise, float startDist)
        {
            _path = path;
            _peers = peers;
            LaneIndex = laneIndex;
            _laneOffset = laneOffset;
            DirSign = dirSign;
            _cruise = cruise;
            _dist = startDist;
            _speed = cruise;
            Place();
        }

        void Update()
        {
            if (_path == null || config == null) return;
            float dt = Time.deltaTime;

            float gap    = NearestAheadGap();
            float target = gap < config.safeGap
                ? Mathf.Lerp(0f, _cruise, Mathf.Clamp01(gap / config.safeGap))
                : _cruise;

            float rate = target < _speed ? config.brakeDecel : config.accel;
            _speed = Mathf.MoveTowards(_speed, target, rate * dt);

            _dist += DirSign * _speed * dt;
            float L = _path.TotalLength;
            if (L > 0f)
            {
                if (_dist >= L) _dist -= L;
                else if (_dist < 0f) _dist += L;
            }
            Place();
        }

        float NearestAheadGap()
        {
            if (_peers == null) return float.MaxValue;
            float best = float.MaxValue;
            for (int i = 0; i < _peers.Count; i++)
            {
                var p = _peers[i];
                if (p == null || p == this || p.LaneIndex != LaneIndex) continue;
                float d = (p._dist - _dist) * DirSign;
                if (d > 0f && d < best) best = d;
            }
            return best;
        }

        void Place()
        {
            Vector3 pathDir = _path.DirectionAtDistance(_dist);
            Vector3 right   = Vector3.Cross(Vector3.up, pathDir).normalized;
            Vector3 basePos = _path.PointAtDistance(_dist) + right * _laneOffset;
            Vector3 travel  = pathDir * DirSign;

            Vector3 origin = basePos + Vector3.up * 6f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 20f,
                                roadMask, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point;
                if (travel.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.LookRotation(travel, hit.normal);
            }
            else
            {
                transform.position = basePos;
                if (travel.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.LookRotation(travel, Vector3.up);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (config == null) return;
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<ArcadeCarController>();
            if (car == null) return;

            Vector3 push = car.transform.position - transform.position;
            push.y = 0f;
            push = push.sqrMagnitude > 1e-4f ? push.normalized * config.hitPush : Vector3.zero;
            car.ApplyTrafficHit(push, config.hitSpeedFloor, config.hitScrub);
        }
    }
}
