using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// Constrains a full-screen UI root to the device's safe area.
    /// Keeps HUD elements clear of notches, rounded corners and the home indicator.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private ScreenOrientation lastOrientation;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            Vector2Int currentScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (lastSafeArea != Screen.safeArea
                || lastScreenSize != currentScreenSize
                || lastOrientation != Screen.orientation)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            if (!rectTransform) rectTransform = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safeArea = Screen.safeArea;
            Vector2 min = safeArea.position;
            Vector2 max = safeArea.position + safeArea.size;

            rectTransform.anchorMin = new Vector2(
                Mathf.Clamp01(min.x / Screen.width),
                Mathf.Clamp01(min.y / Screen.height));
            rectTransform.anchorMax = new Vector2(
                Mathf.Clamp01(max.x / Screen.width),
                Mathf.Clamp01(max.y / Screen.height));
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastOrientation = Screen.orientation;
        }
    }
}