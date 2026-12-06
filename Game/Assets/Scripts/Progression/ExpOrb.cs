using UnityEngine;

public sealed class ExpOrb : MonoBehaviour
{
    // PROVISIONAL test values; the GDD leaves orb behavior values TBD.
    [SerializeField] private float magnetRange = 5f;
    [SerializeField] private float magnetSpeed = 10f;
    [SerializeField] private float pickupRange = 1.2f;
    [SerializeField] private float orbLifetime = 30f;

    private float expAmount;
    private ExperienceSystem playerExp;
    private Health playerHealth;
    private Transform playerTransform;

    public void SetExpAmount(float amount)
    {
        expAmount = Mathf.Max(0f, amount);
    }

    private void Start()
    {
        Destroy(gameObject, orbLifetime);

        playerExp = FindFirstObjectByType<ExperienceSystem>();
        if (playerExp != null)
        {
            playerTransform = playerExp.transform;
            playerHealth = playerExp.GetComponent<Health>();
        }
    }

    private void Update()
    {
        if (playerTransform == null || playerExp == null)
        {
            return;
        }

        if (playerHealth != null && playerHealth.IsDead)
        {
            return;
        }

        Vector3 toPlayer = playerTransform.position - transform.position;
        float sqrDistance = toPlayer.sqrMagnitude;

        if (sqrDistance <= pickupRange * pickupRange)
        {
            playerExp.AddExp(expAmount);
            Destroy(gameObject);
            return;
        }

        if (sqrDistance <= magnetRange * magnetRange)
        {
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, magnetSpeed * Time.deltaTime);
        }
    }
}
