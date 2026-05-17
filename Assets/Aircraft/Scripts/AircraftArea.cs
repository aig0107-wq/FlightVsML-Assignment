/***********************************
 * Script By Aidan Gilgan
 **********************************/

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Splines;

namespace Aircraft
{
    public class AircraftArea : MonoBehaviour
    {
        [Tooltip("The Path The Race Will Take")]
        public SplineContainer racePath;

        [Tooltip("The Prefab To Use For Checkpoints")]
        public GameObject checkpointPrefab;

        [Tooltip("The Prefab To Use For Start/End Checkpoint")]
        public GameObject finishCheckpointPrefab;

        [Tooltip("If True, Enable Training Mode")]
        public bool trainingMode;

        public List<AircraftAgent> AircraftAgents { get; private set; }
        public List<GameObject> Checkpoints { get; private set; }

        private void Awake()
        {
            if (AircraftAgents == null)
                FindAircraftAgents();
        }

        private void Start()
        {
            if (Checkpoints == null)
                CreateCheckpoints();
        }

        private void FindAircraftAgents()
        {
            AircraftAgents = transform.GetComponentsInChildren<AircraftAgent>().ToList();
            Debug.Assert(AircraftAgents.Count > 0, "No AircraftAgents Found");
        }

        private void CreateCheckpoints()
        {
            Debug.Assert(racePath != null, "Race Path Was Not Set");

            Checkpoints = new List<GameObject>();

            Spline spline = racePath.Spline;
            int numCheckpoints = spline.Count;

            for (int i = 0; i < numCheckpoints; i++)
            {
                GameObject checkpoint;

                if (i == numCheckpoints - 1)
                    checkpoint = Instantiate(finishCheckpointPrefab);
                else
                    checkpoint = Instantiate(checkpointPrefab);

                checkpoint.transform.SetParent(racePath.transform, false);

                BezierKnot knot = spline[i];
                checkpoint.transform.localPosition = (Vector3)knot.Position;

                int nextIndex = (i + 1) % numCheckpoints;

                Vector3 currentPos = (Vector3)spline[i].Position;
                Vector3 nextPos = (Vector3)spline[nextIndex].Position;

                Vector3 direction = (nextPos - currentPos).normalized;

                if (direction != Vector3.zero)
                    checkpoint.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
                else
                    checkpoint.transform.localRotation = Quaternion.identity;

                Checkpoints.Add(checkpoint);
            }
        }

        public void ResetAgentPosition(AircraftAgent agent, bool randomize = false)
        {
            if (AircraftAgents == null)
                FindAircraftAgents();

            if (Checkpoints == null)
                CreateCheckpoints();

            if (randomize)
            {
                agent.NextCheckpointIndex = Random.Range(0, Checkpoints.Count);
            }

            int previousCheckpointIndex = agent.NextCheckpointIndex - 1;

            if (previousCheckpointIndex < 0)
                previousCheckpointIndex = Checkpoints.Count - 1;

            Vector3 basePosition = Checkpoints[previousCheckpointIndex].transform.position;

            Vector3 nextPosition = Checkpoints[agent.NextCheckpointIndex].transform.position;
            Vector3 direction = (nextPosition - basePosition).normalized;

            Quaternion orientation = Quaternion.LookRotation(direction, Vector3.up);

            // Calculate a horizontal offset so that agents are spread out
            Vector3 positionOffset =
                Vector3.right *
                (AircraftAgents.IndexOf(agent) - AircraftAgents.Count / 2f) *
                UnityEngine.Random.Range(9f, 10f);

            agent.transform.position = basePosition + orientation * positionOffset;
            agent.transform.rotation = orientation;
        }
    }
}