using UnityEngine;
using Fusion;
using System.Collections.Generic;
using System.Threading.Tasks;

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
        private bool isInRoom = false;
        private List<SessionInfo> availableSessions = new List<SessionInfo>();
        private Dictionary<PlayerRef, bool> playerReadyStates = new Dictionary<PlayerRef, bool>();
        private float autoStartTimer = 0f;
        private bool autoStartPending = false;
        private NetworkSceneManagerDefault sceneManager;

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

        #region Public API

        public async void CreateRoom(string roomName)
{
    if (string.IsNullOrEmpty(roomName))
    {
        Debug.LogError("[RoomManager] Room name empty");
        return;
    }

    NetworkManager netMgr = NetworkManager.GetInstance();
    NetworkRunner runner = netMgr.GetNetworkRunner();

    if (runner == null)
    {
        Debug.LogError("[RoomManager] NetworkRunner unavailable");
        return;
    }

    if (sceneManager == null)
    {
        sceneManager = GetComponent<NetworkSceneManagerDefault>();
        if (sceneManager == null)
        {
            sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();
        }
    }

    var startGameArgs = new StartGameArgs()
    {
        GameMode = GameMode.Host,
        SessionName = roomName,
        PlayerCount = maxPlayers,
        Scene = SceneRef.FromIndex(1),
        SceneManager = sceneManager
    };

    StartGameResult result = await runner.StartGame(startGameArgs);

    if (result.Ok)
    {
        currentRoomName = roomName;
        isInRoom = true;
        OnRoomCreated?.Invoke(roomName);

        if (debugMode)
        {
            Debug.Log($"[RoomManager] Room created successfully: {roomName}");
        }
    }
    else
    {
        Debug.LogError($"[RoomManager] Failed to start game: {result.ShutdownReason}");
    }
}

       public async void JoinRoom(string roomName)
{
    if (string.IsNullOrWhiteSpace(roomName))
    {
        OnJoinFailed?.Invoke("Room name cannot be empty.");
        Debug.LogError("[RoomManager] Room name empty");
        return;
    }

    NetworkManager netMgr = NetworkManager.GetInstance();
    NetworkRunner runner = netMgr.GetNetworkRunner();

    if (runner == null)
    {
        OnJoinFailed?.Invoke("Network unavailable.");
        Debug.LogError("[RoomManager] NetworkRunner unavailable");
        return;
    }

    if (runner.IsRunning)
    {
        OnJoinFailed?.Invoke("Already connected to a room.");
        Debug.LogWarning("[RoomManager] Already connected.");
        return;
    }

    if (sceneManager == null)
    {
        sceneManager = GetComponent<NetworkSceneManagerDefault>();
        if (sceneManager == null)
        {
            sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();
        }
    }

    var startGameArgs = new StartGameArgs()
    {
        GameMode = GameMode.Client,
        SessionName = roomName,
        SceneManager = sceneManager
    };

    StartGameResult result = await runner.StartGame(startGameArgs);

    if (result.Ok)
    {
        currentRoomName = roomName;
        isInRoom = true;
        OnRoomJoined?.Invoke(roomName);

        if (debugMode)
            Debug.Log($"[RoomManager] Room joined: {roomName}");

        return;
    }

    string errorMessage;

    switch (result.ShutdownReason)
    {
        case ShutdownReason.GameNotFound:
            errorMessage = "Room not found.";
            break;

        case ShutdownReason.GameIsFull:
            errorMessage = "Room is full.";
            break;

        case ShutdownReason.ConnectionRefused:
            errorMessage = "Connection refused.";
            break;

        case ShutdownReason.ConnectionTimeout:
        case ShutdownReason.OperationTimeout:
        case ShutdownReason.PhotonCloudTimeout:
            errorMessage = "Connection timed out.";
            break;

        default:
            errorMessage = $"Join failed ({result.ShutdownReason})";
            break;
    }

    Debug.LogError($"[RoomManager] {errorMessage}");
    OnJoinFailed?.Invoke(errorMessage);
}
        public void LeaveRoom()
        {
            NetworkManager netMgr = NetworkManager.GetInstance();
            NetworkRunner runner = netMgr.GetNetworkRunner();

            if (runner != null)
            {
                runner.Shutdown();
            }

            currentRoomName = "";
            isInRoom = false;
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
            return isInRoom;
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