using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>Die Hauskameras und der Mann, den man auf ihnen sieht.</summary>
    public static partial class ApartmentBuilder
    {
        /// <summary>Der Livestream des Zimmers samt den beiden, die nur darin zu sehen sind.</summary>
        static void BuildStream(FirstPersonController player)
        {
            var root = Group("Livestream");
            var stream = root.gameObject.AddComponent<StreamRoom>();
            player.playerCamera.cullingMask &= ~(1 << StreamRoom.Layer);

            Camera Lens(string name, Vector3 eye, Vector3 look)
            {
                var camera = new GameObject(name).AddComponent<Camera>();
                camera.transform.SetParent(root, true);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                camera.fieldOfView = 68;
                camera.nearClipPlane = 0.22f; // die Linse auf dem Schrank sieht sich nicht selbst
                camera.farClipPlane = 20f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.enabled = false;
                return camera;
            }

            stream.shelf = Lens("Bild Schrank", new Vector3(1.66f, 2.16f, 0.9f), new Vector3(-0.5f, 0.75f, 1.2f));
            stream.corner = Lens("Bild Ecke", new Vector3(-1.25f, 2.35f, -1.55f), new Vector3(-0.2f, 0.8f, 1.2f));

            GameObject Hidden(Transform figure, string name)
            {
                figure.name = name;
                foreach (var t in figure.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = StreamRoom.Layer;
                foreach (var r in figure.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return figure.gameObject;
            }

            stream.you = Hidden(Character(root, Figur.Verfolger, new Vector3(-0.3f, 0, 1.08f), 0, sitting: true), "Du");
            var behind = Character(root, Figur.Aussendienst, new Vector3(-0.62f, 0, 0.48f), 12, headRoll: 14);
            stream.lurker = Hidden(behind, "Hinter dir");
        }

        static void BuildCameras(FirstPersonController player)
        {
            var root = Group("Hauskameras");
            var stalker = root.gameObject.AddComponent<Stalker>();
            stalker.player = player;
            stalker.door = Object.FindAnyObjectByType<FrontDoor>();

            var man = Character(root, Figur.Aussendienst, new Vector3(0, -30f, 0), 0);
            man.name = "Mann (Kameras)";
            Breathe(man, 14);
            stalker.figure = man;

            // Wo er steht, und von wo die Kamera ihn sieht.
            var spots = new[]
            {
                (stand: new Vector3(0.2f, Street, 5.6f), eye: new Vector3(1.4f, Ground + 2.95f, 2.55f), look: new Vector3(0.3f, Street + 0.7f, 6f)),
                (stand: new Vector3(1.4f, Ground, -1.0f), eye: new Vector3(1.95f, Ground + 2.3f, -3.8f), look: new Vector3(1.3f, Ground + 0.8f, 0f)),
                (stand: new Vector3(1.8f, Half2, -8.85f), eye: new Vector3(1.85f, 1.55f, -6.3f), look: new Vector3(1.75f, -0.55f, -8.6f)),
                (stand: new Vector3(1.4f, Floor2, -4.62f), eye: new Vector3(-1.05f, 2.3f, -5.95f), look: new Vector3(1.2f, 0.95f, -4.5f))
            };

            stalker.spots = new Transform[spots.Length];
            stalker.feeds = new Camera[spots.Length];
            stalker.nightLights = new Light[spots.Length];
            stalker.floods = new Light[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var (stand, eye, look) = spots[i];
                var group = Group("Kamera " + (i + 1), root);

                var spot = Group("Standplatz", group);
                var toCamera = eye - stand;
                spot.SetPositionAndRotation(stand, Quaternion.Euler(0, Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg, 0));
                stalker.spots[i] = spot;

                var camera = new GameObject("Bild").AddComponent<Camera>();
                camera.transform.SetParent(group, true);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                camera.fieldOfView = 68;
                camera.nearClipPlane = 0.08f;
                camera.farClipPlane = 45f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.01f, 0.012f, 0.016f);
                camera.enabled = false;
                stalker.feeds[i] = camera;

                // Drinnen hängt das Licht über ihm statt an der Linse, sonst strahlen nur die nahen Wände.
                var above = stand + Vector3.up * 2.1f + Vector3.ProjectOnPlane(toCamera, Vector3.up).normalized * 0.8f;
                var night = PointLight("Nachtlicht", group, i == 0 ? eye + (look - eye).normalized * 0.4f : above, "#9fb8c8",
                    i == 0 ? 1.6f : 1.5f, i == 0 ? 7f : 4.5f);
                night.enabled = false;
                stalker.nightLights[i] = night;

                var flood = PointLight("Flutlicht", group, Vector3.Lerp(eye, stand + Vector3.up * 2f, 0.6f), "#ffe2b0", 4f, 7f);
                flood.enabled = false;
                stalker.floods[i] = flood;
            }
        }
    }
}
