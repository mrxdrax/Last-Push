using TMPro;
using UnityEngine;

namespace LastPush.Gameplay
{
    [RequireComponent(typeof(TMP_Text))]
    public class RoundHud : MonoBehaviour
    {
        private TMP_Text label;

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;

            if (round == null || round.Phase == RoundPhase.Waiting)
            {
                label.text = "Get ready...";
                return;
            }

            string text = round.Phase == RoundPhase.Planning
                ? $"Round {round.Round}  |  PLANNING  {round.TimeLeft:F1}s"
                : $"Round {round.Round}  |  MOVING";

            PlayerMovement local = PlayerMovement.Local;

            if (local != null)
                text += $"\nForce: {local.SelectedForce:F1} / {local.MaxForce:F0}";

            if (round.Phase == RoundPhase.Planning)
                text += "\nDrag back to aim";

            label.text = text;
        }
    }
}
