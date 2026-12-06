using UnityEngine;

public sealed class CameraController : MonoBehaviour
{
    // PROVISIONAL test value; tune after play-mode testing.
    [SerializeField] private float sensitivity = 0.1f;
    // PROVISIONAL test value; tune after play-mode testing.
    [SerializeField] private float minimumPitch = -85f;
    // PROVISIONAL test value; tune after play-mode testing.
    [SerializeField] private float maximumPitch = 85f;
    [SerializeField] private Transform playerBody;

    private IInputProvider inputProvider;
    private float pitch;
    private bool cursorLocked;

    public Transform PlayerBody
    {
        get => playerBody;
        set => playerBody = value;
    }

    private void Awake()
    {
        inputProvider = GetComponentInParent<IInputProvider>();
        if (inputProvider == null)
        {
            Debug.LogError("CameraController requires a parent component implementing IInputProvider.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        SetCursorLocked(true);
    }

    private void Update()
    {
        if (inputProvider.EscapePressed)
        {
            SetCursorLocked(false);
        }

        if (!cursorLocked || playerBody == null || Time.timeScale <= 0f)
        {
            return;
        }

        Vector2 look = inputProvider.Look;
        playerBody.Rotate(Vector3.up * (look.x * sensitivity));
        pitch = Mathf.Clamp(pitch - look.y * sensitivity, minimumPitch, maximumPitch);
        transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void SetCursorLocked(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
