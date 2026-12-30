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
            bool sharp = seat.Focused && !GameState.InMenu && !HdrCalibration.Active;
            if (sharp) uiCamera.fieldOfView = mainCamera.fieldOfView;
            uiCamera.enabled = sharp;
            // Was nur im Livestream zu sehen ist, sieht man nie mit eigenen Augen.
            int eyes = ~(1 << StreamRoom.Layer);
            mainCamera.cullingMask = sharp ? eyes & ~(1 << UiLayer) : eyes;
        }
    }
}
