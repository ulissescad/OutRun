using UnityEngine;
using OutRunGame.Core;
using OutRunGame.GameLoop;
using OutRunGame.Vehicle;

namespace OutRunGame.Track
{
    /// <summary>
    /// Reduz a velocidade do carro quando sai da pista.
    /// Parâmetros de geometria e penalidade vêm de RoadConfig (asset persistente).
    /// </summary>
    public class OffTrackSlowdown : MonoBehaviour
    {
        [Header("Referências")]
        public RacePath path;
        public ArcadeCarController car;

        [Header("Config (RoadConfig.asset)")]
        public RoadConfig config;

        int _frame;

        void Start()
        {
            if (car == null)
            {
                var found = GameObject.FindWithTag("Player");
                if (found != null) car = found.GetComponent<ArcadeCarController>();
            }
        }

        void Update()
        {
            if (path == null || car == null || config == null) return;
            if (++_frame < config.checkInterval) return;
            _frame = 0;

            Vector3 pos     = car.transform.position;
            Vector3 nearest = path.PointAtDistance(path.DistanceAlong(pos));
            float   lateral = new UnityEngine.Vector2(pos.x - nearest.x, pos.z - nearest.z).magnitude;

            car.SurfaceDrag = lateral > config.trackHalfWidth ? config.offTrackDrag : 0f;
        }

        void OnDisable()
        {
            if (car != null) car.SurfaceDrag = 0f;
        }
    }
}
