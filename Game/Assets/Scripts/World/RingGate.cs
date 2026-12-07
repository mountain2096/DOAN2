using System;
using System.Collections;
using UnityEngine;

/// <summary>Signals and briefly highlights a traversed SkyDistrict speed gate.</summary>
public sealed class RingGate : MonoBehaviour
{
    public static event Action<RingGate> OnPassed;
    [SerializeField] private Renderer gateRenderer;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private float flashDuration = 1.5f;
    private MaterialPropertyBlock block;
    private Color baseColor;
    private Coroutine flash;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        if (gateRenderer != null && gateRenderer.sharedMaterial != null)
            baseColor = gateRenderer.sharedMaterial.HasProperty("_EmissionColor") ? gateRenderer.sharedMaterial.GetColor("_EmissionColor") : Color.cyan;
    }

    public void Configure(Renderer target, Color normalColor)
    {
        gateRenderer = target;
        baseColor = normalColor;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;
        OnPassed?.Invoke(this);
        // TODO: award a traversal reward when a progression system is wired to gates.
        if (flash != null) StopCoroutine(flash);
        flash = StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        SetEmission(activeColor);
        yield return new WaitForSeconds(flashDuration);
        SetEmission(baseColor);
        flash = null;
    }

    private void SetEmission(Color color)
    {
        if (gateRenderer == null) return;
        gateRenderer.GetPropertyBlock(block);
        block.SetColor("_EmissionColor", color);
        gateRenderer.SetPropertyBlock(block);
    }
}
