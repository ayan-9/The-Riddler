using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>
    /// A read-only InputField whose first click places the selection start where the mouse is, instead of the
    /// stock behaviour (select everything on focus), so the very first drag highlights exactly what it covers.
    /// </summary>
    public class ReadOnlyTextField : InputField
    {
        int clickAnchor = -1;

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (textComponent == null || eventData.button != PointerEventData.InputButton.Left) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(textComponent.rectTransform, eventData.pointerPressRaycast.screenPosition, eventData.pressEventCamera, out var local);
            clickAnchor = Mathf.Clamp(GetCharacterIndexFromPosition(local) + m_DrawStart, 0, text.Length);
            if (isFocused) { caretPositionInternal = caretSelectPositionInternal = clickAnchor; clickAnchor = -1; }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // activation happens a frame after the click and selects everything: put the anchor back at the click
            if (clickAnchor >= 0 && isFocused)
            {
                caretPositionInternal = caretSelectPositionInternal = clickAnchor;
                clickAnchor = -1;
                UpdateLabel();
            }
        }
    }
}
