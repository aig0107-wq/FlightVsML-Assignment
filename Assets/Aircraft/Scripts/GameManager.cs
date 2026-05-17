using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;



namespace Aircraft
{
    public enum GameState
    {
        Default,
        MainMenu,
        Preparing,
        Playing,
        Paused,
        Gameover
    }

    public enum GameDifficulty
    {
        Normal,
        Hard
    }

    public delegate void OnStateChangeHandler();

    public class GameManager : MonoBehaviour
    {
        // Event is called when the game state changes
        public event OnStateChangeHandler OnStateChange;

        private GameState gameState;


        // The current game state
        public GameState GameState
        {
            get
            {
                return gameState;
            }

            set
            {
                gameState = value;
                if (OnStateChange != null) OnStateChange();
            }


        }

        public GameDifficulty GameDifficulty { get; set; }


        // The singleton GameManager instance
        public static GameManager Instance
        {
            get; private set;
        }

        // Manage the singleton and set fullscreen resolution
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, true);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void OnApplicationQuit()
        {
            Instance = null;
        }
    }
}
