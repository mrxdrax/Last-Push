using System.Collections.Generic;
using Fusion;
using UnityEngine;
using LastPush.Networking;

namespace LastPush.Gameplay
{
    public class PlayerMovement : NetworkBehaviour
    {
        [Header("Planning")]
        [SerializeField] private float maxForce = 15f;

        [Header("Physics")]
        [SerializeField] private float linearDrag = 1.5f;

        // Every spawned robot, and the one this machine controls.
        public static readonly List<PlayerMovement> All = new List<PlayerMovement>();
        public static PlayerMovement Local { get; private set; }

        [Networked] public Vector3 SelectedDirection { get; private set; }
        [Networked] public float SelectedForce { get; private set; }

        public float MaxForce => maxForce;
        public float Speed => rb.linearVelocity.magnitude;

        private Rigidbody rb;

        public override void Spawned()
        {
            rb = GetComponent<Rigidbody>();
            rb.linearDamping = linearDrag;

            All.Add(this);

            if (HasInputAuthority)
                Local = this;

            if (HasStateAuthority)
                SelectedDirection = transform.forward;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);

            if (Local == this)
                Local = null;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            RoundManager round = RoundManager.Instance;

            if (round == null || round.Phase != RoundPhase.Planning)
                return;

            // Fusion input
            if (!GetInput(out PlayerInputData input))
                return;

            // Direction is zero until the player has dragged this round.
            if (input.Direction.sqrMagnitude < 0.01f)
                return;

            SelectedDirection = new Vector3(input.Direction.x, 0f, input.Direction.y).normalized;
            SelectedForce = Mathf.Clamp(input.Force, 0f, maxForce);
        }

        // Called by RoundManager on the host.
        public void ResetPlan()
        {
            SelectedForce = 0f;
        }

        // Called by RoundManager on the host.
        public void Launch()
        {
            rb.AddForce(
                SelectedDirection * SelectedForce,
                ForceMode.Impulse
            );
        }
    }
}
