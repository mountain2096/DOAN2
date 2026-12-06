using UnityEngine;

namespace DoAn2.Visual
{
    /// <summary>
    /// Lightweight code-driven bob and sway for the golem visual child (V4, PROVISIONAL).
    /// Animates only the visual transform; does not touch the physics Rigidbody or colliders.
    /// </summary>
    public sealed class EnemyGolemBob : MonoBehaviour
    {
        [SerializeField] private Rigidbody targetRigidbody;
        [SerializeField] private float bobAmplitude = 0.06f;
        [SerializeField] private float bobFrequency = 8f;
        [SerializeField] private float swayAngleDegrees = 4f;
        [SerializeField] private float moveThreshold = 0.25f;
        [SerializeField] private float returnSpeed = 10f;

        private Vector3 baseLocalPos;
        private Quaternion baseLocalRot;
        private float phase;

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
            baseLocalRot = transform.localRotation;

            if (targetRigidbody == null)
            {
                targetRigidbody = GetComponentInParent<Rigidbody>();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool isMoving = false;
            if (targetRigidbody != null)
            {
                Vector3 vel = targetRigidbody.linearVelocity;
                float horizSqr = vel.x * vel.x + vel.z * vel.z;
                isMoving = horizSqr > moveThreshold * moveThreshold;
            }

            if (isMoving)
            {
                phase += dt * bobFrequency;
                float bobY = Mathf.Abs(Mathf.Sin(phase)) * bobAmplitude;
                float swayZ = Mathf.Sin(phase * 0.5f) * swayAngleDegrees;
                transform.localPosition = baseLocalPos + new Vector3(0f, bobY, 0f);
                transform.localRotation = baseLocalRot * Quaternion.Euler(0f, 0f, swayZ);
            }
            else
            {
                float t = 1f - Mathf.Exp(-returnSpeed * dt);
                transform.localPosition = Vector3.Lerp(transform.localPosition, baseLocalPos, t);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, baseLocalRot, t);
            }
        }
    }
}
