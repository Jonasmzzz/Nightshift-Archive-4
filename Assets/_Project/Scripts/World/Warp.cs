using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Bringt die Spielfigur an einen anderen Schauplatz (Story-Aktion "warp", id = Name des Ortes).
    /// Ab- und Aufblenden macht die Geschichte selbst.
    /// </summary>
    public class Warp : MonoBehaviour
    {
        [Serializable]
        public struct Place
        {
            public string name;
            public Vector3 position;
            public float yaw;
        }

        public FirstPersonController player;
        public Place[] places;

        void Start() => StoryDirector.Instance.RegisterAction("warp", a =>
        {
            foreach (var place in places)
                if (place.name == a.id)
                {
                    HideSpot.Leave();
                    player.SetPose(place.position, place.yaw, 0);
                    return;
                }
            Debug.LogWarning($"[Story] Ort '{a.id}' gibt es nicht.");
        });
    }
}
