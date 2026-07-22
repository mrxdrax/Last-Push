using System.Collections.Generic;
using Fusion;
using UnityEngine;
using LastPush.Networking;

namespace LastPush.Gameplay
{
    /// <summary>
    /// Handles network-safe player spawning using Photon Fusion 2.1 Runner.Spawn APIs.
    /// Listens to NetworkManager static events to automatically spawn and despawn players.
    /// </summary>
    public class PlayerSpawner : SimulationBehaviour
    {
        #region Inspector
        [Header("Prefab Settings")]
        [SerializeField] private NetworkObject playerPrefab; // Must be a NetworkObject prefab
        #endregion

        #region State
        private Dictionary<PlayerRef, NetworkObject> spawnedPlayers = new Dictionary<PlayerRef, NetworkObject>();
        #endregion

        #region Lifecycle
        private void OnEnable()
        {
            // Subscribe to NetworkManager static events
            NetworkManager.OnNetworkPlayerJoined += HandlePlayerJoined;
            NetworkManager.OnNetworkPlayerLeft += HandlePlayerLeft;
        }

        private void OnDisable()
        {
            // Unsubscribe to prevent memory leaks
            NetworkManager.OnNetworkPlayerJoined -= HandlePlayerJoined;
            NetworkManager.OnNetworkPlayerLeft -= HandlePlayerLeft;
        }
        #endregion

        #region Event Handlers
        private void HandlePlayerJoined(PlayerRef playerRef)
        {
            // Only the Host/State Authority should spawn networked objects
            if (Runner != null && Runner.IsServer)
            {
                if (!spawnedPlayers.ContainsKey(playerRef))
                {
                    SpawnPlayer(playerRef);
                }
            }
        }

        private void HandlePlayerLeft(PlayerRef playerRef)
        {
            if (Runner != null && Runner.IsServer)
            {
                DespawnPlayer(playerRef);
            }
        }
        #endregion

        #region Spawning Logic
        private void SpawnPlayer(PlayerRef playerRef)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[PlayerSpawner] Player Prefab is unassigned!");
                return;
            }

            // Define spawn position based on player encoding
            Vector3 spawnPosition = new Vector3(playerRef.RawEncoded * 2f, 1f, 0f);
            
            // CRITICAL: Always use Runner.Spawn in Photon Fusion instead of Unity Instantiate
            NetworkObject networkPlayerObject = Runner.Spawn(
                playerPrefab, 
                spawnPosition, 
                Quaternion.identity, 
                playerRef
            );

            if (networkPlayerObject != null)
            {
                spawnedPlayers.Add(playerRef, networkPlayerObject);
                Debug.Log($"[PlayerSpawner] Successfully spawned network player for ID: {playerRef.RawEncoded}");
            }
        }

        private void DespawnPlayer(PlayerRef playerRef)
        {
            if (spawnedPlayers.TryGetValue(playerRef, out NetworkObject networkObject))
            {
                if (networkObject != null)
                {
                    Runner.Despawn(networkObject);
                }
                spawnedPlayers.Remove(playerRef);
                Debug.Log($"[PlayerSpawner] Despawned player for ID: {playerRef.RawEncoded}");
            }
        }
        #endregion
    }
}