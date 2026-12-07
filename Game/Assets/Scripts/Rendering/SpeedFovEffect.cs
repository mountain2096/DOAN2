using UnityEngine;
public sealed class SpeedFovEffect : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private float maxExtraFov = 12f;
    [SerializeField] private float speedStart = 12f;
    [SerializeField] private float speedFull = 35f;
    [SerializeField] private float smoothSpeed = 5f;
    private Camera cam; private float baseFov;
    private void Awake() { cam = GetComponent<Camera>(); baseFov = cam.fieldOfView; if (movement == null) movement = GetComponentInParent<PlayerMovement>(); }
    private void Update() { if (Time.timeScale <= 0f || movement == null) return; float t = Mathf.InverseLerp(speedStart, speedFull, movement.Velocity.magnitude); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + maxExtraFov * t, 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)); }
}
