using UnityEngine;
using UnityEngine.UI;

// PROVISIONAL V1 low-resolution pixel render controller.
// Renders the attached Camera into a runtime RenderTexture and displays it
// full-screen via a runtime Screen Space - Overlay Canvas with letterboxing/pillarboxing.
[RequireComponent(typeof(Camera))]
public sealed class PixelRenderController : MonoBehaviour
{
    // PROVISIONAL internal resolution; final resolution is TBD in GDD section 1.3.
    [SerializeField] private int internalWidth = 640;
    // PROVISIONAL internal resolution; final resolution is TBD in GDD section 1.3.
    [SerializeField] private int internalHeight = 360;
    // PROVISIONAL toggle state for comparing low-res vs native rendering.
    [SerializeField] private bool pixelEffectEnabled = true;

    private Camera targetCamera;
    private Camera displayCamera;
    private RenderTexture renderTexture;
    private GameObject canvasObject;
    private Canvas displayCanvas;
    private RawImage displayImage;
    private AspectRatioFitter aspectFitter;

    public int InternalWidth => internalWidth;
    public int InternalHeight => internalHeight;
    public Camera DisplayCamera => displayCamera;

    public bool Enabled
    {
        get => pixelEffectEnabled;
        set
        {
            if (pixelEffectEnabled == value)
            {
                return;
            }

            pixelEffectEnabled = value;
            ApplyState();
        }
    }

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        EnsureDisplayCanvas();
    }

    private void OnEnable()
    {
        ApplyState();
    }

    private void OnDisable()
    {
        DetachAndReleaseRenderTexture();
        if (displayCamera != null)
        {
            displayCamera.enabled = false;
        }
        if (displayCanvas != null)
        {
            displayCanvas.enabled = false;
        }
    }

    private void OnDestroy()
    {
        DetachAndReleaseRenderTexture();
        if (displayCamera != null)
        {
            Destroy(displayCamera.gameObject);
            displayCamera = null;
        }
        if (canvasObject != null)
        {
            Destroy(canvasObject);
            canvasObject = null;
            displayCanvas = null;
            displayImage = null;
            aspectFitter = null;
        }
    }

    public void SetResolution(int width, int height)
    {
        int clampedWidth = Mathf.Max(1, width);
        int clampedHeight = Mathf.Max(1, height);
        if (internalWidth == clampedWidth && internalHeight == clampedHeight && renderTexture != null)
        {
            return;
        }

        internalWidth = clampedWidth;
        internalHeight = clampedHeight;

        if (isActiveAndEnabled && pixelEffectEnabled)
        {
            RecreateRenderTexture();
            ApplyState();
        }
    }

    private void ApplyState()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        if (!isActiveAndEnabled || !pixelEffectEnabled)
        {
            DetachAndReleaseRenderTexture();
            if (displayCamera != null)
            {
                displayCamera.enabled = false;
            }
            if (displayCanvas != null)
            {
                displayCanvas.enabled = false;
            }
            return;
        }

        EnsureDisplayCamera();
        EnsureDisplayCanvas();
        if (renderTexture == null || renderTexture.width != internalWidth || renderTexture.height != internalHeight)
        {
            RecreateRenderTexture();
        }

        targetCamera.targetTexture = renderTexture;
        displayCamera.enabled = true;
        displayImage.texture = renderTexture;
        aspectFitter.aspectRatio = (float)internalWidth / internalHeight;
        displayCanvas.enabled = true;
    }

    private void RecreateRenderTexture()
    {
        DetachAndReleaseRenderTexture();

        renderTexture = new RenderTexture(internalWidth, internalHeight, 24)
        {
            name = "PixelRenderRT",
            filterMode = FilterMode.Point,
            useMipMap = false,
            autoGenerateMips = false,
            antiAliasing = 1
        };
        renderTexture.Create();
    }

    private void DetachAndReleaseRenderTexture()
    {
        if (targetCamera != null && targetCamera.targetTexture == renderTexture)
        {
            targetCamera.targetTexture = null;
        }

        if (displayImage != null)
        {
            displayImage.texture = null;
        }

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }
    }

    private void EnsureDisplayCamera()
    {
        if (displayCamera != null)
        {
            return;
        }

        GameObject camObject = new GameObject("DisplayCamera");
        camObject.transform.SetParent(transform, false);

        displayCamera = camObject.AddComponent<Camera>();
        displayCamera.cullingMask = 0;
        displayCamera.clearFlags = CameraClearFlags.SolidColor;
        displayCamera.backgroundColor = Color.black;
        displayCamera.orthographic = true;
        displayCamera.depth = targetCamera != null ? targetCamera.depth - 100f : -100f;
        displayCamera.allowHDR = false;
        displayCamera.allowMSAA = false;
        displayCamera.targetDisplay = 0;
    }

    private void EnsureDisplayCanvas()
    {
        if (canvasObject != null)
        {
            return;
        }

        canvasObject = new GameObject("PixelRenderCanvas");
        canvasObject.transform.SetParent(transform, false);

        displayCanvas = canvasObject.AddComponent<Canvas>();
        displayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        displayCanvas.sortingOrder = -100;

        GameObject bgObject = new GameObject("LetterboxBackground");
        bgObject.transform.SetParent(canvasObject.transform, false);
        RectTransform bgRect = bgObject.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        Image bgImage = bgObject.AddComponent<Image>();
        bgImage.color = Color.black;
        bgImage.raycastTarget = false;

        GameObject imageObject = new GameObject("PixelRenderImage");
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform imageRect = imageObject.AddComponent<RectTransform>();
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        displayImage = imageObject.AddComponent<RawImage>();
        displayImage.raycastTarget = false;

        aspectFitter = imageObject.AddComponent<AspectRatioFitter>();
        aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectFitter.aspectRatio = (float)internalWidth / internalHeight;
    }
}
