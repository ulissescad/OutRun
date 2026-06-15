using UnityEngine;
using UnityEngine.InputSystem.UI;

namespace OutRunGame.UI
{
    /// <summary>
    /// Garante, em runtime, que o InputSystemUIInputModule tenha as ações padrão
    /// (point/click) atribuídas — sem isso o TOQUE não chega aos botões no Android.
    /// Segurança caso a atribuição feita no editor não persista no build.
    /// </summary>
    [RequireComponent(typeof(InputSystemUIInputModule))]
    public class UIInputBootstrap : MonoBehaviour
    {
        void Awake()
        {
            var module = GetComponent<InputSystemUIInputModule>();
            if (module != null && module.actionsAsset == null)
                module.AssignDefaultActions();
        }
    }
}
