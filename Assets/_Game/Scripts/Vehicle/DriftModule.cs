using UnityEngine;
using OutRunGame.Core;
using OutRunGame.Input;

namespace OutRunGame.Vehicle
{
    /// <summary>
    /// Powerslide estilo OutRun 2 / Coast to Coast.
    ///
    /// ENGATE:
    ///   Drift ativa quando o botão está pressionado, velocidade >= driftMinSpeed e há
    ///   esterçamento. Re-engajar dentro da janela de chain preserva a carga acumulada.
    ///
    /// CARGA & BOOST:
    ///   Driftar carrega DriftCharge (0..1). Ao SOLTAR, se houver carga, concede boost.
    ///   Se re-engajar dentro de driftChainWindow: sem boost, carga mantida (chaining).
    ///
    /// TESTE ISOLADO:
    ///   • No mesmo GameObject do ArcadeCarController.
    ///   • Validação: powerslide longo gera boost; encadear duas curvas empilha carga.
    /// </summary>
    [RequireComponent(typeof(ArcadeCarController))]
    public class DriftModule : MonoBehaviour, IVehicleModifier
    {
        [Header("Config")]
        public GameConfig config;

        [Header("Input")]
        [Tooltip("Componente IVehicleInput. Se vazio, busca no próprio GameObject.")]
        public MonoBehaviour inputSource;

        // ── Estado público ────────────────────────────────────────────────────────
        public bool IsDrifting { get; private set; }
        public float DriftCharge { get; private set; }

        IVehicleInput _input;
        ArcadeCarController _car;

        // Chain state
        float _chainTimer;     // conta regressiva após soltar o drift
        bool _pendingBoost;    // boost pendente enquanto janela de chain não fecha

        void Awake()
        {
            _car = GetComponent<ArcadeCarController>();
            if (config == null) config = _car.config;
            // Mesma agregação teclado+toque do controller.
            _input = CombinedVehicleInput.Resolve(inputSource, this);
        }

        void Update()
        {
            if (config == null || _input == null) { IsDrifting = false; return; }

            bool wantDrift = _input.DriftHeld;
            bool fastEnough = _car.Speed >= config.driftMinSpeed;
            bool steering = Mathf.Abs(_input.Steer) >= config.driftSteerThreshold;

            bool wasDrifting = IsDrifting;

            // Engate: botão + velocidade + esterço (ou já driftando = sustenta sem esterço)
            IsDrifting = wantDrift && fastEnough && (steering || (wasDrifting && wantDrift));

            if (IsDrifting)
            {
                // Re-engajou dentro da janela de chain → cancela boost pendente, mantém carga
                if (_pendingBoost)
                {
                    _pendingBoost = false;
                    _chainTimer = 0f;
                }

                float angleFactor = Mathf.Clamp01(Mathf.Abs(_car.DriftAngle) / 35f);
                float rate = (0.6f + 0.4f * angleFactor) / Mathf.Max(0.01f, config.driftChargeTime);
                DriftCharge = Mathf.Clamp01(DriftCharge + rate * Time.deltaTime);
            }
            else if (wasDrifting && !IsDrifting)
            {
                // Saiu do drift → abre janela de chain
                _pendingBoost = true;
                _chainTimer = config.driftChainWindow;
            }
            else if (_pendingBoost)
            {
                // Dentro da janela: charge decai suavemente enquanto espera re-engajamento
                _chainTimer -= Time.deltaTime;
                DriftCharge = Mathf.MoveTowards(DriftCharge, 0f,
                    DriftCharge * (Time.deltaTime / Mathf.Max(0.01f, config.driftChainWindow)));

                if (_chainTimer <= 0f)
                {
                    // Janela expirou sem re-engajar → libera o boost e zera carga
                    ReleaseBoost();
                    _pendingBoost = false;
                }
            }
        }

        void ReleaseBoost()
        {
            float boost = config.driftBoostSpeed * DriftCharge;
            if (boost > _car.ExtraSpeed) _car.ExtraSpeed = boost;
            DriftCharge = 0f;
        }

        public void GetModifiers(out float gripMultiplier, out float turnMultiplier)
        {
            if (IsDrifting)
            {
                gripMultiplier = config.driftGripMultiplier;
                turnMultiplier = config.driftTurnMultiplier;
            }
            else
            {
                gripMultiplier = 1f;
                turnMultiplier = 1f;
            }
        }
    }
}
