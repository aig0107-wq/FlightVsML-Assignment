using System;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Aircraft
{
    public class MainMenuController : MonoBehaviour
    {
        [Tooltip("The dropdown for selecting the games difficulty")]
        public TMP_Dropdown difficultyDropdown;

        private GameDifficulty selectedDifficulty;

        // Automatically fill the dropdown lists
        private void Start()
        {
            difficultyDropdown.ClearOptions();
            difficultyDropdown.AddOptions(Enum.GetNames(typeof(GameDifficulty)).ToList());

            selectedDifficulty = GameDifficulty.Normal;
        }

        public void SetDifficulty(int difficultyIndex)
        {
            selectedDifficulty = (GameDifficulty)difficultyIndex;
        }

        // Start the game
        public void StartButtonClicked()
        {
            // Set game difficulty
            GameManager.Instance.GameDifficulty = selectedDifficulty;

            // Load your game scene directly
            UnityEngine.SceneManagement.SceneManager.LoadScene("Desert");
        }

        // Quit the game
        public void QuitButtonClicked()
        {
            Application.Quit();
        }
    }
}