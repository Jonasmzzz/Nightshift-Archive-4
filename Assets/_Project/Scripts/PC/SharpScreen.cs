using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Sitzt man ruhig am PC, zeichnet eine zweite Kamera die Monitor-Oberfläche ohne Post-Processing:
    /// Filmkorn, Unschärfe und Tonemapping machen die Schrift sonst matschig.
    /// </summary>
    public class SharpScreen : MonoBehaviour
    {
        const int UiLayer = 5;

        public Camera mainCamera;
        public Camera uiCamera;
        public SeatController seat;

        void LateUpdate()
        {
            bool sharp = seat.Focused && !GameState.InMenu;
            if (sharp) uiCamera.fieldOfView = mainCamera.fieldOfView;
            uiCamera.enabled = sharp;
            mainCamera.cullingMask = sharp ? ~(1 << UiLayer) : ~0;
        }
    }
}
