using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace LastPush.Networking
{
    public class NetworkManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        public static NetworkManager Instance { get; private set; }
        public NetworkRunner Runner { get; private set; }

        public static NetworkManager GetInstance() => Instance;
        public NetworkRunner GetNetworkRunner() => Runner;

        // A NetworkRunner can only be started once, so each session gets a fresh one.
        // It lives on its own root object so this manager survives a failed join or shutdown.
        public NetworkRunner CreateRunner()
        {
            var go = new GameObject("NetworkRunner");
            Runner = go.AddComponent<NetworkRunner>();
            go.AddComponent<NetworkSceneManagerDefault>();
            Runner.ProvideInput = true;
            Runner.AddCallbacks(this);
            return Runner;
        }

        // Instance Events
        public event Action<NetworkRunner, PlayerRef> OnPlayerJoinedEvent;
        public event Action<NetworkRunner, PlayerRef> OnPlayerLeftEvent;
        public event Action<NetworkRunner> OnConnectedEvent;
        public event Action<NetworkRunner, NetDisconnectReason> OnDisconnectedEvent;

        // Static Events for PlayerSpawner compatibility
        // timepass comment line 
        public static event Action<PlayerRef> OnNetworkPlayerJoined;
        public static event Action<PlayerRef> OnNetworkPlayerLeft;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Runner != null)
            {
                Runner.RemoveCallbacks(this);
            }
        }

        void INetworkRunnerCallbacks.OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            OnPlayerJoinedEvent?.Invoke(runner, player);
            OnNetworkPlayerJoined?.Invoke(player);
        }

        void INetworkRunnerCallbacks.OnPlayerLeft(NetworkRunner runner, PlayerRef player) {
            OnPlayerLeftEvent?.Invoke(runner, player);
            OnNetworkPlayerLeft?.Invoke(player);
        }

        void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner)
        {
            OnConnectedEvent?.Invoke(runner);
        }

        void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            OnDisconnectedEvent?.Invoke(runner, reason);
        }

        void INetworkRunnerCallbacks.OnInput(NetworkRunner runner, NetworkInput input)
{
    PlayerInputData data = default;

    data.Direction = new Vector2(
        Input.GetAxisRaw("Horizontal"),
        Input.GetAxisRaw("Vertical")
    );

    if (Input.GetKey(KeyCode.LeftShift))
    {
        data.Force = 1f;
    }
    else if (Input.GetKey(KeyCode.LeftControl))
    {
        data.Force = -1f;
    }
    else
    {
        data.Force = 0f;
    }

    input.Set(data);
}
        void INetworkRunnerCallbacks.OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        void INetworkRunnerCallbacks.OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
        void INetworkRunnerCallbacks.OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        void INetworkRunnerCallbacks.OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        
        #pragma warning disable CS0618
        void INetworkRunnerCallbacks.OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        #pragma warning restore CS0618

        void INetworkRunnerCallbacks.OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        void INetworkRunnerCallbacks.OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        void INetworkRunnerCallbacks.OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        
        // --- Exact Reliable Data Signatures ---
        void INetworkRunnerCallbacks.OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        void INetworkRunnerCallbacks.OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        
        void INetworkRunnerCallbacks.OnSceneLoadDone(NetworkRunner runner) { }
        void INetworkRunnerCallbacks.OnSceneLoadStart(NetworkRunner runner) { }
        void INetworkRunnerCallbacks.OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        void INetworkRunnerCallbacks.OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}