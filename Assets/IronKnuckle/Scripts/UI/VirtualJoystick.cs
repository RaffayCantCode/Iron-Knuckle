#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Premium On-Screen Virtual Joystick for mobile touch and mouse dragging (Mechanic Card 1).
    /// Automatically applies anti-aliased circular ring & thumbstick sprites and highlights
    /// when held.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform backgroundRing;
        [SerializeField] private RectTransform handleKnob;
        [SerializeField] private float handleRadius = 56f;

        public Vector2 Value { get; private set; }
        public bool IsHeld { get; private set; }

        private Vector2 homePosition;
        private Canvas parentCanvas;
        private Camera uiCamera;
        private Image ringImage;
        private Image knobImage;

        private readonly Color idleRingColor = new Color(0.82f, 0.9f, 1f, 0.72f);
        private readonly Color activeRingColor = new Color(0.35f, 0.92f, 1f, 0.98f);
        private readonly Color idleKnobColor = new Color(0.22f, 0.85f, 1f, 0.92f);
        private readonly Color activeKnobColor = new Color(0.45f, 0.96f, 1f, 1f);

        private void Awake()
        {
            parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                uiCamera = parentCanvas.worldCamera;
            }

            if (backgroundRing == null)
            {
                Transform r = transform.Find("Joystick_OuterRing");
                if (r != null) backgroundRing = r as RectTransform;
            }
            if (handleKnob == null && backgroundRing != null)
            {
                Transform k = backgroundRing.Find("Joystick_Knob");
                if (k != null) handleKnob = k as RectTransform;
            }

            if (backgroundRing != null)
            {
                homePosition = backgroundRing.anchoredPosition;
                ringImage = backgroundRing.GetComponent<Image>();
                if (ringImage != null)
                {
                    ringImage.sprite = ProceduralUISprites.JoystickBaseRing;
                    ringImage.color = idleRingColor;
                }
            }

            if (handleKnob != null)
            {
                knobImage = handleKnob.GetComponent<Image>();
                if (knobImage != null)
                {
                    knobImage.sprite = ProceduralUISprites.JoystickKnob;
                    knobImage.color = idleKnobColor;
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsHeld = true;
            if (ringImage != null) ringImage.color = activeRingColor;
            if (knobImage != null) knobImage.color = activeKnobColor;
            if (handleKnob != null) handleKnob.localScale = Vector3.one * 1.1f;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (backgroundRing == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                backgroundRing, eventData.position, uiCamera, out Vector2 localPoint))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPoint, handleRadius);
                Value = clamped / Mathf.Max(1f, handleRadius);
                if (handleKnob != null)
                {
                    handleKnob.anchoredPosition = clamped;
                }
            }
        }

        private void OnDisable()
        {
            ResetStick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetStick();
        }

        private void ResetStick()
        {
            IsHeld = false;
            Value = Vector2.zero;
            if (handleKnob != null)
            {
                handleKnob.anchoredPosition = Vector2.zero;
                handleKnob.localScale = Vector3.one;
            }
            if (backgroundRing != null) backgroundRing.anchoredPosition = homePosition;
            if (ringImage != null) ringImage.color = idleRingColor;
            if (knobImage != null) knobImage.color = idleKnobColor;
        }
    }
}
