using System.Collections;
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

        private readonly Dictionary<PlayerRef, NetworkObject> spawnedPlayers =
            new Dictionary<PlayerRef, NetworkObject>();

        // Which spawn point each player holds, so it can be freed when they leave.
        private readonly Dictionary<PlayerRef, int> usedSpawnPoints =
            new Dictionary<PlayerRef, int>();

        private readonly List<int> availableSpawnPoints = new List<int>();

        private NetworkRunner registeredRunner;
        private bool isReady;

        private void OnEnable()
        {
            NetworkManager.OnNetworkPlayerJoined += HandlePlayerJoined;
            NetworkManager.OnNetworkPlayerLeft += HandlePlayerLeft;
        }

        private void OnDisable()
        {
            NetworkManager.OnNetworkPlayerJoined -= HandlePlayerJoined;
            NetworkManager.OnNetworkPlayerLeft -= HandlePlayerLeft;
        }

        private IEnumerator Start()
        {
            InitializeSpawnPoints();

            NetworkManager networkManager = NetworkManager.GetInstance();
            NetworkRunner runner = networkManager != null
                ? networkManager.GetNetworkRunner()
                : null;

            if (runner == null || !runner.IsRunning)
            {
                Debug.LogWarning(
                    "[PlayerSpawner] No running session. Start from the Bootstrap scene."
                );
                yield break;
            }

            // Registering with the runner is what gives this component its Runner.
            runner.AddGlobal(this);
            registeredRunner = runner;

            // Do not spawn while Fusion is still loading this scene.
            while (runner != null && runner.IsSceneManagerBusy)
                yield return null;

            if (runner == null || !runner.IsRunning)
                yield break;

            isReady = true;
            SpawnExistingPlayers();
        }

        private void OnDestroy()
        {
            if (registeredRunner != null)
            {
                registeredRunner.RemoveGlobal(this);
            }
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
            if (!Runner.IsServer)
                return;

            foreach (PlayerRef playerRef in Runner.ActivePlayers)
            {
                SpawnPlayer(playerRef);
            }
        }

        private void HandlePlayerJoined(PlayerRef playerRef)
        {
            // Players who join before the scene is ready are picked up by SpawnExistingPlayers.
            if (isReady && Runner != null && Runner.IsServer)
            {
                SpawnPlayer(playerRef);
            }
        }

        private void HandlePlayerLeft(PlayerRef playerRef)
        {
            if (isReady && Runner != null && Runner.IsServer)
            {
                DespawnPlayer(playerRef);
            }
        }

        private void SpawnPlayer(PlayerRef playerRef)
        {
            if (spawnedPlayers.ContainsKey(playerRef))
                return;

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

            Transform spawnPoint = spawnPoints[spawnPointIndex];

            NetworkObject networkPlayerObject = Runner.Spawn(
                playerPrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                playerRef
            );

            if (networkPlayerObject == null)
                return;

            // Remove it so another player cannot use the same point
            availableSpawnPoints.RemoveAt(randomListIndex);
            usedSpawnPoints[playerRef] = spawnPointIndex;
            spawnedPlayers[playerRef] = networkPlayerObject;

            Debug.Log(
                $"[PlayerSpawner] Player {playerRef.PlayerId} spawned at SpawnPoint_{spawnPointIndex + 1}"
            );
        }

        private void DespawnPlayer(PlayerRef playerRef)
        {
            if (!spawnedPlayers.TryGetValue(
                playerRef,
                out NetworkObject networkObject))
                return;

            if (networkObject != null)
            {
                Runner.Despawn(networkObject);
            }

            spawnedPlayers.Remove(playerRef);

            if (usedSpawnPoints.TryGetValue(playerRef, out int spawnPointIndex))
            {
                availableSpawnPoints.Add(spawnPointIndex);
                usedSpawnPoints.Remove(playerRef);
            }

            Debug.Log(
                $"[PlayerSpawner] Despawned player {playerRef.PlayerId}, free spawn points: {availableSpawnPoints.Count}"
            );
        }
    }
}
