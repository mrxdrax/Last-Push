using UnityEngine;
using Fusion;
using System.Collections.Generic;

namespace LastPush.Networking
{
    /// <summary>
    /// Manages Photon room creation, joining, and player ready states.
    /// Handles game start logic when all players are ready.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        #region Inspector Variables

        [SerializeField]
        [Range(2, 4)]
        [Tooltip("Minimum players required to start game")]
        private int minPlayersToStart = 2;

        [SerializeField]
        [Range(2, 4)]
        [Tooltip("Maximum players per room")]
        private int maxPlayers = 4;

        [SerializeField]
        [Range(0.5f, 5f)]
        [Tooltip("Delay before starting after all players ready")]
        private float autoStartDelay = 1f;

        [SerializeField]
        [Tooltip("Enable room debug logging")]
        private bool debugMode = false;

        #endregion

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

        #region State

        private string currentRoomName = "";
        private Dictionary<PlayerRef, bool> playerReadyStates = new Dictionary<PlayerRef, bool>();
        private List<SessionInfo> availableSessions = new List<SessionInfo>();
        private bool isInRoom = false;
        private float autoStartTimer = 0f;
        private bool autoStartPending = false;

        #endregion

        #region Events

        /// <summary>
        /// Fired when room is successfully created.
        /// </summary>
        public static System.Action<string> OnRoomCreated;

        /// <summary>
        /// Fired when successfully joined a room.
        /// </summary>
        public static System.Action<string> OnRoomJoined;

        /// <summary>
        /// Fired when a player's ready state changes.
        /// </summary>
        public static System.Action<PlayerRef, bool> OnPlayerReadyChanged;

        /// <summary>
        /// Fired when leaving room.
        /// </summary>
        public static System.Action OnRoomLeft;

        /// <summary>
        /// Fired when game is about to start.
        /// </summary>
        public static System.Action OnGameStarting;

        /// <summary>
        /// Fired when room list updates (from server).
        /// Subscribe to show available rooms in lobby.
        /// </summary>
        public static System.Action<List<SessionInfo>> OnRoomListUpdated;

        /// <summary>
        /// Fired when starting game fails.
        /// </summary>
        public static System.Action<string> OnGameStartFailed;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            // Enforce singleton pattern
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            if (debugMode)
            {
                Debug.Log("[RoomManager] Initialized");
            }
        }

        private void Update()
        {
            // Handle auto-start countdown
            if (autoStartPending)
            {
                autoStartTimer -= Time.deltaTime;
                if (autoStartTimer <= 0f)
                {
                    autoStartPending = false;
                    ActuallyStartGame();
                }
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Create a new room with given name.
        /// </summary>
        public void CreateRoom(string roomName)
        {
            if (roomName.Length == 0)
            {
                Debug.LogError("[RoomManager] Room name cannot be empty");
                return;
            }

            NetworkManager netMgr = NetworkManager.GetInstance();
            NetworkRunner runner = netMgr.GetNetworkRunner();

            if (runner == null)
            {
                Debug.LogError("[RoomManager] NetworkRunner not available");
                OnGameStartFailed?.Invoke("NetworkRunner not available");
                return;
            }

            if (debugMode)
            {
                Debug.Log($"[RoomManager] Creating room: {roomName}");
            }

            // Set up room properties
            var roomProperties = new Dictionary<string, SessionProperty>
            {
                { "MaxPlayers", maxPlayers },
                { "IsStarting", false }
            };

            var startGameArgs = new StartGameArgs()
            {
                GameMode = GameMode.Shared,
                SessionName = roomName,
                SessionProperties = roomProperties,
                OnBeforeStart = OnBeforeGameStart
            };

            var result = runner.StartGame(startGameArgs);

            if (result != StartGameResult.Ok)
            {
                Debug.LogError($"[RoomManager] Failed to create room: {result}");
                OnGameStartFailed?.Invoke($"Failed to create room: {result}");
                return;
            }

            currentRoomName = roomName;
            isInRoom = true;
            playerReadyStates.Clear();

            OnRoomCreated?.Invoke(roomName);
        }

        /// <summary>
        /// Join an existing room by name.
        /// </summary>
        public void JoinRoom(string roomName)
        {
            if (roomName.Length == 0)
            {
                Debug.LogError("[RoomManager] Room name cannot be empty");
                return;
            }

            NetworkManager netMgr = NetworkManager.GetInstance();
            NetworkRunner runner = netMgr.GetNetworkRunner();

            if (runner == null)
            {
                Debug.LogError("[RoomManager] NetworkRunner not available");
                OnGameStartFailed?.Invoke("NetworkRunner not available");
                return;
            }

            if (debugMode)
            {
                Debug.Log($"[RoomManager] Joining room: {roomName}");
            }

            var startGameArgs = new StartGameArgs()
            {
                GameMode = GameMode.Shared,
                SessionName = roomName,
                OnBeforeStart = OnBeforeGameStart
            };

            var result = runner.StartGame(startGameArgs);

            if (result != StartGameResult.Ok)
            {
                Debug.LogError($"[RoomManager] Failed to join room: {result}");
                OnGameStartFailed?.Invoke($"Failed to join room: {result}");
                return;
            }

            currentRoomName = roomName;
            isInRoom = true;
            playerReadyStates.Clear();

            OnRoomJoined?.Invoke(roomName);
        }

        /// <summary>
        /// Leave current room and return to lobby.
        /// </summary>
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

            if (debugMode)
            {
                Debug.Log("[RoomManager] Left room");
            }

            OnRoomLeft?.Invoke();
        }

        /// <summary>
        /// Set local player's ready state.
        /// </summary>
        public void SetPlayerReady(bool ready)
        {
            NetworkManager netMgr = NetworkManager.GetInstance();
            PlayerRef localPlayer = netMgr.GetLocalPlayerRef();

            if (localPlayer == PlayerRef.None)
            {
                Debug.LogWarning("[RoomManager] Local player ref not set");
                return;
            }

            if (!playerReadyStates.ContainsKey(localPlayer))
            {
                playerReadyStates[localPlayer] = false;
            }

            playerReadyStates[localPlayer] = ready;

            if (debugMode)
            {
                Debug.Log($"[RoomManager] Player {localPlayer} ready: {ready}");
            }

            OnPlayerReadyChanged?.Invoke(localPlayer, ready);

            // Check if game should start
            CheckGameStartConditions();
        }

        /// <summary>
        /// Get current room name.
        /// </summary>
        public string GetCurrentRoomName()
        {
            return currentRoomName;
        }

        /// <summary>
        /// Check if currently in a room.
        /// </summary>
        public bool IsInRoom()
        {
            return isInRoom;
        }

        /// <summary>
        /// Get number of players in current room.
        /// </summary>
        public int GetPlayerCount()
        {
            NetworkManager netMgr = NetworkManager.GetInstance();
            return netMgr.GetPlayerCount();
        }

        /// <summary>
        /// Check if local player is ready.
        /// </summary>
        public bool IsLocalPlayerReady()
        {
            NetworkManager netMgr = NetworkManager.GetInstance();
            PlayerRef localPlayer = netMgr.GetLocalPlayerRef();

            if (localPlayer == PlayerRef.None)
                return false;

            if (playerReadyStates.TryGetValue(localPlayer, out var ready))
                return ready;

            return false;
        }

        /// <summary>
        /// Check if all players in room are ready.
        /// </summary>
        public bool AreAllPlayersReady()
        {
            NetworkManager netMgr = NetworkManager.GetInstance();
            int playerCount = netMgr.GetPlayerCount();

            if (playerCount < minPlayersToStart)
                return false;

            if (playerReadyStates.Count < playerCount)
                return false;

            foreach (var kvp in playerReadyStates)
            {
                if (!kvp.Value)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Get list of available rooms (called from lobby UI).
        /// </summary>
        public List<SessionInfo> GetAvailableSessions()
        {
            return new List<SessionInfo>(availableSessions);
        }

        #endregion

        #region Internal Methods

        private void OnBeforeGameStart(StartGameArgs args)
        {
            if (debugMode)
            {
                Debug.Log("[RoomManager] OnBeforeStart called");
            }
        }

        private void CheckGameStartConditions()
        {
            if (!isInRoom)
                return;

            if (!AreAllPlayersReady())
                return;

            if (autoStartPending)
                return;

            if (debugMode)
            {
                Debug.Log("[RoomManager] All players ready, starting game");
            }

            autoStartPending = true;
            autoStartTimer = autoStartDelay;
        }

        private void ActuallyStartGame()
        {
            if (debugMode)
            {
                Debug.Log("[RoomManager] Starting game now");
            }

            OnGameStarting?.Invoke();

            // Load gameplay scene (GameManager handles this)
            Core.GameManager.GetInstance().LoadGameplay();
        }

        // Called by NetworkManager when room list updates
        public void UpdateRoomList(List<SessionInfo> sessions)
        {
            availableSessions = new List<SessionInfo>(sessions);
            OnRoomListUpdated?.Invoke(sessions);
        }

        #endregion
    }
}