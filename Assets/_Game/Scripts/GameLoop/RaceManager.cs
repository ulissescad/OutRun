using System;
using System.Collections;
using UnityEngine;
using OutRunGame.Vehicle;

namespace OutRunGame.GameLoop
{
    /// <summary>
    /// Orquestra a corrida: contagem inicial → corrida → chegada / game over, agora com
    /// RIVAL e ranking de posição.
    ///   • Checkpoints somam tempo ao LapTimer (regressivo estilo OutRun); zerar = game over.
    ///   • Vitória = cruzar a CHEGADA à frente do rival, dentro do tempo.
    ///
    /// SETUP: aponte player, rival, timer, checkpoints[] e path.
    ///
    /// TESTE ISOLADO:
    ///   • Play: contagem → controle liberado + rival larga → cruzar checkpoints soma
    ///     tempo → chegar antes do rival = Won; deixar o tempo zerar = GameOver.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public enum State  { PreRace, Countdown, Racing, Finished, GameOver }
        public enum Result { None, Won, Lost }

        [Header("Referências")]
        public ArcadeCarController player;
        public RivalController     rival;
        public LapTimer            timer;
        public Checkpoint[]        checkpoints;
        public RacePath            path;

        [Header("Início")]
        public float countdownDuration = 3f;
        public bool  autoStart = true;

        public State  Current { get; private set; } = State.PreRace;
        public Result Outcome { get; private set; } = Result.None;
        public float  CountdownRemaining { get; private set; }
        public int    CheckpointsPassed  { get; private set; }
        public int    TotalCheckpoints   => checkpoints != null ? checkpoints.Length : 0;
        /// <summary>1 = jogador na frente do rival; 2 = atrás.</summary>
        public int    PlayerPosition { get; private set; } = 1;

        public event Action<State> OnStateChanged;

        void Awake()
        {
            if (timer == null) timer = GetComponent<LapTimer>();
        }

        void OnEnable()
        {
            if (checkpoints != null)
                foreach (var cp in checkpoints)
                    if (cp != null) cp.OnPassed += HandleCheckpoint;
            if (timer != null) timer.OnTimeUp += HandleTimeUp;
        }

        void OnDisable()
        {
            if (checkpoints != null)
                foreach (var cp in checkpoints)
                    if (cp != null) cp.OnPassed -= HandleCheckpoint;
            if (timer != null) timer.OnTimeUp -= HandleTimeUp;
        }

        void Start()
        {
            if (autoStart) StartRace();
        }

        public void StartRace()
        {
            Outcome = Result.None;
            CheckpointsPassed = 0;
            PlayerPosition = 1;

            if (checkpoints != null)
                foreach (var cp in checkpoints) cp?.ResetPassed();
            if (timer != null) { timer.ResetTimer(); timer.Running = false; }
            if (player != null) player.ControlEnabled = false;
            if (rival != null)  { rival.ResetToStart(); rival.Active = false; }

            StopAllCoroutines();
            StartCoroutine(CountdownThenGo());
        }

        IEnumerator CountdownThenGo()
        {
            SetState(State.Countdown);
            CountdownRemaining = countdownDuration;
            while (CountdownRemaining > 0f)
            {
                CountdownRemaining -= Time.deltaTime;
                yield return null;
            }
            CountdownRemaining = 0f;

            if (player != null) player.ControlEnabled = true;
            if (timer != null)  timer.Running = true;
            if (rival != null)  rival.Active = true;
            SetState(State.Racing);
        }

        void Update()
        {
            if (Current != State.Racing || path == null) return;

            // Ranking: compara distância ao longo do trajeto.
            float playerDist = player != null ? path.DistanceAlong(player.transform.position) : 0f;
            float rivalDist  = rival  != null ? rival.Progress : 0f;
            PlayerPosition = playerDist >= rivalDist ? 1 : 2;
        }

        void HandleCheckpoint(Checkpoint cp)
        {
            if (Current != State.Racing) return;

            CheckpointsPassed++;
            if (timer != null) timer.AddTime(cp.timeBonus);

            if (cp.isFinish) Finish();
        }

        void Finish()
        {
            // Venceu se cruzou a chegada antes de o rival terminar.
            Outcome = (rival != null && rival.Finished) ? Result.Lost : Result.Won;

            if (timer != null) timer.Running = false;
            if (player != null) player.ControlEnabled = false;
            if (rival != null)  rival.Active = false;
            SetState(State.Finished);
        }

        void HandleTimeUp()
        {
            if (Current != State.Racing) return;
            Outcome = Result.Lost;
            if (player != null) player.ControlEnabled = false;
            if (rival != null)  rival.Active = false;
            SetState(State.GameOver);
        }

        void SetState(State s)
        {
            if (Current == s) return;
            Current = s;
            OnStateChanged?.Invoke(s);
        }
    }
}
