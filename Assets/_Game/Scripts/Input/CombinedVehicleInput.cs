using UnityEngine;

namespace OutRunGame.Input
{
    /// <summary>
    /// Agrega várias fontes IVehicleInput no mesmo veículo (ex.: KeyboardInputProvider
    /// para teste no editor + TouchInputProvider para o build mobile), para que o carro
    /// responda a qualquer uma que esteja ativa.
    ///
    ///   • Steer  → a fonte de maior magnitude (quem estiver esterçando vence).
    ///   • Drift/Brake → OR lógico (qualquer fonte pressionada aciona).
    ///
    /// Não é MonoBehaviour: é construído em Awake do consumidor a partir dos
    /// componentes IVehicleInput do GameObject. Assim o wiring some — basta ter os
    /// providers no carro.
    /// </summary>
    public sealed class CombinedVehicleInput : IVehicleInput
    {
        readonly IVehicleInput[] _sources;

        public CombinedVehicleInput(IVehicleInput[] sources)
            => _sources = sources ?? System.Array.Empty<IVehicleInput>();

        public float Steer
        {
            get
            {
                float s = 0f;
                foreach (var i in _sources)
                {
                    float v = i.Steer;
                    if (Mathf.Abs(v) > Mathf.Abs(s)) s = v;
                }
                return s;
            }
        }

        public bool DriftHeld
        {
            get { foreach (var i in _sources) if (i.DriftHeld) return true; return false; }
        }

        public bool BrakeHeld
        {
            get { foreach (var i in _sources) if (i.BrakeHeld) return true; return false; }
        }

        /// <summary>
        /// Resolve a fonte de input de um consumidor: usa o inputSource explícito se for
        /// IVehicleInput; senão agrega TODOS os IVehicleInput do próprio GameObject.
        /// </summary>
        public static IVehicleInput Resolve(MonoBehaviour explicitSource, Component owner)
        {
            if (explicitSource is IVehicleInput src) return src;

            var all = owner.GetComponents<IVehicleInput>();
            if (all.Length == 0) return null;
            if (all.Length == 1) return all[0];
            return new CombinedVehicleInput(all);
        }
    }
}
