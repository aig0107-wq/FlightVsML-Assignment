/***********************************
 * Script By Aidan Gilgan
 **********************************/

using System.Collections;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using Unity.InferenceEngine;

namespace Aircraft
{
    public class AircraftAgent : Agent
    {
        [Header("Movement Parameters")]
        public float thrust = 100000f;
        public float pitchSpeed = 100f;
        public float yawSpeed = 100f;
        public float rollSpeed = 100f;
        public float boostMultiplier = 2f;

        [Header("Explosion Stuff")]
        [Tooltip("The Aircraft Mesh That Will Disappear On Explosion")]
        public GameObject meshObject;

        [Tooltip("The Game Object Of The Explosion Particle Effect")]
        public GameObject explosionEffect;

        [Header("Training")]
        [Tooltip("Number Of Steps To Time Out After In Training")]
        public int stepTimeout = 300;

        // The checkpoint the aircraft should fly to next
        public int NextCheckpointIndex { get; set; }

        // Main components used by the aircraft
        private AircraftArea area;
        private Rigidbody rigidBody;
        private TrailRenderer trail;
        private BehaviorParameters behaviorParameters;

        // Training timeout and frozen state
        private float nextStepTimeout;
        private bool frozen = false;

        // Pitch control values
        private float pitchChange = 0f;
        private float smoothPitchChange = 0f;
        private float maxPitchAngle = 45f;

        // Yaw control values
        private float yawChange = 0f;
        private float smoothYawChange = 0f;

        // Roll control values
        private float rollChange = 0f;
        private float smoothRollChange = 0f;
        private float maxRollAngle = 45f;

        // Whether the aircraft is boosting
        private bool boost;

        public override void Initialize()
        {
            // Get required components
            area = GetComponentInParent<AircraftArea>();
            rigidBody = GetComponent<Rigidbody>();
            trail = GetComponentInChildren<TrailRenderer>();
            behaviorParameters = GetComponent<BehaviorParameters>();

            // Check important references are set
            Debug.Assert(area != null, "AircraftArea not found. Put this plane inside the object with AircraftArea.");
            Debug.Assert(rigidBody != null, "Rigidbody not found on " + gameObject.name);
            Debug.Assert(trail != null, "TrailRenderer not found on " + gameObject.name);
            Debug.Assert(behaviorParameters != null, "BehaviorParameters not found on " + gameObject.name);
            Debug.Assert(meshObject != null, "Mesh Object is not assigned on " + gameObject.name);
            Debug.Assert(explosionEffect != null, "Explosion Effect is not assigned on " + gameObject.name);

            if (area == null || rigidBody == null || trail == null || behaviorParameters == null)
                return;

            // Training has a max step limit, racing does not
            MaxStep = area.trainingMode ? 5000 : 0;
        }

        public override void OnEpisodeBegin()
        {
            if (area == null || rigidBody == null || trail == null)
                return;

            // Reset movement
            rigidBody.linearVelocity = Vector3.zero;
            rigidBody.angularVelocity = Vector3.zero;

            // Stop boost trail
            trail.emitting = false;

            // Reset aircraft to a checkpoint
            area.ResetAgentPosition(agent: this, randomize: area.trainingMode);

            // Set timeout for training mode
            if (area.trainingMode)
                nextStepTimeout = StepCount + stepTimeout;
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            if (frozen)
                return;

            // Read AI/player action values
            ActionSegment<int> discreteActions = actions.DiscreteActions;

            // Pitch: 0 none, 1 up, 2 down
            pitchChange = discreteActions[0];
            if (pitchChange == 2)
                pitchChange = -1f;

            // Yaw: 0 none, 1 right, 2 left
            yawChange = discreteActions[1];
            if (yawChange == 2)
                yawChange = -1f;

            // Boost: 1 is boosting
            boost = discreteActions[2] == 1;

            // Enable trail when boosting
            if (boost && !trail.emitting)
                trail.Clear();

            trail.emitting = boost;

            // Move the aircraft
            ProcessMovement();

            // Training reward logic
            if (area.trainingMode)
            {
                // Small penalty each step to encourage faster checkpoint reaching
                AddReward(-1f / MaxStep);

                // End episode if the aircraft takes too long
                if (StepCount > nextStepTimeout)
                {
                    AddReward(-0.5f);
                    EndEpisode();
                }

                // Check if close enough to the next checkpoint
                Vector3 localCheckpointDir = VectorToNextCheckpoint();

                if (localCheckpointDir.magnitude < Academy.Instance.EnvironmentParameters.GetWithDefault("checkpoint_radius", 0f))
                    GotCheckpoint();
            }
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            // Add aircraft velocity as an observation
            sensor.AddObservation(transform.InverseTransformDirection(rigidBody.linearVelocity));

            // Add direction to next checkpoint
            sensor.AddObservation(VectorToNextCheckpoint());

            // Add next checkpoint forward direction
            Vector3 nextCheckpointForward = area.Checkpoints[NextCheckpointIndex].transform.forward;
            sensor.AddObservation(transform.InverseTransformDirection(nextCheckpointForward));
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            // This script should not use manual controls
            Debug.LogError("Heuristic() was called on " + gameObject.name +
                ". Make sure only AircraftPlayer is set to Behaviour Type: Heuristic Only.");
        }

        public void FreezeAgent()
        {
            Debug.Assert(area.trainingMode == false, "Freeze/Thaw not supported in training");

            // Stop the aircraft from moving
            frozen = true;
            rigidBody.Sleep();

            if (trail != null)
                trail.emitting = false;
        }

        public void ThawAgent()
        {
            Debug.Assert(area.trainingMode == false, "Freeze/Thaw not supported in training");

            // Allow the aircraft to move again
            frozen = false;
            rigidBody.WakeUp();
        }

        private Vector3 VectorToNextCheckpoint()
        {
            // Direction from aircraft to next checkpoint
            Vector3 nextCheckpointDir =
                area.Checkpoints[NextCheckpointIndex].transform.position - transform.position;

            // Convert direction into aircraft local space
            return transform.InverseTransformDirection(nextCheckpointDir);
        }

        private void GotCheckpoint()
        {
            // Move to the next checkpoint
            NextCheckpointIndex = (NextCheckpointIndex + 1) % area.Checkpoints.Count;

            if (area.trainingMode)
            {
                // Reward the AI for reaching checkpoint
                AddReward(0.5f);

                // Reset timeout after successful checkpoint
                nextStepTimeout = StepCount + stepTimeout;
            }
        }

        private void ProcessMovement()
        {
            // Apply extra speed if boosting
            float boostModifier = boost ? boostMultiplier : 1f;

            // Move aircraft forward
            rigidBody.AddForce(transform.forward * thrust * boostModifier, ForceMode.Force);

            // Get current rotation
            Vector3 curRot = transform.rotation.eulerAngles;

            // Convert roll angle to -180 to 180 range
            float rollAngle = curRot.z > 180f ? curRot.z - 360f : curRot.z;

            // Auto-level roll when not turning
            if (yawChange == 0f)
                rollChange = -rollAngle / maxRollAngle;
            else
                rollChange = -yawChange;

            // Smooth movement inputs
            smoothPitchChange = Mathf.MoveTowards(smoothPitchChange, pitchChange, 2f * Time.fixedDeltaTime);
            smoothYawChange = Mathf.MoveTowards(smoothYawChange, yawChange, 2f * Time.fixedDeltaTime);
            smoothRollChange = Mathf.MoveTowards(smoothRollChange, rollChange, 2f * Time.fixedDeltaTime);

            // Calculate pitch
            float pitch = curRot.x + smoothPitchChange * Time.fixedDeltaTime * pitchSpeed;

            if (pitch > 180f)
                pitch -= 360f;

            pitch = Mathf.Clamp(pitch, -maxPitchAngle, maxPitchAngle);

            // Calculate yaw
            float yaw = curRot.y + smoothYawChange * Time.fixedDeltaTime * yawSpeed;

            // Calculate roll
            float roll = curRot.z + smoothRollChange * Time.fixedDeltaTime * rollSpeed;

            if (roll > 180f)
                roll -= 360f;

            roll = Mathf.Clamp(roll, -maxRollAngle, maxRollAngle);

            // Apply new rotation
            transform.rotation = Quaternion.Euler(pitch, yaw, roll);
        }

        private void OnTriggerEnter(Collider other)
        {
            // Check if the aircraft entered the correct checkpoint
            if (other.transform.CompareTag("checkpoint") &&
                other.gameObject == area.Checkpoints[NextCheckpointIndex])
            {
                GotCheckpoint();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Ignore collisions with other aircraft
            if (!collision.transform.CompareTag("agent"))
            {
                if (area.trainingMode)
                {
                    // Penalise crash during training
                    AddReward(-1f);
                    EndEpisode();
                }
                else
                {
                    // Show explosion and reset during race
                    StartCoroutine(ExplosionReset());
                }
            }
        }

        private IEnumerator ExplosionReset()
        {
            // Stop aircraft movement
            FreezeAgent();

            // Hide aircraft and show explosion
            meshObject.SetActive(false);
            explosionEffect.transform.position = transform.position;
            explosionEffect.SetActive(true);

            yield return new WaitForSeconds(2f);

            // Show aircraft again and hide explosion
            meshObject.SetActive(true);
            explosionEffect.SetActive(false);

            // Reset aircraft position
            area.ResetAgentPosition(agent: this);

            yield return new WaitForSeconds(1f);

            // Let aircraft fly again
            ThawAgent();
        }

        internal void GiveModel(string v, ModelAsset model)
        {
            // Assign the correct AI model for the selected difficulty
            behaviorParameters.Model = model;
            behaviorParameters.BehaviorName = v;
        }
    }
}