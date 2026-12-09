using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement), typeof(CharacterController))]
public sealed class SwingPhysicsMotor : MonoBehaviour
{
    [Header("Constraint Solver")]
    [SerializeField, Range(1, 8)]
    private int constraintPasses = 4;

    private PlayerMovement movement;
    private CharacterController controller;

    private void Awake()
    {
        CacheComponents();
    }

    private void OnEnable()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        // Get the CharacterController directly. Do not depend on another
        // component's Awake() running before this component's Awake().
        if (movement == null)
            movement = GetComponent<PlayerMovement>();

        if (controller == null)
            controller = GetComponent<CharacterController>();
    }

    private Vector3 GetPivot()
    {
        CacheComponents();

        if (controller == null)
            return transform.position;

        // Keep the same pivot convention used by GrappleSystem.Pivot().
        return transform.position + Vector3.up * (controller.height * 0.5f);
    }

    public void CalculateVelocityComponents(
        Vector3 anchorPoint,
        out Vector3 radialVelocity,
        out Vector3 tangentialVelocity)
    {
        CacheComponents();

        Vector3 velocity = movement != null
            ? movement.Velocity
            : Vector3.zero;

        Vector3 ropeDirection = GetPivot() - anchorPoint;

        if (ropeDirection.sqrMagnitude < 0.0001f)
        {
            radialVelocity = Vector3.zero;
            tangentialVelocity = velocity;
            return;
        }

        ropeDirection.Normalize();

        radialVelocity = Vector3.Project(velocity, ropeDirection);
        tangentialVelocity = velocity - radialVelocity;
    }

    public Vector3 ConstrainAndMove(
        Vector3 velocity,
        float deltaTime,
        Vector3 leftAnchor,
        float leftRopeLength,
        bool leftAttached,
        Vector3 rightAnchor,
        float rightRopeLength,
        bool rightAttached)
    {
        CacheComponents();

        if (movement == null || controller == null ||
            deltaTime <= 0f || !movement.enabled)
        {
            return velocity;
        }

        Vector3 previousPivot = GetPivot();
        Vector3 targetPivot = previousPivot + velocity * deltaTime;

        // Solve both rope constraints iteratively. Applying the second rope
        // can disturb the first one, so repeat until both are within tolerance.
        for (int pass = 0; pass < constraintPasses; pass++)
        {
            bool changed = false;

            if (leftAttached)
            {
                changed |= ConstrainPredictedPosition(
                    ref targetPivot, ref velocity,
                    leftAnchor, leftRopeLength);
            }

            if (rightAttached)
            {
                changed |= ConstrainPredictedPosition(
                    ref targetPivot, ref velocity,
                    rightAnchor, rightRopeLength);
            }

            if (!changed)
                break;
        }

        movement.Velocity = velocity;
        movement.MoveSwing(targetPivot - previousPivot);
        velocity = movement.Velocity;

        // CharacterController collisions may prevent the predicted move.
        // Correct any rope over-extension that remains after the collision.
        for (int pass = 0; pass < constraintPasses; pass++)
        {
            bool corrected = false;

            if (leftAttached)
            {
                corrected |= CorrectAfterCollision(
                    leftAnchor, leftRopeLength, ref velocity);
            }

            if (rightAttached)
            {
                corrected |= CorrectAfterCollision(
                    rightAnchor, rightRopeLength, ref velocity);
            }

            if (!corrected)
                break;
        }

        movement.Velocity = velocity;
        return velocity;
    }

    private static bool ConstrainPredictedPosition(
        ref Vector3 position,
        ref Vector3 velocity,
        Vector3 anchorPoint,
        float ropeLength)
    {
        if (ropeLength <= 0f)
            return false;

        Vector3 radial = position - anchorPoint;
        float distance = radial.magnitude;

        if (distance <= ropeLength || distance < 0.0001f)
            return false;

        Vector3 radialDirection = radial / distance;

        // Remove only velocity moving away from the anchor.
        // Tangential velocity is retained so the player keeps swinging.
        float outwardSpeed = Vector3.Dot(velocity, radialDirection);

        if (outwardSpeed > 0f)
            velocity -= radialDirection * outwardSpeed;

        position = anchorPoint + radialDirection * ropeLength;
        return true;
    }

    private bool CorrectAfterCollision(
        Vector3 anchorPoint,
        float ropeLength,
        ref Vector3 velocity)
    {
        if (ropeLength <= 0f)
            return false;

        Vector3 currentPivot = GetPivot();
        Vector3 radial = currentPivot - anchorPoint;
        float distance = radial.magnitude;

        if (distance <= ropeLength + 0.0001f ||
            distance < 0.0001f)
        {
            return false;
        }

        Vector3 radialDirection = radial / distance;
        float outwardSpeed = Vector3.Dot(velocity, radialDirection);

        if (outwardSpeed > 0f)
            velocity -= radialDirection * outwardSpeed;

        Vector3 correctedPivot =
            anchorPoint + radialDirection * ropeLength;

        movement.Velocity = velocity;
        movement.MoveSwing(correctedPivot - currentPivot);
        velocity = movement.Velocity;

        return true;
    }
}
