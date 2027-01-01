using UnityEngine;

/// <summary>
/// Constrains a UI RectTransform to <see cref="Screen.safeArea"/> using normalized anchors.
/// Place full-bleed backgrounds and modal backdrops outside this container so they span 100% of the viewport.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    [SerializeField] private bool applyLeft = true;
    [SerializeField] private bool applyRight = true;
    [SerializeField] private bool applyTop = true;
    [SerializeField] private bool applyBottom = true;

    private RectTransform cachedRectTransform;
    private Rect lastSafeArea = Rect.zero;
    private int lastScreenWidth = -1;
    private int lastScreenHeight = -1;
    private int lastEdgeMask = -1;
    private bool hasManualOverride = false;

    private void Awake()
    {
        cachedRectTransform = GetComponent<RectTransform>();
        if (Application.isPlaying)
        {
            RefreshIfNeeded();
        }
    }

    private void OnEnable()
    {
        if (cachedRectTransform == null)
        {
            cachedRectTransform = GetComponent<RectTransform>();
        }
        if (Application.isPlaying)
        {
            lastScreenWidth = -1;
            RefreshIfNeeded();
        }
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        RefreshIfNeeded();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (!Application.isPlaying) return;
        RefreshIfNeeded();
    }

    /// <summary>
    /// Converts a pixel-space safe-area rect into clamped normalized RectTransform anchors in [0, 1].
    /// Returns full-viewport anchors (0,0)-(1,1) for degenerate dimensions, non-finite inputs, or inverted rects.
    /// </summary>
    public static (Vector2 anchorMin, Vector2 anchorMax) CalculateNormalizedAnchors(
        Rect safeArea,
        int screenWidth,
        int screenHeight)
    {
        if (screenWidth <= 0 || screenHeight <= 0)
        {
            return (Vector2.zero, Vector2.one);
        }

        float xMin = safeArea.xMin;
        float yMin = safeArea.yMin;
        float xMax = safeArea.xMax;
        float yMax = safeArea.yMax;

        if (!IsFinite(xMin) || !IsFinite(yMin) || !IsFinite(xMax) || !IsFinite(yMax))
        {
            return (Vector2.zero, Vector2.one);
        }

        if (xMin > xMax || yMin > yMax)
        {
            return (Vector2.zero, Vector2.one);
        }

        float minX = Mathf.Clamp01(xMin / screenWidth);
        float minY = Mathf.Clamp01(yMin / screenHeight);
        float maxX = Mathf.Clamp01(xMax / screenWidth);
        float maxY = Mathf.Clamp01(yMax / screenHeight);

        return (new Vector2(minX, minY), new Vector2(maxX, maxY));
    }

    /// <summary>
    /// Applies a specific pixel-space safe-area rect to this RectTransform, respecting the enabled edge toggles.
    /// Holds the applied rect as an override until <see cref="ClearSafeAreaOverride"/> is called.
    /// </summary>
    public void ApplySafeArea(Rect safeArea, int screenWidth, int screenHeight)
    {
        hasManualOverride = true;
        ApplySafeAreaInternal(safeArea, screenWidth, screenHeight);
    }

    /// <summary>
    /// Clears any manual safe-area override and resumes tracking <see cref="Screen.safeArea"/>.
    /// </summary>
    public void ClearSafeAreaOverride()
    {
        hasManualOverride = false;
        lastScreenWidth = -1;
        RefreshIfNeeded();
    }

    private void ApplySafeAreaInternal(Rect safeArea, int screenWidth, int screenHeight)
    {
        if (cachedRectTransform == null)
        {
            cachedRectTransform = GetComponent<RectTransform>();
        }
        if (cachedRectTransform == null) return;

        var (min, max) = CalculateNormalizedAnchors(safeArea, screenWidth, screenHeight);

        Vector2 finalMin = new Vector2(
            applyLeft ? min.x : 0f,
            applyBottom ? min.y : 0f);
        Vector2 finalMax = new Vector2(
            applyRight ? max.x : 1f,
            applyTop ? max.y : 1f);

        cachedRectTransform.anchorMin = finalMin;
        cachedRectTransform.anchorMax = finalMax;
        cachedRectTransform.offsetMin = Vector2.zero;
        cachedRectTransform.offsetMax = Vector2.zero;

        lastSafeArea = safeArea;
        lastScreenWidth = screenWidth;
        lastScreenHeight = screenHeight;
        lastEdgeMask = GetEdgeMask();
    }

    private void RefreshIfNeeded()
    {
        if (hasManualOverride) return;

        Rect currentSafeArea = Screen.safeArea;
        int currentWidth = Screen.width;
        int currentHeight = Screen.height;
        int currentEdgeMask = GetEdgeMask();

        if (currentSafeArea == lastSafeArea &&
            currentWidth == lastScreenWidth &&
            currentHeight == lastScreenHeight &&
            currentEdgeMask == lastEdgeMask)
        {
            return;
        }

        ApplySafeAreaInternal(currentSafeArea, currentWidth, currentHeight);
    }

    private int GetEdgeMask()
    {
        return (applyLeft ? 1 : 0) |
               (applyRight ? 2 : 0) |
               (applyTop ? 4 : 0) |
               (applyBottom ? 8 : 0);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
