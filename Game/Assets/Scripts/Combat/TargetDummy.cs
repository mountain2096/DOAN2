using UnityEngine;

[RequireComponent(typeof(Health))]
public sealed class TargetDummy : MonoBehaviour
{
    // PROVISIONAL test value; visual flash duration on hit.
    [SerializeField] private float flashDuration = 0.06f;
    // PROVISIONAL test value; flash color on hit (#F2F4F8 white).
    [SerializeField] private Color flashColor = new Color(0.949f, 0.957f, 0.973f, 1f);
    [SerializeField] private bool logDamage;

    private Health health;
    private Renderer cachedRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color originalColor = Color.white;
    private float flashTimer;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        health = GetComponent<Health>();
        cachedRenderer = GetComponentInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();

        if (cachedRenderer != null && cachedRenderer.sharedMaterial != null)
        {
            if (cachedRenderer.sharedMaterial.HasProperty(BaseColorId))
            {
                originalColor = cachedRenderer.sharedMaterial.GetColor(BaseColorId);
            }
            else if (cachedRenderer.sharedMaterial.HasProperty(ColorId))
            {
                originalColor = cachedRenderer.sharedMaterial.GetColor(ColorId);
            }
        }
    }

    private void OnEnable()
    {
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    private void Update()
    {
        if (flashTimer <= 0f)
        {
            return;
        }

        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f)
        {
            SetColor(originalColor);
        }
    }

    private void HandleDamaged(DamageInfo info, float currentHealth)
    {
        if (logDamage)
        {
            Debug.Log($"TargetDummy '{name}' took {info.amount} damage. Remaining HP: {currentHealth}", this);
        }
        flashTimer = flashDuration;
        SetColor(flashColor);
    }

    private void HandleDied(DamageInfo info)
    {
        Destroy(gameObject);
    }

    private void SetColor(Color color)
    {
        if (cachedRenderer == null)
        {
            return;
        }

        cachedRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(BaseColorId, color);
        propertyBlock.SetColor(ColorId, color);
        cachedRenderer.SetPropertyBlock(propertyBlock);
    }
}
