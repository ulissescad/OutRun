using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Parâmetros tunáveis da câmera third-person e efeitos de velocidade.
    /// Editado no Inspector sem rebuild de cena.
    /// </summary>
    [CreateAssetMenu(fileName = "CameraConfig", menuName = "OutRun/Camera Config")]
    public class CameraConfig : ScriptableObject
    {
        [Header("Follow")]
        [Tooltip("Offset local (X, Y, Z) da câmera em relação ao carro em repouso.")]
        public Vector3 cameraOffset    = new(0f, 3f, -6f);
        [Tooltip("Suavidade de posição (exp decay). Maior = segue mais rápido.")]
        public float   cameraSmoothPos = 5f;
        [Tooltip("Suavidade de rotação (exp decay). Maior = aponta mais rápido.")]
        public float   cameraSmoothRot = 4f;
        [Tooltip("Recuo extra no Z local em velocidade máxima (Speed01 = 1).")]
        public float   speedPullBack   = 2f;
        [Tooltip("Altura do ponto de mira acima do carro. Maior = câmera olha mais pra " +
                 "cima e o carro desce no enquadramento (menos espaço vazio em cima).")]
        public float   lookAtHeight    = 2.5f;

        [Header("FOV dinâmico")]
        [Tooltip("Liga o ramp de FOV proporcional à velocidade.")]
        public bool  speedFov       = true;
        [Tooltip("FOV em velocidade baixa / parado.")]
        public float fovBase        = 60f;
        [Tooltip("FOV na velocidade máxima (Speed01 = 1).")]
        public float fovTop         = 85f;
        [Tooltip("Suavidade da transição do FOV (maior = responde mais rápido).")]
        public float fovLerpSpeed   = 4f;

        [Header("Efeitos (placeholder)")]
        [Tooltip("Intensidade do motion blur (0–1). Requer Volume URP com Motion Blur.")]
        [Range(0f, 1f)] public float motionBlurIntensity = 0.5f;
        [Tooltip("Amplitude do screen shake (m) em alta velocidade / impacto.")]
        public float screenShakeAmount = 0.15f;
    }
}
