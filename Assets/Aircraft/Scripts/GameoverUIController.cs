using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aircraft
{
    public class GameoverUIController : MonoBehaviour
    {
        [Tooltip("Text to display finished place (e.g. 2nd place")]
        public TextMeshProUGUI placeText;

        private RaceManager raceManager;

        private void Awake()
        {
            raceManager = FindFirstObjectByType<RaceManager>();
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.GameState == GameState.Gameover &&
                raceManager != null)
            {
                string place = raceManager.GetAgentPlace(raceManager.FollowAgent);
                placeText.text = place + " Place";
            }
        }

        public void MainMenuButtonClicked()
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}