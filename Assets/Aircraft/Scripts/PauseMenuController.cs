using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aircraft
{
    public class PauseMenuController : MonoBehaviour
    {
        private void Start()
        {
            GameManager.Instance.OnStateChange += OnStateChange;
        }

        private void OnStateChange()
        {
            if (GameManager.Instance.GameState == GameState.Playing)
            {
                gameObject.SetActive(false);
            }
        }

        public void ResumeButtonClicked()
        {
            GameManager.Instance.GameState = GameState.Playing;
        }

        public void MainMenuButtonClicked()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChange -= OnStateChange;
        }
    }
}