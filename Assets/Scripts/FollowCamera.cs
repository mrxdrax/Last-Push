using UnityEngine;

namespace LastPush.Gameplay
{
    // Third person view of this machine's own robot.
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private float distance = 7f;
        [SerializeField] private float height = 7f;
        [SerializeField] private float smoothing = 6f;

        private float yaw;
        private int aimedRound = -1;
        private bool placed;

        private void LateUpdate()
        {
            PlayerMovement robot = PlayerMovement.Local;

            if (robot == null)
                return;

            Vector3 target = robot.transform.position;
            target.y = Mathf.Max(target.y, -2f);

            // Each new round, turn to face the middle of the arena. The angle then
            // stays fixed so dragging to aim does not move the view under the finger.
            RoundManager round = RoundManager.Instance;
            int currentRound = round != null && round.Phase == RoundPhase.Planning ? round.Round : aimedRound;

            if (currentRound != aimedRound || !placed)
            {
                aimedRound = currentRound;
                Vector3 toCentre = new Vector3(-target.x, 0f, -target.z);

                if (toCentre.sqrMagnitude > 0.5f)
                    yaw = Quaternion.LookRotation(toCentre).eulerAngles.y;
            }

            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            Vector3 position = target - facing * Vector3.forward * distance + Vector3.up * height;
            Quaternion rotation = Quaternion.LookRotation(target + facing * Vector3.forward * 2f - position);

            float step = placed ? 1f - Mathf.Exp(-smoothing * Time.deltaTime) : 1f;
            placed = true;

            transform.SetPositionAndRotation(
                Vector3.Lerp(transform.position, position, step),
                Quaternion.Slerp(transform.rotation, rotation, step)
            );
        }
    }
}
