using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastPush.Core
{
    public enum GameState
    {
        Initializing,
        MainMenu,
        Lobby,
        Loading,
        Gameplay,
        Result
    }

    public class GameManager : MonoBehaviour
    {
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

        #region Inspector

        [SerializeField]
        private string mainMenuSceneName = "MainMenu";

        [SerializeField]
        private string lobbySceneName = "Lobby";

        [SerializeField]
        private string gameplaySceneName = "Gameplay";

        #endregion

        #region State

        private GameState currentState = GameState.Initializing;

        #endregion

        #region Events

        public static System.Action<GameState> OnGameStateChanged;

        #endregion

        #region Lifecycle

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            currentState = GameState.MainMenu;
            OnGameStateChanged?.Invoke(currentState);
        }

        #endregion

        #region Public API

        public GameState GetCurrentState()
        {
            return currentState;
        }

        public void LoadMainMenu()
        {
            SetGameState(GameState.MainMenu);
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void LoadLobby()
        {
            SetGameState(GameState.Lobby);
            SceneManager.LoadScene(lobbySceneName);
        }

        public void LoadGameplay()
        {
            SetGameState(GameState.Loading);
            SceneManager.LoadScene(gameplaySceneName);
        }

        #endregion

        #region Private

        private void SetGameState(GameState newState)
        {
            if (currentState == newState)
                return;

            currentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }

        #endregion
    }
}