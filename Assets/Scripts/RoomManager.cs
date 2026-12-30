using UnityEngine;
using Fusion;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace LastPush.Networking
{
    public class RoomManager : MonoBehaviour
    {
        #region Singleton

        private static RoomManager instance;

        public static RoomManager GetInstance()
        {
            if (instance == null)
            {
                GameObject go = new GameObject("RoomManager");
                instance = go.AddComponent<RoomManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }

        #endregion

        #region Inspector

        [SerializeField]
        [Range(2, 4)]
        private int minPlayersToStart = 2;

        [SerializeField]
        [Range(2, 4)]
        private int maxPlayers = 4;

        [SerializeField]
        [Range(0.5f, 5f)]
        private float autoStartDelay = 1f;

        [SerializeField]
        private bool debugMode = false;

        #endregion

        #region State

        private string currentRoomName = "";
        private List<SessionInfo> availableSessions = new List<SessionInfo>();
        private Dictionary<PlayerRef, bool> playerReadyStates = new Dictionary<PlayerRef, bool>();
        private float autoStartTimer = 0f;
        private bool autoStartPending = false;
        private bool isConnecting = false;
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";

        #endregion

        #region Events
    public static System.Action<string> OnRoomCreated;
    public static System.Action<string> OnRoomJoined;
    public static System.Action OnRoomLeft;
    public static System.Action<List<SessionInfo>> OnRoomListUpdated;
    public static System.Action OnGameStarting;
    public static System.Action<string> OnJoinFailed;
        #endregion

        #region Lifecycle

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (autoStartPending)
            {
                autoStartTimer -= Time.deltaTime;
                if (autoStartTimer <= 0f)
                {
                    autoStartPending = false;
                    OnGameStarting?.Invoke();
                }
            }
        }

        #endregion

        #region Public API Calls

        public bool IsBusy()
        {
            NetworkRunner runner = NetworkManager.GetInstance()?.GetNetworkRunner();
            return isConnecting || (runner != null && runner.IsRunning);
        }

        // The runner only while it is fully connected to a room, otherwise null.
        public NetworkRunner GetConnectedRunner()
        {
            NetworkRunner runner = NetworkManager.GetInstance()?.GetNetworkRunner();
            return !isConnecting && runner != null && runner.IsRunning ? runner : null;
        }

        public int GetMinPlayersToStart()
        {
            return minPlayersToStart;
        }

        public async void CreateRoom(string roomName)
        {
            await Connect(GameMode.Host, roomName);
        }

        public async void JoinRoom(string roomName)
        {
            await Connect(GameMode.Client, roomName);
        }

        private async Task Connect(GameMode mode, string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
            {
                OnJoinFailed?.Invoke("Room name cannot be empty.");
                return;
            }

            NetworkManager netMgr = NetworkManager.GetInstance();

            if (netMgr == null)
            {
                OnJoinFailed?.Invoke("Network unavailable. Start from Bootstrap scene.");
                return;
            }

            if (IsBusy())
            {
                Debug.LogWarning("[RoomManager] Already connecting or connected.");
                return;
            }

            isConnecting = true;
            NetworkRunner runner = netMgr.CreateRunner();

            var startGameArgs = new StartGameArgs()
            {
                GameMode = mode,
                SessionName = roomName,
                SceneManager = runner.GetComponent<NetworkSceneManagerDefault>()
            };

            if (mode == GameMode.Host)
            {
                startGameArgs.PlayerCount = maxPlayers;
            }

            StartGameResult result = await runner.StartGame(startGameArgs);
            isConnecting = false;

            if (result.Ok)
            {
                currentRoomName = roomName;

                if (mode == GameMode.Host)
                    OnRoomCreated?.Invoke(roomName);
                else
                    OnRoomJoined?.Invoke(roomName);

                if (debugMode)
                    Debug.Log($"[RoomManager] {mode} connected: {roomName}");

                return;
            }

            string errorMessage;

            switch (result.ShutdownReason)
            {
                case ShutdownReason.GameNotFound:
                    errorMessage = "Room not found or match already started.";
                    break;

                case ShutdownReason.GameIsFull:
                    errorMessage = "Room is full.";
                    break;

                case ShutdownReason.GameClosed:
                    errorMessage = "Match already started.";
                    break;

                case ShutdownReason.ConnectionRefused:
                    errorMessage = "Connection refused.";
                    break;

                case ShutdownReason.ConnectionTimeout:
                case ShutdownReason.OperationTimeout:
                case ShutdownReason.PhotonCloudTimeout:
                    errorMessage = "Connection timed out.";
                    break;

                case ShutdownReason.ServerInRoom:
                case ShutdownReason.GameIdAlreadyExists:
                    errorMessage = "Room name already in use.";
                    break;

                default:
                    errorMessage = $"Connection failed ({result.ShutdownReason})";
                    break;
            }

            // A missing or full room is a normal outcome, not a code error.
            Debug.LogWarning($"[RoomManager] {errorMessage}");
            OnJoinFailed?.Invoke(errorMessage);
        }

        // Host only. Fusion loads the scene and every client follows.
        public void StartGame()
        {
            NetworkRunner runner = NetworkManager.GetInstance()?.GetNetworkRunner();

            if (runner == null || !runner.IsRunning || !runner.IsServer)
            {
                OnJoinFailed?.Invoke("Only the host can start the game.");
                return;
            }

            int playerCount = 0;
            foreach (PlayerRef player in runner.ActivePlayers)
                playerCount++;

            if (playerCount < minPlayersToStart)
            {
                OnJoinFailed?.Invoke($"Need at least {minPlayersToStart} players.");
                return;
            }

            if (runner.IsSceneManagerBusy)
                return;

            int gameplayIndex = SceneUtility.GetBuildIndexByScenePath(GameplayScenePath);

            if (gameplayIndex < 0)
            {
                Debug.LogError($"[RoomManager] {GameplayScenePath} is not in the Build Profiles scene list.");
                return;
            }

            // No joining once the match has started.
            runner.SessionInfo.IsOpen = false;

            OnGameStarting?.Invoke();
            runner.LoadScene(SceneRef.FromIndex(gameplayIndex), LoadSceneMode.Single);
        }

        public void LeaveRoom()
        {
            NetworkRunner runner = NetworkManager.GetInstance()?.GetNetworkRunner();

            if (runner != null)
            {
                runner.Shutdown();
            }

            currentRoomName = "";
            playerReadyStates.Clear();
            autoStartPending = false;

            OnRoomLeft?.Invoke();
        }

        public string GetCurrentRoomName()
        {
            return currentRoomName;
        }

        public bool IsInRoom()
        {
            NetworkRunner runner = NetworkManager.GetInstance()?.GetNetworkRunner();
            return runner != null && runner.IsRunning;
        }

        public int GetMaxPlayers()
        {
            return maxPlayers;
        }

        public void UpdateRoomList(List<SessionInfo> sessions)
        {
            availableSessions = new List<SessionInfo>(sessions);
            OnRoomListUpdated?.Invoke(sessions);
        }

        #endregion
    }
}