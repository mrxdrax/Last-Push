using Fusion;
using UnityEngine;

namespace LastPush.Gameplay
{
    public enum RoundPhase
    {
        Waiting,
        Planning,
        Moving
    }

    // Host decides the phase and timer; every client reads the same values.
    public class RoundManager : NetworkBehaviour
    {
        public static RoundManager Instance { get; private set; }

        [SerializeField] private float startDelay = 3f;
        [SerializeField] private float planningTime = 5f;
        [SerializeField] private float minMovingTime = 1f;
        [SerializeField] private float maxMovingTime = 6f;
        [SerializeField] private float restingSpeed = 0.1f;

        [Networked] public RoundPhase Phase { get; private set; }
        [Networked] public int Round { get; private set; }
        [Networked] private TickTimer PhaseTimer { get; set; }
        [Networked] private int MovingStartTick { get; set; }

        public float TimeLeft => PhaseTimer.RemainingTime(Runner) ?? 0f;

        public override void Spawned()
        {
            Instance = this;

            if (HasStateAuthority)
            {
                // Short pause so every client finishes loading the scene.
                Phase = RoundPhase.Waiting;
                PhaseTimer = TickTimer.CreateFromSeconds(Runner, startDelay);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
                Instance = null;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
                return;

            switch (Phase)
            {
                case RoundPhase.Waiting:
                    if (PhaseTimer.Expired(Runner))
                        StartPlanning();
                    break;

                case RoundPhase.Planning:
                    if (PhaseTimer.Expired(Runner))
                        LaunchAll();
                    break;

                case RoundPhase.Moving:
                    float moving = (Runner.Tick - MovingStartTick) * Runner.DeltaTime;

                    if (moving >= maxMovingTime || (moving >= minMovingTime && AllResting()))
                        StartPlanning();
                    break;
            }
        }

        private void StartPlanning()
        {
            Round++;
            Phase = RoundPhase.Planning;
            PhaseTimer = TickTimer.CreateFromSeconds(Runner, planningTime);

            foreach (PlayerMovement player in PlayerMovement.All)
                player.ResetPlan();
        }

        private void LaunchAll()
        {
            Phase = RoundPhase.Moving;
            PhaseTimer = TickTimer.None;
            MovingStartTick = Runner.Tick;

            // Same tick for everyone, so all robots launch together.
            foreach (PlayerMovement player in PlayerMovement.All)
                player.Launch();
        }

        private bool AllResting()
        {
            foreach (PlayerMovement player in PlayerMovement.All)
            {
                if (player.Speed > restingSpeed)
                    return false;
            }

            return true;
        }
    }
}
