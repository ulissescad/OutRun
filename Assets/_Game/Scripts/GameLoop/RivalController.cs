using UnityEngine;
using OutRunGame.Core;
using OutRunGame.Vehicle;

namespace OutRunGame.GameLoop
{
    /// <summary>
    /// Rival "on-rails": percorre o RacePath com RUBBER-BAND relativo ao jogador.
    /// Parâmetros de velocidade e rubber-band vêm de RaceConfig (asset persistente).
    /// </summary>
    public class RivalController : MonoBehaviour
    {
        [Header("Referências")]
        public RacePath path;
        public ArcadeCarController player;

        [Header("Config (RaceConfig.asset)")]
        public RaceConfig config;

        [Header("Alinhamento à pista")]
        public LayerMask roadMask = ~0;

        public bool  Active   { get; set; }
        public bool  Finished { get; private set; }
        public float Progress => _dist;

        float _dist;
        float _speed;

        void Start()
        {
            _speed = config != null ? config.rivalBaseSpeed : 48f;
            ResetToStart();
        }

        public void ResetToStart()
        {
            Finished = false;
            float lead = config != null ? config.startLead : 90f;
            _dist  = Mathf.Max(0f, lead);
            _speed = config != null ? config.rivalBaseSpeed : 48f;
            if (path != null)
                PlaceOnRoad(path.PointAtDistance(_dist), path.DirectionAtDistance(_dist), 1f);
        }

        void Update()
        {
            if (!Active || Finished || path == null || config == null) return;
            float dt = Time.deltaTime;

            float gap = 0f;
            if (player != null)
                gap = path.DistanceAlong(player.transform.position) - _dist;

            float bonus  = Mathf.Clamp(gap * config.rubberBandGain, -config.rubberBandSpan, config.rubberBandSpan);
            float target = Mathf.Clamp(config.rivalBaseSpeed + bonus, config.rivalMinSpeed, config.rivalMaxSpeed);
            _speed = Mathf.MoveTowards(_speed, target, config.rivalAccel * dt);

            _dist += _speed * dt;
            if (_dist >= path.TotalLength)
            {
                _dist = path.TotalLength;
                Finished = true;
            }

            Vector3 dir = path.DirectionAtDistance(_dist);
            PlaceOnRoad(path.PointAtDistance(_dist), dir, config.rivalTurnLerp * dt);
        }

        void PlaceOnRoad(Vector3 basePos, Vector3 dir, float rotAlpha)
        {
            Vector3 up  = Vector3.up;
            Vector3 pos = basePos;
            if (Physics.Raycast(basePos + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 20f,
                                roadMask, QueryTriggerInteraction.Ignore))
            {
                pos = hit.point;
                up  = hit.normal;
            }
            transform.position = pos;
            if (dir.sqrMagnitude > 1e-6f)
            {
                Quaternion look = Quaternion.LookRotation(dir, up);
                transform.rotation = rotAlpha >= 1f
                    ? look
                    : Quaternion.Slerp(transform.rotation, look, rotAlpha);
            }
        }
    }
}
