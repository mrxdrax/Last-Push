using System.Collections.Generic;
using Fusion;
using UnityEngine;
using LastPush.Networking;

namespace LastPush.Gameplay
{
    public class PlayerSpawner : SimulationBehaviour
    {
        [Header("Prefab Settings")]
        [SerializeField] private NetworkObject playerPrefab;

        [Header("Spawn Points")]
        [SerializeField] private Transform[] spawnPoints;

        private Dictionary<PlayerRef, NetworkObject> spawnedPlayers =
            new Dictionary<PlayerRef, NetworkObject>();

        private List<int> availableSpawnPoints = new List<int>();

        private void OnEnable()
        {
            NetworkManager.OnNetworkPlayerJoined += HandlePlayerJoined;
            NetworkManager.OnNetworkPlayerLeft += HandlePlayerLeft;

            InitializeSpawnPoints();
            SpawnExistingPlayers();
        }

        private void OnDisable()
        {
            NetworkManager.OnNetworkPlayerJoined -= HandlePlayerJoined;
            NetworkManager.OnNetworkPlayerLeft -= HandlePlayerLeft;
        }

        private void InitializeSpawnPoints()
        {
            availableSpawnPoints.Clear();

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogError(
                    "[PlayerSpawner] No Spawn Points assigned!"
                );
                return;
            }

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] != null)
                {
                    availableSpawnPoints.Add(i);
                }
            }
        }

        private void SpawnExistingPlayers()
        {
            if (Runner == null || !Runner.IsServer)
                return;

            foreach (PlayerRef playerRef in Runner.ActivePlayers)
            {
                if (!spawnedPlayers.ContainsKey(playerRef))
                {
                    SpawnPlayer(playerRef);
                }
            }
        }

        private void HandlePlayerJoined(PlayerRef playerRef)
        {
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

        private void SpawnPlayer(PlayerRef playerRef)
        {
            if (playerPrefab == null)
            {
                Debug.LogError(
                    "[PlayerSpawner] Player Prefab is unassigned!"
                );
                return;
            }

            if (availableSpawnPoints.Count == 0)
            {
                Debug.LogError(
                    "[PlayerSpawner] No available spawn points!"
                );
                return;
            }

            // Pick a random unused spawn point
            int randomListIndex =
                Random.Range(0, availableSpawnPoints.Count);

            int spawnPointIndex =
                availableSpawnPoints[randomListIndex];

            // Remove it so another player cannot use the same point
            availableSpawnPoints.RemoveAt(randomListIndex);

            Transform spawnPoint = spawnPoints[spawnPointIndex];

            NetworkObject networkPlayerObject = Runner.Spawn(
                playerPrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                playerRef
            );

            if (networkPlayerObject != null)
            {
                spawnedPlayers.Add(
                    playerRef,
                    networkPlayerObject
                );

                Debug.Log(
                    $"[PlayerSpawner] Player {playerRef.RawEncoded} spawned at SpawnPoint_{spawnPointIndex + 1}"
                );
            }
        }

        private void DespawnPlayer(PlayerRef playerRef)
        {
            if (spawnedPlayers.TryGetValue(
                playerRef,
                out NetworkObject networkObject))
            {
                if (networkObject != null)
                {
                    Runner.Despawn(networkObject);
                }

                spawnedPlayers.Remove(playerRef);

                Debug.Log(
                    $"[PlayerSpawner] Despawned player {playerRef.RawEncoded}"
                );
            }
        }
    }
}