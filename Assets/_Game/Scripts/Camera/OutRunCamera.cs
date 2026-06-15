using UnityEngine;
using OutRunGame.Core;
using OutRunGame.Vehicle;

namespace OutRunGame.CameraRig
{
    public class OutRunCamera : MonoBehaviour
    {
        [Header("Alvo")]
        public ArcadeCarController target;

        [Header("Config (CameraConfig.asset)")]
        public CameraConfig config;

        Camera _cam;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = GetComponentInChildren<Camera>();
        }

        void LateUpdate()
        {
            if (target == null) return;

            // FOV dinâmico proporcional à velocidade — sensação de velocidade OutRun.
            if (config != null && config.speedFov && _cam != null)
            {
                float targetFov = Mathf.Lerp(config.fovBase, config.fovTop, target.Speed01);
                float fovAlpha  = 1f - Mathf.Exp(-config.fovLerpSpeed * Time.deltaTime);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovAlpha);
            }

            Vector3 offset = config != null ? config.cameraOffset  : new Vector3(0f, 3f, -6f);
            float pullBack  = config != null ? config.speedPullBack : 2f;
            offset.z -= pullBack * target.Speed01;

            Vector3 desiredPos = target.transform.TransformPoint(offset);

            // Mira acima do carro: quanto maior, mais a câmera olha pra cima e o carro
            // desce no enquadramento (equilibra o espaço vazio em cima/embaixo).
            float lookHeight = config != null ? config.lookAtHeight : 2.5f;
            Quaternion desiredRot = Quaternion.LookRotation(
                (target.transform.position + Vector3.up * lookHeight) - desiredPos);

            // Decaimento exponencial: garante o mesmo "feel" em qualquer FPS.
            float smoothPos = config != null ? config.cameraSmoothPos : 5f;
            float smoothRot = config != null ? config.cameraSmoothRot : 4f;
            float posAlpha  = 1f - Mathf.Exp(-smoothPos * Time.deltaTime);
            float rotAlpha  = 1f - Mathf.Exp(-smoothRot * Time.deltaTime);

            transform.position = Vector3.Lerp(transform.position, desiredPos, posAlpha);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, rotAlpha);
        }
    }
}
