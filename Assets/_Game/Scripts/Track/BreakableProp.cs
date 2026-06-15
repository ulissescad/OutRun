using UnityEngine;

namespace OutRunGame.Track
{
    /// <summary>
    /// Prop quebrável de beira de pista (poste, placa, lixeira). Ao ser atingido pelo
    /// jogador, o(s) filho(s) visual(is) se desprende(m), ganham física e voam — bom feel.
    /// SEM penalidade de velocidade ao carro (bater no poste é "de graça", diferente do tráfego).
    ///
    /// Estrutura esperada: este GameObject tem o Collider (trigger) e um filho com o mesh.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BreakableProp : MonoBehaviour
    {
        public float launchForce     = 8f;
        public float upForce         = 5f;
        public float torqueMagnitude = 12f;
        public float destroyDelay    = 3f;

        bool _triggered;

        void OnTriggerEnter(Collider other)
        {
            if (_triggered) return;
            // Aceita a tag no collider ou no rigidbody do jogador.
            bool isPlayer = other.CompareTag("Player") ||
                            (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));
            if (!isPlayer) return;
            _triggered = true;

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            Transform pusher = other.attachedRigidbody != null
                ? other.attachedRigidbody.transform : other.transform;
            Vector3 flyDir = pusher.forward;

            // Coleta filhos antes de deparentá-los (SetParent altera childCount).
            var children = new Transform[transform.childCount];
            for (int i = 0; i < transform.childCount; i++)
                children[i] = transform.GetChild(i);

            foreach (var child in children)
            {
                child.SetParent(null, true);
                var rb = child.gameObject.AddComponent<Rigidbody>();
                rb.AddForce(flyDir * launchForce + Vector3.up * upForce, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * torqueMagnitude, ForceMode.Impulse);
                Object.Destroy(child.gameObject, destroyDelay);
            }

            Object.Destroy(gameObject);
        }
    }
}
