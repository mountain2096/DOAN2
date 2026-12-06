using UnityEngine;

/// <summary>
/// Brief visual-only hit flash using MaterialPropertyBlock (no material instancing, zero per-hit allocations).
/// </summary>
[RequireComponent(typeof(Health))]
public sealed class HitFlash : MonoBehaviour
{
    [Header("Hit Flash (PROVISIONAL)")]
    [SerializeField] private float flashDuration = 0.06f;
    [SerializeField] private Color flashColor = new Color(0.949f, 0.957f, 0.973f, 1f); // #F2F4F8

    private Health health;
    private Renderer[] renderers;
    private MaterialPropertyBlock propertyBlock;
    private float flashTimer;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        health = GetComponent<Health>();
        renderers = GetComponentsInChildren<Renderer>(true);
        propertyBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }

        flashTimer = 0f;
        ClearFlash();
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
            ClearFlash();
        }
    }

    private void HandleDamaged(DamageInfo info, float currentHealth)
    {
        flashTimer = flashDuration;
        ApplyFlash();
    }

    private void HandleDied(DamageInfo info)
    {
        flashTimer = 0f;
        ClearFlash();
    }

    private void ApplyFlash()
    {
        if (renderers == null || propertyBlock == null)
        {
            return;
        }

        propertyBlock.SetColor(BaseColorId, flashColor);
        propertyBlock.SetColor(ColorId, flashColor);
        propertyBlock.SetColor(EmissionColorId, flashColor * 0.5f);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].SetPropertyBlock(propertyBlock);
            }
        }
    }

    private void ClearFlash()
    {
        if (renderers == null || propertyBlock == null)
        {
            return;
        }

        propertyBlock.Clear();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].SetPropertyBlock(propertyBlock);
            }
        }
    }
}
