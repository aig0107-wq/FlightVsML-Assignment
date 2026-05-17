using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Aircraft
{
    public class HUDController : MonoBehaviour
    {
        [Tooltip("The Place In The Race (e.g. 1st")]
        public TextMeshProUGUI placeText;

        [Tooltip("Seconds remaining to reach the next checkpoint (e.g. Time 9.3")]
        public TextMeshProUGUI timeText;

        [Tooltip("The current Lap (e.g. Lap 2")]
        public TextMeshProUGUI lapText;

        [Tooltip("the icon indicating where the next checkpoint is")]
        public Image checkpointIcon;

        [Tooltip("The arrow poiniting towards the next checkpoint")]
        public Image checkpointArrow;

        [Tooltip("at what point to show an arrow toward the checkpoint, instead of the icon centered on it")]
        public float indicatorLimit = .7f;

        public AircraftAgent FollowAgent { get; set; }

        private RaceManager raceManager;

        private void Awake()
        {
            raceManager = FindFirstObjectByType<RaceManager>();
        }

        private void Update()
        {
            if (FollowAgent != null && raceManager != null)
            {
                UpdatePlaceText();
                UpdateTimeText();
                UpdateLapText();
                UpdateArrow();
            }
        }

        private void UpdatePlaceText()
        {
            placeText.text = raceManager.GetAgentPlace(FollowAgent);
        }

        private void UpdateTimeText()
        {
            float time = raceManager.GetAgentTime(FollowAgent);
            timeText.text = "Time " + time.ToString("0.0");
        }

        private void UpdateLapText()
        {
            int lap = raceManager.GetAgentLap(FollowAgent);
            lapText.text = "Lap " + lap + "/" + raceManager.numLaps;
        }

        private void UpdateArrow()
        {
            Transform nextCheckpoint = raceManager.GetAgentNextCheckpoint(FollowAgent);
            Vector3 viewportPoint = raceManager.ActiveCamera.WorldToViewportPoint(nextCheckpoint.position);

            bool behindCamera = viewportPoint.z < 0;
            viewportPoint.z = 0f;

            Vector3 viewportCenter = new Vector3(.5f, .5f, 0f);
            Vector3 fromCenter = viewportPoint - viewportCenter;
            float halfLimit = indicatorLimit / 2f;
            bool showArrow = false;

            if (behindCamera)
            {
                fromCenter = -fromCenter.normalized * halfLimit;
                showArrow = true;
            }
            else if (fromCenter.magnitude > halfLimit)
            {
                fromCenter = fromCenter.normalized * halfLimit;
                showArrow = true;
            }

            checkpointArrow.gameObject.SetActive(showArrow);
            checkpointArrow.rectTransform.rotation = Quaternion.FromToRotation(Vector3.up, fromCenter);
            checkpointIcon.rectTransform.position =
                raceManager.ActiveCamera.ViewportToScreenPoint(fromCenter + viewportCenter);
        }
    }
}