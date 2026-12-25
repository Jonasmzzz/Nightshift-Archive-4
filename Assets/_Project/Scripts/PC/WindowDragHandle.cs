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
            window.localPosition = Inside(window, local + grabOffset);
        }

        /// <summary>
        /// Das Fenster bleibt ganz auf der Arbeitsfläche: nie hinter der Taskleiste, nie über den Monitorrand.
        /// </summary>
        static Vector2 Inside(RectTransform window, Vector2 target)
        {
            var area = ((RectTransform)window.parent).rect;
            float halfW = window.rect.width * 0.5f, halfH = window.rect.height * 0.5f;
            target.x = window.rect.width >= area.width
                ? area.center.x : Mathf.Clamp(target.x, area.xMin + halfW, area.xMax - halfW);
            // Passt es in der Höhe nicht, bleibt die Titelleiste oben erreichbar.
            target.y = window.rect.height >= area.height
                ? area.yMax - halfH : Mathf.Clamp(target.y, area.yMin + halfH, area.yMax - halfH);
            return target;
        }

        bool ToLocal(PointerEventData eventData, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)window.parent, eventData.position, eventData.pressEventCamera, out local);
    }
}
