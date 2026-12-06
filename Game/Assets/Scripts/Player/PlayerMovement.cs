using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    // PROVISIONAL test value; tune after play-mode testing.
    [SerializeField] private float moveSpeed = 6f;
    // PROVISIONAL test value; tune after play-mode testing.
    [SerializeField] private float jumpHeight = 1.2f;
    // PROVISIONAL test value; tune after play-mode testing.
    [SerializeField] private float gravity = -20f;

    private CharacterController characterController;
    private IInputProvider inputProvider;
    private float verticalVelocity;
    private bool grappleControlActive;
    private float moveSpeedMultiplier = 1f;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        inputProvider = GetComponent<IInputProvider>();

        if (inputProvider == null)
        {
            Debug.LogError("PlayerMovement requires a component implementing IInputProvider on the same GameObject.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (grappleControlActive)
        {
            return;
        }

        bool grounded = characterController.isGrounded;
        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = 0f;
        }

        Vector2 moveInput = inputProvider.Move;
        Vector3 planarMovement = transform.right * moveInput.x + transform.forward * moveInput.y;
        planarMovement = Vector3.ClampMagnitude(planarMovement, 1f) * (moveSpeed * moveSpeedMultiplier);

        if (grounded && inputProvider.JumpPressed)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = planarMovement + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    public bool BeginGrappleControl()
    {
        if (grappleControlActive || !enabled)
        {
            return false;
        }

        grappleControlActive = true;
        verticalVelocity = 0f;
        return true;
    }

    public void MoveByGrapple(Vector3 displacement)
    {
        if (grappleControlActive && characterController != null)
        {
            characterController.Move(displacement);
        }
    }

    public void EndGrappleControl()
    {
        grappleControlActive = false;
        verticalVelocity = 0f;
    }

    public void MultiplyMoveSpeed(float multiplier)
    {
        if (multiplier > 0f)
        {
            moveSpeedMultiplier *= multiplier;
        }
    }
}
