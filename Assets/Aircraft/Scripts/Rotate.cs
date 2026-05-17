using UnityEngine;



namespace Aircraft
{
    public class Rotate : MonoBehaviour
    {
        [Tooltip("Thee Speed At Which To Rotate")]
        public Vector3 rotateSpeed;

        [Tooltip("Whether To Randomize The Start Position")]
        public bool randomize = false;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            // Randomize Start Position
            if (randomize) transform.Rotate(rotateSpeed.normalized * UnityEngine.Random.Range(0f, 360f));
        }

        // Update is called once per frame
        void Update()
        {
            transform.Rotate(rotateSpeed * Time.deltaTime, Space.Self);
        }
    }
}