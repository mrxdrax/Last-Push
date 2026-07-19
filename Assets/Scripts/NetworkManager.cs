using UnityEngine;
using Fusion;
using System.Collections.Generic;

namespace LastPush.Networking
{
    /// <summary>
    /// Manages Photon Fusion networking. Singleton that persists across scenes.
    /// Handles player connection/disconnection and provides access to network state.
    /// </summary>
    public class NetworkManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        #region Inspector Variables

        [SerializeField]
        [Tooltip("Photon game version")]
        private string gameVersion = "1.0";

        [SerializeField]
        [Tooltip("Enable network debug logging")]
        private bool debugMode = false;

        #endregion

        #region Singleton

        private static NetworkManager instance;

        public static NetworkManager GetInstance()
        {
            if (instance == null)
            {
                GameObject go = new GameObject("NetworkManager");
                instance = go.AddComponent<NetworkManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }

        #endregion

        #region State

        private NetworkRunner networkRunner;
        private Dictionary<PlayerRef, NetworkPlayerData> playerData = new Dictionary<PlayerRef, NetworkPlayerData>();
        private PlayerRef localPlayerRef = PlayerRef.None;
        private bool isConnected = false;

        #endregion

        #region Events

        /// <summary>
        /// Fired when a player joins the session.
        /// Subscribe: NetworkManager.OnPlayerJoined += MyMethod;
        /// </summary>
        public static System.Action<PlayerRef> OnPlayerJoined;

        /// <summary>
        /// Fired when a player leaves the session.
        /// </summary>
        public static System.Action<PlayerRef> OnPlayerLeft;

        /// <summary>
        /// Fired when connected to Photon server.
        /// </summary>
        public static System.Action OnConnected;

        /// <summary>
        /// Fired when disconnected from Photon server.
        /// </summary>
        public static System.Action<string> OnDisconnected;

        /// <summary>
        /// Fired when connection fails.
        /// </summary>
        public static System.Action<string> OnConnectionError;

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

            // Find or create NetworkRunner
            networkRunner = FindObjectOfType<NetworkRunner>();
            if (networkRunner == null)
            {
                GameObject runnerGo = new GameObject("NetworkRunner");
                runnerGo.transform.parent = transform;
                networkRunner = runnerGo.AddComponent<NetworkRunner>();
                networkRunner.ProvideInput = true; // We provide input via PlayerInput
            }

            // Register for Fusion callbacks
            networkRunner.AddCallbacks(this);

            if (debugMode)
            {
                Debug.Log("[NetworkManager] Initialized");
            }
        }

        private void OnDestroy()
        {
            if (networkRunner != null)
            {
                networkRunner.RemoveCallbacks(this);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Get the Photon Fusion NetworkRunner instance.
        /// </summary>
        public NetworkRunner GetNetworkRunner()
        {
            return networkRunner;
        }

        /// <summary>
        /// Get the local player's PlayerRef.
        /// </summary>
        public PlayerRef GetLocalPlayerRef()
        {
            return localPlayerRef;
        }

        /// <summary>
        /// Check if connected to Photon network and running.
        /// </summary>
        public bool IsConnected()
        {
            return isConnected && networkRunner != null && networkRunner.IsRunning;
        }

        /// <summary>
        /// Get number of connected players in session.
        /// </summary>
        public int GetPlayerCount()
        {
            return playerData.Count;
        }

        /// <summary>
        /// Get list of all connected players.
        /// </summary>
        public List<PlayerRef> GetPlayers()
        {
            return new List<PlayerRef>(playerData.Keys);
        }

        /// <summary>
        /// Check if a PlayerRef is the local player.
        /// </summary>
        public bool IsLocalPlayer(PlayerRef playerRef)
        {
            return playerRef == localPlayerRef;
        }

        /// <summary>
        /// Get player data for a specific player.
        /// Returns null if player not found.
        /// </summary>
        public NetworkPlayerData GetPlayerData(PlayerRef playerRef)
        {
            if (playerData.TryGetValue(playerRef, out var data))
            {
                return data;
            }
            return null;
        }

        /// <summary>
        /// Get the game version string.
        /// </summary>
        public string GetGameVersion()
        {
            return gameVersion;
        }

        #endregion

        #region Fusion Callbacks

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (debugMode)
            {
                Debug.Log($"[NetworkManager] Player joined: {player}");
            }

            // Track player in dictionary
            playerData[player] = new NetworkPlayerData
            {
                playerRef = player,
                isLocal = player == runner.LocalPlayer
            };

            // Store reference to local player
            if (player == runner.LocalPlayer)
            {
                localPlayerRef = player;
            }

            // Broadcast event
            OnPlayerJoined?.Invoke(player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (debugMode)
            {
                Debug.Log($"[NetworkManager] Player left: {player}");
            }

            // Remove from tracking
            playerData.Remove(player);

            // Broadcast event
            OnPlayerLeft?.Invoke(player);
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            // Input is gathered by PlayerInput script and provided to Fusion
            // This callback is required by interface but input is handled elsewhere
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
        {
            if (debugMode)
            {
                Debug.LogWarning($"[NetworkManager] Missing input for player: {player}");
            }
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (debugMode)
            {
                Debug.Log($"[NetworkManager] Network shutdown: {shutdownReason}");
            }

            isConnected = false;
            playerData.Clear();
            localPlayerRef = PlayerRef.None;

            OnDisconnected?.Invoke(shutdownReason.ToString());
        }

        public void OnConnectedToServer(NetworkRunner runner)
        {
            if (debugMode)
            {
                Debug.Log("[NetworkManager] Connected to Photon server");
            }

            isConnected = true;
            OnConnected?.Invoke();
        }

        public void OnDisconnectedFromServer(NetworkRunner runner)
        {
            if (debugMode)
            {
                Debug.Log("[NetworkManager] Disconnected from Photon server");
            }

            isConnected = false;
            OnDisconnected?.Invoke("Disconnected from server");
        }

        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbacks.ConnectRequest request, byte[] token)
        {
            // Accept connection requests from other players
            request.Accept();
        }

        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            Debug.LogError($"[NetworkManager] Connection failed: {reason}");
            isConnected = false;
            OnConnectionError?.Invoke(reason.ToString());
        }

        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
        {
            // Custom simulation messages (not used currently)
        }

        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
        {
            // Session list updates handled by RoomManager
        }

        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
        {
            // Firebase authentication will use this in Phase 2
        }

        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
        {
            // Host migration (advanced feature for later)
        }

        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ArraySegment<byte> data)
        {
            // Reliable data channel (not used currently)
        }

        public void OnSceneLoadDone(NetworkRunner runner)
        {
            if (debugMode)
            {
                Debug.Log("[NetworkManager] Scene load complete");
            }
        }

        public void OnSceneLoadStart(NetworkRunner runner)
        {
            if (debugMode)
            {
                Debug.Log("[NetworkManager] Scene load started");
            }
        }

        #endregion
    }

    /// <summary>
    /// Data structure for tracking connected players.
    /// </summary>
    public class NetworkPlayerData
    {
        public PlayerRef playerRef;
        public bool isLocal;
    }
}