using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nachtschicht
{
    /// <summary>Hier gehört der Rechtsklick dem, was darunter liegt (Minesweeper): Man steht davon nicht auf.</summary>
    public class RightClickArea : MonoBehaviour
    {
        static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        public static bool Covers(Vector2 pointer)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            events.RaycastAll(new PointerEventData(events) { position = pointer }, Hits);
            return Hits.Count > 0 && Hits[0].gameObject.GetComponentInParent<RightClickArea>() != null;
        }
    }
}
