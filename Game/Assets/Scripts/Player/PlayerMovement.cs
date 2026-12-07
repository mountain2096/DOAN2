using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundFriction = 14f;
    [SerializeField] private float airDrag = 0.15f;
    [SerializeField] private float airControlAccel = 10f;
    [SerializeField] private Transform movementCamera;
    private CharacterController controller;
    private IInputProvider input;
    private GrappleSystem grappleSystem;
    private AirDash airDash;
    private Vector3 velocity;
    private bool externalControl;
    private float speedMultiplier = 1f;
    private float airDragMultiplier = 1f;
    private float airControlMultiplier = 1f;
    private Vector3 swingWallNormal;
    private float ignoreGroundResponseUntil;
    private float gravityScale = 1f;

    public Vector3 Velocity { get => velocity; set => velocity = value; }
    public bool GroundedState => !externalControl && controller != null && controller.isGrounded;
    public bool IsGroundedForGrapple => controller != null && controller.isGrounded && Time.time >= ignoreGroundResponseUntil;
    public CharacterController Controller => controller;
    public Transform MovementCamera { get => movementCamera; set => movementCamera = value; }
    public float WalkSpeed => moveSpeed * speedMultiplier;
    public float GravityScale => gravityScale;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        input = GetComponent<IInputProvider>();
        grappleSystem = GetComponent<GrappleSystem>();
        airDash = GetComponent<AirDash>();
        if (movementCamera == null && Camera.main != null) movementCamera = Camera.main.transform;
        if (input == null) { enabled = false; return; }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || externalControl) return;
        float dt = Time.deltaTime;
        bool grounded = controller.isGrounded;
        Vector2 move = input.Move;
        Transform basis = movementCamera != null ? movementCamera : transform;
        Vector3 forward = basis.forward; forward.y = 0f; forward.Normalize();
        Vector3 right = basis.right; right.y = 0f; right.Normalize();
        Vector3 desired = Vector3.ClampMagnitude(right * move.x + forward * move.y, 1f) * WalkSpeed;
        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        if (grounded && Time.time >= ignoreGroundResponseUntil)
        {
            if (velocity.y < 0f) velocity.y = -1f;
            if (horizontal.magnitude > WalkSpeed + 0.01f)
                horizontal = Vector3.MoveTowards(horizontal, Vector3.ClampMagnitude(horizontal, WalkSpeed), groundFriction * dt);
            else horizontal = desired;
            if (input.JumpPressed && (airDash == null || !airDash.ConsumeJumpThisFrame) && !input.GrappleHeld && (grappleSystem == null || !grappleSystem.ShouldSuppressJump)) velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        else
        {
            horizontal *= Mathf.Max(0f, 1f - airDrag * airDragMultiplier * dt);
            if (desired.sqrMagnitude > 0f) horizontal += Vector3.ClampMagnitude(desired.normalized * airControlAccel * airControlMultiplier * dt, airControlAccel * airControlMultiplier * dt);
            velocity.y += gravity * gravityScale * dt;
        }
        velocity.x = horizontal.x; velocity.z = horizontal.z;
        CollisionFlags flags = controller.Move(velocity * dt);
        ResolveCollision(flags);
        if (!externalControl && controller.isGrounded && velocity.y < 0f && Time.time >= ignoreGroundResponseUntil) velocity.y = -1f;
    }

    public void SetExternalControl(bool active) => externalControl = active;
    public void SuppressGroundResponse(float seconds) => ignoreGroundResponseUntil = Mathf.Max(ignoreGroundResponseUntil, Time.time + Mathf.Max(0f, seconds));
    public void SetAirDragMultiplier(float multiplier) => airDragMultiplier = Mathf.Max(0f, multiplier);
    public void SetAirControlMultiplier(float multiplier) => airControlMultiplier = Mathf.Max(0f, multiplier);
    public void SetGravityScale(float multiplier) => gravityScale = Mathf.Max(0f, multiplier);
    public void MoveExternal(Vector3 displacement)
    {
        if (externalControl && controller != null && Time.timeScale > 0f)
            ResolveCollision(controller.Move(displacement));
    }
    public void MoveSwing(Vector3 displacement)
    {
        if (!externalControl || controller == null || Time.timeScale <= 0f) return;
        swingWallNormal = Vector3.zero;
        CollisionFlags flags = controller.Move(displacement);
        // Preserve swing momentum at floor contact; cancel only the component entering a wall.
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
        if ((flags & CollisionFlags.Below) != 0 && velocity.y < 0f && Time.time >= ignoreGroundResponseUntil) velocity.y = 0f;
        if ((flags & CollisionFlags.Sides) != 0 && swingWallNormal.sqrMagnitude > 0.01f)
        {
            Vector3 normal = Vector3.ProjectOnPlane(swingWallNormal, Vector3.up).normalized;
            float intoWall = Vector3.Dot(velocity, normal);
            if (intoWall < 0f) velocity -= normal * intoWall;
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (externalControl && Mathf.Abs(hit.normal.y) < 0.5f) swingWallNormal = hit.normal;
    }
    public void MultiplyMoveSpeed(float multiplier) { if (multiplier > 0f) speedMultiplier *= multiplier; }
    private void ResolveCollision(CollisionFlags flags)
    {
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
        if ((flags & CollisionFlags.Below) != 0 && velocity.y < 0f && Time.time >= ignoreGroundResponseUntil) velocity.y = -1f;
        if ((flags & CollisionFlags.Sides) != 0)
        {
            Vector3 before = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 actual = controller.velocity; actual.y = 0f;
            if (Vector3.Dot(before, actual) < before.sqrMagnitude * 0.5f) velocity = Vector3.ProjectOnPlane(velocity, (before - actual).normalized);
        }
    }
}
