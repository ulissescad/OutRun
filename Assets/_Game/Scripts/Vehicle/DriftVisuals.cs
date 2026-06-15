using UnityEngine;

namespace OutRunGame.Vehicle
{
    /// <summary>
    /// Fumaça de pneu (ParticleSystem) e marcas de derrapagem (TrailRenderer) nas
    /// rodas traseiras. Controlado por DriftModule.IsDrifting e DriftAngle.
    ///
    /// TESTE ISOLADO:
    ///   • No mesmo GameObject do ArcadeCarController + DriftModule.
    ///   • Validação: entrar no drift gera fumaça e marcas; sair remove fumaça imediatamente;
    ///     marcas persistem no chão alguns segundos.
    /// </summary>
    [RequireComponent(typeof(ArcadeCarController))]
    public class DriftVisuals : MonoBehaviour
    {
        [Header("Rodas (posições locais)")]
        public Vector3 rearLeftOffset  = new(-0.75f, 0.05f, -1.4f);
        public Vector3 rearRightOffset = new( 0.75f, 0.05f, -1.4f);

        [Header("Fumaça")]
        public Color smokeColor = new(0.85f, 0.85f, 0.85f, 0.7f);
        [Range(0.1f, 1f)] public float smokeSize = 0.35f;
        [Range(1f, 60f)]  public float maxEmission = 35f;

        [Header("Marcas")]
        public Color skidColor = new(0.08f, 0.08f, 0.08f, 0.85f);
        public float skidWidth = 0.22f;
        public float skidTime  = 3.5f;

        ArcadeCarController _car;
        DriftModule _drift;

        ParticleSystem _smokeL, _smokeR;
        TrailRenderer  _skidL,  _skidR;

        void Awake()
        {
            _car   = GetComponent<ArcadeCarController>();
            _drift = GetComponent<DriftModule>();
        }

        void Start()
        {
            _smokeL = CreateSmoke("SmokeL", rearLeftOffset);
            _smokeR = CreateSmoke("SmokeR", rearRightOffset);
            _skidL  = CreateSkid ("SkidL",  rearLeftOffset);
            _skidR  = CreateSkid ("SkidR",  rearRightOffset);
        }

        void Update()
        {
            if (_drift == null) return;

            bool drifting = _drift.IsDrifting;
            float angle   = Mathf.Abs(_car.DriftAngle);
            float intensity = drifting ? Mathf.Clamp01(angle / 30f) : 0f;

            SetSmoke(_smokeL, drifting, intensity);
            SetSmoke(_smokeR, drifting, intensity);

            // Skid marks: emitem enquanto derrapando; param quando parou
            _skidL.emitting = drifting;
            _skidR.emitting = drifting;
        }

        // ── Criação ────────────────────────────────────────────────────────────

        ParticleSystem CreateSmoke(string goName, Vector3 localOffset)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localOffset;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop             = true;
            main.startLifetime    = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed       = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize        = new ParticleSystem.MinMaxCurve(smokeSize * 0.6f, smokeSize * 1.4f);
            main.startColor       = smokeColor;
            main.gravityModifier  = -0.06f; // sobe ligeiramente
            main.simulationSpace  = ParticleSystemSimulationSpace.World;
            main.maxParticles     = 120;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;

            // Cresce e desvanece ao longo da vida
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.4f, 1f), new Keyframe(1f, 1.6f)));

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0.3f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = grad;

            ps.Play();
            return ps;
        }

        TrailRenderer CreateSkid(string goName, Vector3 localOffset)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localOffset;

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = skidTime;
            tr.startWidth = skidWidth;
            tr.endWidth   = skidWidth * 0.4f;
            tr.minVertexDistance = 0.08f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;

            // Cor: preto transparente que desvanece com o tempo (controlado pelo gradient)
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(skidColor, 0f), new GradientColorKey(skidColor, 1f) },
                new[] { new GradientAlphaKey(skidColor.a, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = grad;

            // Material simples
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                                   Shader.Find("Sprites/Default"));
            mat.color = skidColor;
            tr.sharedMaterial = mat;

            return tr;
        }

        void SetSmoke(ParticleSystem ps, bool drifting, float intensity)
        {
            var emission = ps.emission;
            emission.rateOverTime = drifting ? maxEmission * intensity : 0f;
        }
    }
}
