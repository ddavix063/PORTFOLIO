using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [SerializeField] private RectTransform baseRect;
        [SerializeField] private RectTransform knob;
        [SerializeField, Range(0.2f, 1f)] private float handleRange = 0.65f;
        public Vector2 Value { get; private set; }
        private Canvas canvas;

        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>();
            if (!baseRect) baseRect = transform as RectTransform;
        }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (!baseRect || !knob) return;
            Camera cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, eventData.position, cam, out var local)) return;
            Vector2 half = baseRect.rect.size * 0.5f;
            Vector2 normalized = new Vector2(local.x / half.x, local.y / half.y);
            Value = Vector2.ClampMagnitude(normalized, 1f);
            knob.anchoredPosition = new Vector2(Value.x * half.x * handleRange, Value.y * half.y * handleRange);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void ResetStick()
        {
            Value = Vector2.zero;
            if (knob) knob.anchoredPosition = Vector2.zero;
        }
    }
}