using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastPush.Core
{
    public enum GameState
    {
        MainMenu,
        Lobby,
        Loading,
        Gameplay,
        Result
    }

    /// <summary>
    /// Central game orchestrator. Manages game state and scene loading.
    /// Persists across scene loads via DontDestroyOnLoad.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        #region Inspector Variables

        [SerializeField]
        [Tooltip("Scene name for main menu")]
        private string mainMenuSceneName = "MainMenu";

        [SerializeField]
        [Tooltip("Scene name for lobby")]
        private string lobbySceneName = "Lobby";

        [SerializeField]
        [Tooltip("Scene name for gameplay")]
        private string gameplaySceneName = "Gameplay";

        #endregion

        #region Singleton

        private static GameManager instance;

        public static GameManager GetInstance()
        {
            if (instance == null)
            {
                GameObject go = new GameObject("GameManager");
                instance = go.AddComponent<GameManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }

        #endregion

        #region State

        private GameState currentState;

        #endregion

        #region Events

        /// <summary>
        /// Fired when game state changes.
        /// Subscribe: GameManager.OnGameStateChanged += MyMethod;
        /// </summary>
        public static System.Action<GameState> OnGameStateChanged;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            // Enforce singleton pattern
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            currentState = GameState.MainMenu;
            DontDestroyOnLoad(gameObject);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Get the current game state.
        /// </summary>
        public GameState GetCurrentState()
        {
            return currentState;
        }

        /// <summary>
        /// Manually set game state. Use specific Load/Start methods instead when possible.
        /// </summary>
        public void SetGameState(GameState newState)
        {
            if (currentState == newState)
                return;

            currentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }

        /// <summary>
        /// Load and show main menu.
        /// </summary>
        public void LoadMainMenu()
        {
            SetGameState(GameState.MainMenu);
            SceneManager.LoadScene(mainMenuSceneName);
        }

        /// <summary>
        /// Load and show lobby.
        /// </summary>
        public void LoadLobby()
        {
            SetGameState(GameState.Lobby);
            SceneManager.LoadScene(lobbySceneName);
        }

        /// <summary>
        /// Load gameplay scene. Sets state to Loading.
        /// Call StartGameplay() once players are spawned and ready.
        /// </summary>
        public void LoadGameplay()
        {
            SetGameState(GameState.Loading);
            SceneManager.LoadScene(gameplaySceneName);
        }

        /// <summary>
        /// Transition from Loading to Gameplay (after players spawn).
        /// </summary>
        public void StartGameplay()
        {
            SetGameState(GameState.Gameplay);
        }

        /// <summary>
        /// Show result screen after a round ends.
        /// </summary>
        public void ShowResult()
        {
            SetGameState(GameState.Result);
        }

        #endregion
    }
}