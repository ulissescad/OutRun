using System;
using UnityEngine;

namespace OutRunGame.GameLoop
{
    /// <summary>
    /// Portão de checkpoint: ao ser cruzado pelo carro, concede bônus de tempo e
    /// avisa quem estiver ouvindo (RaceManager). Use um Collider marcado como Trigger,
    /// largo o bastante para cobrir a pista.
    ///
    /// SETUP:
    ///   • GameObject com BoxCollider (isTrigger = true) atravessando a pista.
    ///   • Defina "playerTag" igual à tag do carro (padrão "Player").
    ///
    /// TESTE ISOLADO:
    ///   • Dirija o carro pelo trigger; o Console loga e OnPassed dispara uma vez.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Segundos adicionados ao cruzar.")]
        public float timeBonus = 15f;
        [Tooltip("Tag do carro do jogador.")]
        public string playerTag = "Player";
        [Tooltip("Se verdadeiro, marca a linha de CHEGADA (fim do estágio).")]
        public bool isFinish = false;

        [Tooltip("Índice na ordem do trajeto (para validar sequência, opcional).")]
        public int order = 0;

        public bool Passed { get; private set; }

        /// <summary>Disparado ao cruzar: (este checkpoint).</summary>
        public event Action<Checkpoint> OnPassed;

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (Passed) return;
            if (!other.CompareTag(playerTag) &&
                !(other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag)))
                return;

            Passed = true;
            Debug.Log($"[Checkpoint] cruzado (order={order}, finish={isFinish}, +{timeBonus}s)", this);
            OnPassed?.Invoke(this);
        }

        public void ResetPassed() => Passed = false;
    }
}
