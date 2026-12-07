using System.Collections.Generic;
using UnityEngine;

public sealed class RuinedCitySpawnGizmos : MonoBehaviour
{
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private List<Vector3> spawnPositions = new List<Vector3>();
    public bool ShowGizmos { get => showGizmos; set => showGizmos = value; }
    public List<Vector3> SpawnPositions { get => spawnPositions; set => spawnPositions = value; }

    private void OnDrawGizmos()
    {
        if (!showGizmos || spawnPositions == null) return;
        Gizmos.color = Color.cyan;
        foreach (Vector3 point in spawnPositions) Gizmos.DrawWireSphere(point + Vector3.up * 0.5f, 0.8f);
    }
}

public sealed class RuinedCityKillPlane : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
        if (movement == null) return;
        CharacterController controller = movement.GetComponent<CharacterController>();
        GrappleSystem grapple = movement.GetComponent<GrappleSystem>();
        if (grapple != null) grapple.ResetForRespawn();
        if (controller != null) controller.enabled = false;
        movement.transform.position = new Vector3(0f, 1f, -22f);
        if (controller != null) controller.enabled = true;
        movement.Velocity = Vector3.zero;
    }
}
