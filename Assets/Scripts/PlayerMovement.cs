using Fusion;
using UnityEngine;
using LastPush.Networking;

namespace LastPush.Gameplay
{
    public class PlayerMovement : NetworkBehaviour
    {
        [Header("Planning")]
        [SerializeField] private float planningTime = 5f;
        [SerializeField] private float maxForce = 15f;

        [Header("Physics")]
        [SerializeField] private float linearDrag = 1.5f;

        private Rigidbody rb;

        private float planningTimer;
        private Vector3 selectedDirection;
        private float selectedForce;

        private bool isPlanning = true;
        private bool movementLocked = false;

        public override void Spawned()
        {
            rb = GetComponent<Rigidbody>();

            planningTimer = planningTime;
            selectedDirection = transform.forward;
            selectedForce = 0f;

            rb.linearDamping = linearDrag;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            if (isPlanning)
            {
                planningTimer -= Runner.DeltaTime;

                // Fusion input
                if (GetInput(out PlayerInputData input))
                {
                    Vector3 inputDirection = new Vector3(
                        input.Direction.x,
                        0f,
                        input.Direction.y
                    );

                    // Direction
                    if (inputDirection.sqrMagnitude > 0.01f)
                    {
                        selectedDirection = inputDirection.normalized;
                    }

                    // Force
                    selectedForce +=
                        input.Force * 10f * Runner.DeltaTime;

                    selectedForce = Mathf.Clamp(
                        selectedForce,
                        0f,
                        maxForce
                    );
                }

                // Planning finished
                if (planningTimer <= 0f)
                {
                    StartMovement();
                }
            }
        }

        private void StartMovement()
        {
            isPlanning = false;
            movementLocked = true;

            rb.AddForce(
                selectedDirection * selectedForce,
                ForceMode.Impulse
            );

            Debug.Log(
                $"Movement locked | Direction: {selectedDirection} | Force: {selectedForce}"
            );
        }
    }
}