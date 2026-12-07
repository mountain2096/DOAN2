using UnityEngine;

/// <summary>
/// Keeps play mode and standalone gameplay from rendering without a frame limit.
/// </summary>
internal static class FrameRateLimiter
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyFrameLimit()
    {
        QualitySettings.vSyncCount = 1;
        Application.targetFrameRate = 60;
    }
}
