using UnityEngine;
using OutRunGame.Core;
using OutRunGame.Input;

namespace OutRunGame.Vehicle
{
    /// <summary>
    /// Controlador arcade baseado no modelo TANK do CarController:
    ///   • O carro SEMPRE se move na direção que aponta (transform.forward).
    ///   • Esterçar rotaciona o carro; o movimento segue imediatamente — feel direto.
    ///   • DriftAngle e MoveDir são rastreados visualmente (não afetam o movimento)
    ///     para alimentar fumaça, câmera e HUD.
    ///
    /// Roda em Update (igual ao CarController), não FixedUpdate.
    /// Rigidbody kinematic mantido apenas para detecção de triggers (Checkpoints).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BoxCollider))]
    public class ArcadeCarController : MonoBehaviour
    {
        [Header("Config")]
        public GameConfig config;

        [Header("Input")]
        public MonoBehaviour inputSource;

        [Header("Corpo visual")]
        [Tooltip("Filho com o mesh do carro (para body animation).")]
        public Transform body;

        [Header("Estado inicial")]
        public bool startAtCruiseSpeed = false;

        // ── API pública (lida por câmera, HUD, drift, race manager) ──────────
        public float Speed      { get; private set; }
        public float Speed01    => config != null && config.maxSpeed > 0.01f
                                   ? Mathf.Clamp01(Speed / config.maxSpeed) : 0f;
        public bool  IsGrounded { get; private set; }
        public bool  ControlEnabled { get; set; } = true;
        public float ExtraSpeed     { get; set; }
        public bool  Invincible     { get; set; }
        public int   CurrentGear    => _gear + 1;
        public float EngineRpm01    { get; private set; }

        // DriftAngle e MoveDir derivam de _visualMoveDir (direção de slip), que agora
        // TAMBÉM define o deslocamento em Move() — base do powerslide. Alimentam câmera/fumaça/HUD.
        public float   DriftAngle { get; private set; }
        public Vector3 MoveDir    => _visualMoveDir;

        // Resistência de superfície (ex: grama/terra fora da pista).
        // Setado por OffTrackSlowdown; puxa Speed em direção a minSpeedWhileBraking.
        public float SurfaceDrag  { get; set; }

        // ── Privados ─────────────────────────────────────────────────────────
        IVehicleInput    _input;
        IVehicleModifier _modifier;
        Rigidbody        _rb;

        float _verticalVelocity;
        float _prevSpeed;

        // Marchas
        int   _gear;
        bool  _shifting;
        float _shiftTimer;

        // Direção visual de movimento (usada para DriftAngle/MoveDir)
        Vector3 _visualMoveDir;

        // Body animation
        Vector3 _bodyOriginLocalPos;
        float   _bounceTimer;
        float   _bodyPrevSpeed;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic  = true;
            _rb.useGravity   = false;
            _rb.interpolation = RigidbodyInterpolation.None;

            // Agrega teclado (editor) + toque (mobile) — responde a qualquer um.
            _input    = CombinedVehicleInput.Resolve(inputSource, this);
            _modifier = GetComponent<IVehicleModifier>();

            _visualMoveDir = transform.forward;

            if (body != null)
                _bodyOriginLocalPos = body.localPosition;

            if (startAtCruiseSpeed && config != null)
            {
                Speed = config.maxSpeed;
                _gear = config.gearCount - 1;
            }
        }

        // Passo máximo de simulação. Em FPS baixo (mobile) ou num hitch, Time.deltaTime
        // pode ficar enorme; sem limite, o carro anda metros num frame e "fura" a pista
        // antes do raycast de chão alcançá-la. Limitar mantém os passos curtos.
        const float MaxSimStep = 0.05f; // ~20 fps

        void Update()
        {
            if (config == null) return;
            float dt = Mathf.Min(Time.deltaTime, MaxSimStep);

            float steer = 0f;
            bool  brake = false;
            if (ControlEnabled && _input != null)
            {
                steer = Mathf.Clamp(_input.Steer, -1f, 1f);
                brake = _input.BrakeHeld;
            }

            ApplyGravityAndGround(dt);
            UpdateSpeed(brake, dt);

            // Resistência de superfície fora da pista (setada por OffTrackSlowdown).
            // Proporcional à velocidade atual: drag máximo em alta velocidade, quase zero
            // perto do mínimo — evita o freio brusco de uma desaceleração constante.
            if (SurfaceDrag > 0f)
            {
                float speedRatio = Mathf.InverseLerp(config.minSpeedWhileBraking, config.maxSpeed, Speed);
                Speed = Mathf.MoveTowards(Speed, config.minSpeedWhileBraking, SurfaceDrag * speedRatio * dt);
            }

            UpdateSteering(steer, dt);
            UpdateVisualDrift(dt);   // calcula a direção de slip ANTES de mover
            Move(dt);
            AnimateBody(steer, dt);

            // Sincroniza o Rigidbody com o transform (para triggers funcionarem)
            _rb.position = transform.position;
        }

        // ── Gravidade e colagem ao chão (direto do CarController) ────────────
        void ApplyGravityAndGround(float dt)
        {
            // Sonda de chão a partir de ACIMA do carro, com alcance longo para baixo.
            // Partir de cima detecta o piso mesmo em subidas (superfície acima do pivô);
            // o alcance longo reencontra a pista em descidas/curvas a passos grandes,
            // eliminando o "cair do mundo" em FPS baixo.
            float probeUp  = config.groundProbeHeight;
            Vector3 origin = transform.position + Vector3.up * probeUp;
            float   maxDist = probeUp + config.groundRayLength;
            if (RaycastGroundIgnoringSelf(origin, maxDist, out RaycastHit hit))
            {
                IsGrounded = true;
                _verticalVelocity = 0f;

                // Cola no piso (respeitando a altura de pivô configurada)
                transform.position = new Vector3(
                    transform.position.x, hit.point.y + config.rideHeight, transform.position.z);

                // Alinha com a normal do piso preservando yaw
                Quaternion groundRot = Quaternion.FromToRotation(transform.up, hit.normal)
                                       * transform.rotation;
                Vector3 e  = transform.eulerAngles;
                Vector3 ge = groundRot.eulerAngles;
                transform.rotation = Quaternion.Lerp(
                    transform.rotation,
                    Quaternion.Euler(ge.x, e.y, ge.z),
                    config.groundAlignSpeed * dt);
            }
            else
            {
                IsGrounded = false;
                _verticalVelocity -= config.gravityForce * dt;
                transform.position += Vector3.up * _verticalVelocity * dt;
            }
        }

        // Sonda de chão para baixo, ignorando os colliders do próprio carro.
        // Como a origem fica acima do veículo, um Raycast simples bateria no
        // BoxCollider do carro e o faria "escalar" o próprio topo (voar).
        readonly RaycastHit[] _groundHits = new RaycastHit[8];
        bool RaycastGroundIgnoringSelf(Vector3 origin, float maxDist, out RaycastHit best)
        {
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHits, maxDist,
                                            config.groundLayers, QueryTriggerInteraction.Ignore);
            best = default;
            float bestDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var t = _groundHits[i].collider.transform;
                if (t == transform || t.IsChildOf(transform)) continue;  // ignora o próprio carro
                if (_groundHits[i].distance < bestDist)
                {
                    bestDist = _groundHits[i].distance;
                    best = _groundHits[i];
                    found = true;
                }
            }
            return found;
        }

        // ── Velocidade com simulação de marchas ───────────────────────────────
        void UpdateSpeed(bool brake, float dt)
        {
            if (ExtraSpeed > 0f)
                ExtraSpeed = Mathf.MoveTowards(ExtraSpeed, 0f, config.driftBoostDecay * dt);

            if (!ControlEnabled)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, config.brakeForce * dt);
                _gear = 0; _shifting = false; EngineRpm01 = 0f;
                return;
            }

            if (brake)
            {
                Speed = Mathf.MoveTowards(Speed, config.minSpeedWhileBraking, config.brakeForce * dt);
                _gear = GearForSpeed(Speed);
                EngineRpm01 = GearProgress(Speed, _gear);
                return;
            }

            if (!config.simulateGears)
            {
                Speed = Mathf.MoveTowards(Speed, config.maxSpeed, config.acceleration * dt);
                EngineRpm01 = Speed01;
                return;
            }

            if (_shifting)
            {
                EngineRpm01 = 1f;
                _shiftTimer -= dt;
                if (_shiftTimer <= 0f) _shifting = false;
                return;
            }

            float top    = GearTop(_gear);
            float bottom = _gear == 0 ? 0f : GearTop(_gear - 1);
            float prog   = Mathf.InverseLerp(bottom, top, Speed);
            float torque = Mathf.Lerp(config.gearTorqueLow, config.gearTorqueHigh, prog);
            Speed      += config.acceleration * torque * dt;
            EngineRpm01 = prog;

            if (Speed >= top && _gear < config.gearCount - 1)
            {
                _gear++; _shifting = true; _shiftTimer = config.shiftDuration;
            }
            Speed = Mathf.Min(Speed, config.maxSpeed);
        }

        // ── Steering direto (modelo tank, igual ao CarController) ─────────────
        void UpdateSteering(float steer, float dt)
        {
            if (Speed < 0.1f) return;

            float speedRatio   = Speed / config.maxSpeed;
            float effectiveTurn = Mathf.Lerp(config.turnSpeedLow, config.turnSpeedHigh, speedRatio);

            // DriftModule pode aumentar o giro do nariz durante o drift
            float turnMul = 1f, gripMul = 1f;
            _modifier?.GetModifiers(out gripMul, out turnMul);

            transform.Rotate(0f, steer * effectiveTurn * turnMul * dt, 0f);
        }

        // ── Movimento: segue a direção de SLIP (powerslide) ───────────────────
        // Em condução normal _visualMoveDir acompanha o nariz (aderência alta) → anda
        // reto. No drift a aderência cai (driftGripMultiplier) e _visualMoveDir fica
        // atrasada em relação ao nariz: a traseira escapa e o carro desliza de verdade.
        void Move(float dt)
        {
            float total = Speed + Mathf.Max(0f, ExtraSpeed);
            Vector3 dir = _visualMoveDir.sqrMagnitude > 1e-6f ? _visualMoveDir : transform.forward;
            Vector3 move = dir * total * dt;
            move.y = 0f;
            transform.position += move;
        }

        // ── Direção de slip (base do powerslide + DriftAngle/MoveDir) ──────────
        // _visualMoveDir segue o nariz rapidamente em condução normal e devagar
        // no drift. Define o deslocamento em Move() e gera DriftAngle/MoveDir
        // para câmera, fumaça e HUD.
        void UpdateVisualDrift(float dt)
        {
            float gripMul = 1f, turnMul = 1f;
            _modifier?.GetModifiers(out gripMul, out turnMul);

            float   grip = config.baseGrip * gripMul;
            Vector3 nose = Flatten(transform.forward);
            _visualMoveDir = Vector3.Slerp(_visualMoveDir, nose,
                                           Mathf.Clamp01(grip * dt)).normalized;

            float ang  = Vector3.SignedAngle(nose, _visualMoveDir, Vector3.up);
            float maxA = config.maxDriftAngle;
            if (maxA > 0f && Mathf.Abs(ang) > maxA)
            {
                ang            = Mathf.Sign(ang) * maxA;
                _visualMoveDir = (Quaternion.AngleAxis(ang, Vector3.up) * nose).normalized;
            }
            DriftAngle = ang;
        }

        // ── Body animation (absorve VehicleBodyAnimator) ──────────────────────
        void AnimateBody(float steer, float dt)
        {
            if (body == null || dt <= 0f) return;

            float slip01 = Mathf.Clamp(DriftAngle / 45f, -1f, 1f);
            bool drifting = _modifier != null && DriftAngle != 0f
                            && Mathf.Abs(DriftAngle) > 5f;

            // Roll: baseado no steer em curva normal; exagerado no drift
            float targetRoll  = drifting
                ? -slip01 * config.bodyRollAmount * 1.4f
                : -steer  * config.bodyRollAmount * Speed01;

            // Yaw visual extra no drift
            float targetYaw = drifting ? slip01 * config.bodyDriftYaw : 0f;

            // Pitch: aceleração instantânea
            float accel = (Speed - _bodyPrevSpeed) / dt;
            _bodyPrevSpeed = Speed;
            float targetPitch = Mathf.Clamp(-accel * config.bodyPitchAmount * 0.05f,
                                            -config.bodyPitchAmount, config.bodyPitchAmount);

            body.localRotation = Quaternion.Slerp(body.localRotation,
                Quaternion.Euler(targetPitch, targetYaw, targetRoll),
                config.bodyLerpSpeed * dt);

            // Bounce
            Vector3 targetPos = _bodyOriginLocalPos;
            if (IsGrounded && Speed > 1f)
            {
                _bounceTimer += dt * config.bodyBounceSpeed;
                targetPos.y  += Mathf.Sin(_bounceTimer) * config.bodyBounceAmount * Speed01;
            }
            body.localPosition = Vector3.Lerp(body.localPosition, targetPos,
                                              config.bodyLerpSpeed * dt);
        }

        // ── API de colisão (chamada por TrafficCar e SolidObstacle) ─────────
        // Empurrão lateral + scrub de velocidade com piso.
        // speedFloor garante que o carro nunca para — a corrida nunca trava.
        public void ApplyTrafficHit(Vector3 worldPush, float speedFloor, float scrub)
        {
            transform.position += worldPush;
            Speed = Mathf.Max(speedFloor, Speed * scrub);
        }

        // Reposiciona o carro após batida frontal (chamado por ObstacleManager).
        // Speed tem setter privado — o respawn precisa ser feito aqui.
        public void Respawn(Vector3 pos, Quaternion rot, float newSpeed)
        {
            transform.position  = pos;
            transform.rotation  = rot;
            Speed               = newSpeed;
            ExtraSpeed          = 0f;
            _verticalVelocity   = 0f;
            _visualMoveDir      = rot * Vector3.forward;
            _rb.position        = pos;
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        float GearTop(int g) =>
            config.maxSpeed * Mathf.Pow((g + 1f) / config.gearCount, config.gearSpacing);

        int GearForSpeed(float s)
        {
            for (int g = 0; g < config.gearCount; g++)
                if (s <= GearTop(g)) return g;
            return config.gearCount - 1;
        }

        float GearProgress(float s, int g)
        {
            float top    = GearTop(g);
            float bottom = g == 0 ? 0f : GearTop(g - 1);
            return Mathf.InverseLerp(bottom, top, s);
        }

        static Vector3 Flatten(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Vector3 o = transform.position + Vector3.up * 0.1f;
            float len = config != null ? config.groundRayLength : 1.2f;
            Gizmos.DrawLine(o, o + Vector3.down * len);
        }
    }

    public interface IVehicleModifier
    {
        void GetModifiers(out float gripMultiplier, out float turnMultiplier);
    }
}
