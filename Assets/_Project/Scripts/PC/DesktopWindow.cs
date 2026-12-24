using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nachtschicht
{
    /// <summary>Ein verschiebbares, schließbares Fenster auf dem PC-Desktop.</summary>
    public class DesktopWindow : MonoBehaviour, IPointerDownHandler
    {
        public string Key;
        public RectTransform Content;
        public Action Closed;

        public void OnPointerDown(PointerEventData eventData) => Focus();

        public void Focus() => transform.SetAsLastSibling();

        public void Close()
        {
            Closed?.Invoke();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
