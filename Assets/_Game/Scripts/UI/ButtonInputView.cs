using UnityEngine;
using UnityEngine.EventSystems;
using OutRunGame.Input;

namespace OutRunGame.UI
{
    /// <summary>
    /// Liga um botão de UI (UGUI) a uma ação do TouchInputProvider via eventos de
    /// pointer (funciona com toque e mouse). Use um por botão, escolhendo a ação.
    ///
    /// SETUP:
    ///   • Canvas → 4 imagens/botões (Esquerda, Direita, Drift, Freio).
    ///   • Em cada um, adicione este componente, aponte "provider" e escolha "action".
    ///   • O objeto precisa ser "Raycast Target" (Image já é por padrão).
    ///
    /// TESTE ISOLADO:
    ///   • Pressionar/soltar o botão deve refletir no TouchInputProvider.
    /// </summary>
    public class ButtonInputView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum Action { Left, Right, Drift, Brake }

        [Tooltip("Provider de toque que recebe o estado deste botão.")]
        public TouchInputProvider provider;
        public Action action = Action.Left;

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);

        void OnDisable() => Set(false); // evita travar pressionado se a UI sumir

        void Set(bool held)
        {
            if (provider == null) return;
            switch (action)
            {
                case Action.Left:  provider.SetLeft(held);  break;
                case Action.Right: provider.SetRight(held); break;
                case Action.Drift: provider.SetDrift(held); break;
                case Action.Brake: provider.SetBrake(held); break;
            }
        }
    }
}
