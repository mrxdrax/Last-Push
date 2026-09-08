using Fusion;
using UnityEngine;

namespace LastPush.Networking
{
    public struct PlayerInputData : INetworkInput
    {
        public Vector2 Direction;
        public float Force;
    }
}