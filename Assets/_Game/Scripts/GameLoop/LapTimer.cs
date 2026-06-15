using System;
using UnityEngine;
using OutRunGame.Core;

namespace OutRunGame.GameLoop
{
    /// <summary>
    /// Cronômetro REGRESSIVO estilo OutRun: o tempo escoa; cruzar checkpoints
    /// adiciona segundos. Se zerar, dispara OnTimeUp (game over).
    ///
    /// É puramente lógico (sem UI). O HUD lê TimeRemaining; o RaceManager controla
    /// quando roda via Running.
    ///
    /// TESTE ISOLADO:
    ///   • Ative Running, observe TimeRemaining cair; chame AddTime e veja subir;
    ///     deixe zerar e confirme o evento OnTimeUp.
    /// </summary>
    public class LapTimer : MonoBehaviour
    {
        [Header("Config (RaceConfig.asset)")]
        public RaceConfig config;

        [Tooltip("Fallback se config não estiver atribuído.")]
        public float startTime = 60f;
        public float maxTime   = 0f;

        public float TimeRemaining { get; private set; }
        public bool Running { get; set; }
        public bool Expired { get; private set; }

        /// <summary>Disparado uma vez quando o tempo chega a zero.</summary>
        public event Action OnTimeUp;
        /// <summary>Disparado quando tempo é adicionado (segundos adicionados).</summary>
        public event Action<float> OnTimeAdded;

        void OnEnable() => ResetTimer();

        public void ResetTimer()
        {
            float t = config != null ? config.startTime : startTime;
            TimeRemaining = t;
            Expired = false;
        }

        public void AddTime(float seconds)
        {
            if (Expired || seconds <= 0f) return;
            TimeRemaining += seconds;
            float cap = config != null ? config.maxTime : maxTime;
            if (cap > 0f) TimeRemaining = Mathf.Min(TimeRemaining, cap);
            OnTimeAdded?.Invoke(seconds);
        }

        void Update()
        {
            if (!Running || Expired) return;

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                Expired = true;
                Running = false;
                OnTimeUp?.Invoke();
            }
        }
    }
}
