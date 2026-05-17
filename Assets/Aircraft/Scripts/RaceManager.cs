using System;
using UnityEngine;
using Unity.InferenceEngine;
using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.InferenceEngine.Tokenization.Parsers.HuggingFace;
using UnityEngine.InputSystem;
using System.Collections;

namespace Aircraft
{

    public class RaceManager : MonoBehaviour
    {
        [Tooltip("Number of laps for this race")]
        public int numLaps = 2;

        [Tooltip("Bonus seconds to give upon reaching checkpoint")]
        public float checkpointBonusTime = 15f;

        [Serializable]
        public struct DifficultyModel
        {
            public GameDifficulty difficulty;
            public ModelAsset model;
        }

        public List<DifficultyModel> difficultyModels;

        // The agent being followed by the camera
        public AircraftAgent FollowAgent { get; private set; }

        public Camera ActiveCamera { get; private set; }

        private CinemachineCamera virtualCamera;
        private CountdownUIController countdownUI;
        private PauseMenuController pauseMenu;
        private HUDController hud;
        private GameoverUIController gameoverUI;
        private AircraftArea aircraftArea;
        private AircraftPlayer aircraftPlayer;
        private List<AircraftAgent> sortedAircraftAgents;

        // Pause timers
        private float lastResumeTime = 0f;
        private float previouslyElapsedTime = 0f;

        private float lastPlaceUpdate = 0f;
        private Dictionary<AircraftAgent, AircraftStatus> aircraftStatuses;
        private class AircraftStatus
        {
            public int checkpointIndex = 0;
            public int lap = 0;
            public int place = 0;
            public float timeRemaining = 0f;
        }

        // The clock keeping track of race time (considering pauses)
        public float RaceTime
        {
            get
            {
                if (GameManager.Instance.GameState == GameState.Playing)
                {
                    return previouslyElapsedTime + Time.time - lastResumeTime;
                }
                else if (GameManager.Instance.GameState == GameState.Paused)
                {
                    return previouslyElapsedTime;
                }
                else
                {
                    return 0f;
                }
            }
        }

        // get the agents next checkpoints transform
        public Transform GetAgentNextCheckpoint(AircraftAgent agent)
        {
            return aircraftArea.Checkpoints[aircraftStatuses[agent].checkpointIndex].transform;
        }

        // get agents lap
        public int GetAgentLap(AircraftAgent agent)
        {
            return aircraftStatuses[agent].lap;
        }


        // gets the race place for an agent (1st, 2nd)
        public string GetAgentPlace(AircraftAgent agent)
        {
            int place = aircraftStatuses[agent].place;
            if (place <= 0)
            {
                return string.Empty;
            }

            if(place >= 11 && place <= 13) return place.ToString() + "th";

            switch (place % 10)
            {
                case 1:
                    return place.ToString() + "st";
                case 2:
                    return place.ToString() + "nd";
                case 3:
                    return place.ToString() + "rd";
                default:
                    return place.ToString() + "th";
            }
        }

        public float GetAgentTime(AircraftAgent agent)
        {
            return aircraftStatuses[agent].timeRemaining;
        }

        private void Awake()
        {
            hud = FindFirstObjectByType<HUDController>();
            countdownUI = FindFirstObjectByType<CountdownUIController>();
            pauseMenu = FindFirstObjectByType<PauseMenuController>();
            gameoverUI = FindFirstObjectByType<GameoverUIController>();
            virtualCamera = FindFirstObjectByType<CinemachineCamera>();
            aircraftArea = FindFirstObjectByType<AircraftArea>();
            ActiveCamera = FindFirstObjectByType<Camera>();
        }

        // initial set up and start race
        private void Start()
        {
            GameManager.Instance.OnStateChange += OnStateChange;

            // choose a default agent for the camera to follow (in case we cant find a player)
            FollowAgent = aircraftArea.AircraftAgents[0];
            foreach (AircraftAgent agent in aircraftArea.AircraftAgents)
            {
                agent.FreezeAgent();
                if (agent.GetType() == typeof(AircraftPlayer))
                {
                    // Found the player, follow it
                    FollowAgent = agent;
                    aircraftPlayer = (AircraftPlayer)agent;
                    aircraftPlayer.pauseInput.performed += PauseInputPerformed;
                }
                else
                {
                    // set the difficulty
                    agent.GiveModel(
                        GameManager.Instance.GameDifficulty.ToString(),
                        difficultyModels.Find(x => x.difficulty == GameManager.Instance.GameDifficulty).model);
                }
            }
            // tell camera and hud what to follow 
            Debug.Assert(virtualCamera != null, "Virtual camera was not specified");
            virtualCamera.Follow = FollowAgent.transform;
            virtualCamera.LookAt = FollowAgent.transform;
            hud.FollowAgent = FollowAgent;

            // Hide UI
            hud.gameObject.SetActive(false);
            pauseMenu.gameObject.SetActive(false);
            countdownUI.gameObject.SetActive(false);
            gameoverUI.gameObject.SetActive(false);

            //start the race
            StartCoroutine(StartRace());
        }


        // starts the countdown at the beggining of the race
        private IEnumerator StartRace()
        {
            countdownUI.gameObject.SetActive(true);
            yield return countdownUI.StartCountdown();

            //Initialise agent statis tracking
            aircraftStatuses = new Dictionary<AircraftAgent, AircraftStatus>();
            foreach(AircraftAgent agent in aircraftArea.AircraftAgents)
            {
                AircraftStatus status = new AircraftStatus();
                status.lap = 1;
                status.timeRemaining = checkpointBonusTime;
                aircraftStatuses.Add(agent, status);
            }

            // begin playing
            GameManager.Instance.GameState = GameState.Playing;
        }


        // Pause the game
        private void PauseInputPerformed(InputAction.CallbackContext context)
        {
            if(GameManager.Instance.GameState == GameState.Playing)
            {
                GameManager.Instance.GameState = GameState.Paused;
                pauseMenu.gameObject.SetActive(true);
            }
        }


        // react to state changes
        private void OnStateChange()
        {
            if (GameManager.Instance.GameState == GameState.Playing)
            {
                //start.resume game time, show the hud, thaw the agents
                lastResumeTime = Time.time;
                hud.gameObject.SetActive(true);
                foreach (AircraftAgent agent in aircraftArea.AircraftAgents) agent.ThawAgent();
            }
            else if (GameManager.Instance.GameState == GameState.Paused)
            {
                //pause the game time, freeze the agents
                previouslyElapsedTime += Time.time - lastResumeTime;
                foreach (AircraftAgent agent in aircraftArea.AircraftAgents) agent.FreezeAgent();
            }
            else if (GameManager.Instance.GameState == GameState.Gameover)
            {
                // pause game time, hide the HUD, freeze the agents
                previouslyElapsedTime += Time.time - lastResumeTime;
                hud.gameObject.SetActive(false);
                foreach (AircraftAgent agent in aircraftArea.AircraftAgents) agent.FreezeAgent();

                // show game over screen
                gameoverUI.gameObject.SetActive(true);
            }
            else
            {
                // reset time
                lastResumeTime = 0f;
                previouslyElapsedTime = 0f;
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance.GameState == GameState.Playing)
            {
                // Update the place list every half second
                if (lastPlaceUpdate + .5f < Time.fixedTime)
                {
                    lastPlaceUpdate = Time.fixedTime;

                    if(sortedAircraftAgents == null)
                    {
                        //get a copy of the list of agents for sorting
                        sortedAircraftAgents = new List<AircraftAgent>(aircraftArea.AircraftAgents);
                    }

                    // recalculate race places
                    sortedAircraftAgents.Sort((a, b) => PlaceComparer(a, b));
                    for (int i = 0; i < sortedAircraftAgents.Count; i++)
                    {
                        aircraftStatuses[sortedAircraftAgents[i]].place = i + 1; // add 1 because the index starts at 0 and 0 is not a position in a race
                    }
                }

                // Update agent statuses
                foreach (AircraftAgent agent in aircraftArea.AircraftAgents)
                {
                    AircraftStatus status = aircraftStatuses[agent];

                    // Update agent lap
                    if (status.checkpointIndex != agent.NextCheckpointIndex)
                    {
                        status.checkpointIndex = agent.NextCheckpointIndex;
                        status.timeRemaining = checkpointBonusTime;

                        if (status.checkpointIndex == 0)
                        {
                            status.lap++;
                            if(agent == FollowAgent && status.lap > numLaps)
                            {
                                GameManager.Instance.GameState = GameState.Gameover;
                            }
                        }
                    }

                    //  Update agent time remaining
                    status.timeRemaining = MathF.Max(0f, status.timeRemaining - Time.fixedDeltaTime);
                    if (status.timeRemaining == 0)
                    {
                        aircraftArea.ResetAgentPosition(agent);
                        status.timeRemaining = checkpointBonusTime;
                    }
                }
            }
        }


        // Compares the race place (1,2,3,..)
        private int PlaceComparer(AircraftAgent a, AircraftAgent b)
        {
            AircraftStatus statusA = aircraftStatuses[a];
            AircraftStatus statusB = aircraftStatuses[b];
            int checkpointA = statusA.checkpointIndex + (statusA.lap - 1) * aircraftArea.Checkpoints.Count;
            int checkpointB = statusB.checkpointIndex + (statusB.lap - 1) * aircraftArea.Checkpoints.Count;
            if(checkpointA == checkpointB)
            {
                // Compare distances to the next checkpoint
                Vector3 nextCheckpointPosition = GetAgentNextCheckpoint(a).position;
                int compare = Vector3.Distance(a.transform.position, nextCheckpointPosition)
                    .CompareTo(Vector3.Distance(b.transform.position, nextCheckpointPosition));
                return compare;
            }
            else
            {
                // compare number of checkpoints hit. the agent with more checkpoints is ahead (in a lower place) so we flip the compare
                int compare = -1 * checkpointA.CompareTo(checkpointB);
                return compare;
            }

        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnStateChange -= OnStateChange;
            if (aircraftPlayer != null) aircraftPlayer.pauseInput.performed -= PauseInputPerformed;
        }
    }
}
