using UnityEngine;
using Fusion;
using System.Collections.Generic;

namespace LastPush.Gameplay
{
    /// <summary>
    /// Spawns players in the gameplay scene when they join the network.
    /// Handles setup of PlayerNetwork and PlayerController components.
    /// Manages player lifecycle (spawn/despawn).
    /// </summary>
    public class PlayerSpawner : MonoBehaviour
    {
        #region Inspector Variables

        [SerializeField]
        [Tooltip("Player prefab to instantiate")]
        private GameObject playerPrefab;

        [SerializeField]
        [Tooltip("Spawn positions for players (leave empty for circle spawn)")]
        private Transform[] spawnPoints = new Transform[0];

        [SerializeField]
        [Tooltip("Randomize spawn point selection")]
        private bool randomizeSpawnOrder = false;

        [SerializeField]
        [Tooltip("Enable spawn debug logging")]
        private bool debugMode = false;

        #endregion

        #region State

        private Dictionary<PlayerRef, GameObject> spawnedPlayers = new Dictionary<PlayerRef, GameObject>();
        private List<PlayerRef> spawnedPlayersList = new List<PlayerRef>();
        private int nextSpawnIndex = 0;

        #endregion

        #region Events

        /// <summary>
        /// Fired when a player is successfully spawned.
        /// </summary>
        public static System.Action<PlayerRef, GameObject> OnPlayerSpawned;

        /// <summary>
        /// Fired when a player is despawned.
        /// </summary>
        public static System.Action<PlayerRef> OnPlayerDespawned;

        #endregion

        #region Lifecycle

        private void OnEnable()
        {
            // Subscribe to network events
            NetworkManager.OnPlayerJoined += OnNetworkPlayerJoined;
            NetworkManager.OnPlayerLeft += OnNetworkPlayerLeft;

            // Spawn any players already connected (handles scene load case)
            NetworkManager networkManager = NetworkManager.GetInstance();
            List<PlayerRef> connectedPlayers = networkManager.GetPlayers();

            foreach (PlayerRef playerRef in connectedPlayers)
            {
                if (!spawnedPlayers.ContainsKey(playerRef))
                {
                    SpawnPlayer(playerRef);
                }
            }

            if (debugMode && connectedPlayers.Count > 0)
            {
                Debug.Log($"[PlayerSpawner] Spawned {connectedPlayers.Count} existing players");
            }
        }

        private void OnDisable()
        {
            // Unsubscribe from network events
            NetworkManager.OnPlayerJoined -= OnNetworkPlayerJoined;
            NetworkManager.OnPlayerLeft -= OnNetworkPlayerLeft;
        }

        #endregion

        #region Network Callbacks

        private void OnNetworkPlayerJoined(PlayerRef playerRef)
        {
            // Only spawn if not already spawned (handles late join)
            if (!spawnedPlayers.ContainsKey(playerRef))
            {
                SpawnPlayer(playerRef);
            }
        }

        private void OnNetworkPlayerLeft(PlayerRef playerRef)
        {
            DespawnPlayer(playerRef);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Get list of all spawned player refs.
        /// </summary>
        public List<PlayerRef> GetSpawnedPlayers()
        {
            return new List<PlayerRef>(spawnedPlayersList);
        }

        /// <summary>
        /// Get GameObject for a spawned player.
        /// Returns null if player not spawned.
        /// </summary>
        public GameObject GetPlayerGameObject(PlayerRef playerRef)
        {
            if (spawnedPlayers.TryGetValue(playerRef, out GameObject go))
            {
                return go;
            }
            return null;
        }

        /// <summary>
        /// Get PlayerController for a spawned player.
        /// Returns null if player not spawned or component missing.
        /// </summary>
        public PlayerController GetPlayerController(PlayerRef playerRef)
        {
            GameObject playerGo = GetPlayerGameObject(playerRef);
            if (playerGo != null)
            {
                return playerGo.GetComponent<PlayerController>();
            }
            return null;
        }

        /// <summary>
        /// Get count of spawned players.
        /// </summary>
        public int GetSpawnedPlayerCount()
        {
            return spawnedPlayers.Count;
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Spawn a player at appropriate spawn position with setup.
        /// </summary>
        private void SpawnPlayer(PlayerRef playerRef)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[PlayerSpawner] Player prefab not assigned");
                return;
            }

            // Get spawn position
            Vector3 spawnPos = GetSpawnPosition();

            // Instantiate player prefab
            GameObject playerGo = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            playerGo.name = $"Player_{playerRef}";

            // Get PlayerNetwork component and setup
            PlayerNetwork playerNetwork = playerGo.GetComponent<PlayerNetwork>();
            if (playerNetwork != null)
            {
                playerNetwork.SetupNetworkPlayer(playerRef);
            }
            else
            {
                Debug.LogError($"[PlayerSpawner] Player prefab missing PlayerNetwork component");
            }

            // Get PlayerController component and setup
            PlayerController playerController = playerGo.GetComponent<PlayerController>();
            if (playerController != null)
            {
                NetworkManager networkManager = NetworkManager.GetInstance();
                bool isLocal = networkManager.IsLocalPlayer(playerRef);
                playerController.SetupPlayer(playerRef, isLocal);
            }
            else
            {
                Debug.LogError($"[PlayerSpawner] Player prefab missing PlayerController component");
            }

            // Track the spawned player
            spawnedPlayers[playerRef] = playerGo;
            spawnedPlayersList.Add(playerRef);

            // Fire event
            OnPlayerSpawned?.Invoke(playerRef, playerGo);

            if (debugMode)
            {
                Debug.Log($"[PlayerSpawner] Spawned player {playerRef} at position {spawnPos}");
            }
        }

        /// <summary>
        /// Despawn a player and clean up.
        /// </summary>
        private void DespawnPlayer(PlayerRef playerRef)
        {
            if (spawnedPlayers.TryGetValue(playerRef, out GameObject playerGo))
            {
                // Destroy the GameObject
                Destroy(playerGo);

                // Remove from tracking
                spawnedPlayers.Remove(playerRef);
                spawnedPlayersList.Remove(playerRef);

                // Fire event
                OnPlayerDespawned?.Invoke(playerRef);

                if (debugMode)
                {
                    Debug.Log($"[PlayerSpawner] Despawned player {playerRef}");
                }
            }
        }

        /// <summary>
        /// Get spawn position for next player.
        /// Uses assigned spawn points or generates circle spawn.
        /// </summary>
        private Vector3 GetSpawnPosition()
        {
            // If spawn points assigned, use them
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Vector3 pos;

                if (randomizeSpawnOrder)
                {
                    // Pick random spawn point
                    int randomIndex = Random.Range(0, spawnPoints.Length);
                    pos = spawnPoints[randomIndex].position;
                }
                else
                {
                    // Cycle through spawn points in order
                    pos = spawnPoints[nextSpawnIndex].position;
                    nextSpawnIndex = (nextSpawnIndex + 1) % spawnPoints.Length;
                }

                return pos;
            }

            // Generate default circle spawn around arena center
            // Arrange players in circle for even distribution
            NetworkManager networkManager = NetworkManager.GetInstance();
            int playerCount = Mathf.Max(2, networkManager.GetPlayerCount());

            float angle = (nextSpawnIndex * 360f / playerCount) * Mathf.Deg2Rad;
            float radius = 5f; // Spawn circle radius

            nextSpawnIndex++;

            return new Vector3(
                Mathf.Cos(angle) * radius,
                0.5f,
                Mathf.Sin(angle) * radius
            );
        }

        #endregion
    }
}