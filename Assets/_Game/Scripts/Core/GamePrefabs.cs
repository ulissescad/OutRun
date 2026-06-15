using UnityEngine;

namespace OutRunGame.Core
{
    /// <summary>
    /// Registro central de todos os prefabs e configs do jogo.
    /// Criado/atualizado por PrefabFactory (menu OutRun → Criar/Atualizar Prefabs).
    /// Sobrevive ao rebuild de cena — edite os configs no Inspector para ajuste fino.
    /// </summary>
    [CreateAssetMenu(fileName = "GamePrefabs", menuName = "OutRun/Game Prefabs")]
    public class GamePrefabs : ScriptableObject
    {
        [Header("Veículos")]
        public GameObject playerCar;
        public GameObject rivalCar;

        [Header("Tráfego")]
        public GameObject trafficCompact;
        public GameObject trafficMedium;
        public GameObject trafficLarge;

        [Header("Portões")]
        public GameObject checkpointGate;
        public GameObject finishGate;

        [Header("Props laterais")]
        public GameObject propPost;
        public GameObject propTree;
        public GameObject propBin;
        public GameObject propBusStop;

        [Header("Configs de tuning (sobrevivem ao rebuild)")]
        public TrafficConfig     trafficConfig;
        public PropScatterConfig propScatterConfig;
        public RoadConfig        roadConfig;
        public RaceConfig        raceConfig;
        public CameraConfig      cameraConfig;
        public TrackLayoutConfig trackLayoutConfig;
    }
}
