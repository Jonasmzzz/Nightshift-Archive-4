using UnityEngine;
using UnityEngine.EventSystems;

namespace Nachtschicht
{
    /// <summary>Titelleiste: verschiebt das Fenster innerhalb des Desktops (auch im World-Space-Canvas).</summary>
    public class WindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public RectTransform window;
        Vector2 grabOffset;

        public void OnBeginDrag(PointerEventData eventData)
        {
            window.SetAsLastSibling();
            if (ToLocal(eventData, out var local)) grabOffset = (Vector2)window.localPosition - local;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!ToLocal(eventData, out var local)) return;
            var area = ((RectTransform)window.parent).rect;
            var target = local + grabOffset;
            float halfW = window.rect.width * 0.5f, halfH = window.rect.height * 0.5f;
            // Ein Stück Titelleiste bleibt immer greifbar.
            target.x = Mathf.Clamp(target.x, area.xMin - halfW + 80, area.xMax + halfW - 80);
            target.y = Mathf.Clamp(target.y, area.yMin - halfH + 90, area.yMax - halfH);
            window.localPosition = target;
        }

        bool ToLocal(PointerEventData eventData, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)window.parent, eventData.position, eventData.pressEventCamera, out local);
    }
}
