using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Nachtschicht.EditorTools
{
    public static partial class ApartmentBuilder
    {
        class Player
        {
            public FirstPersonController controller;
            public SeatController seat;
            public Camera camera, uiCamera;
        }

        static Player BuildPlayer()
        {
            var player = new GameObject("Spieler");
            player.transform.position = new Vector3(0.45f, 0.02f, -0.45f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.75f;
            controller.radius = 0.24f;
            controller.center = new Vector3(0, 0.9f, 0);
            controller.stepOffset = 0.2f;

            var camera = new GameObject("Kamera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0, 1.62f, 0);
            camera.fieldOfView = 68;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 90;
            camera.clearFlags = CameraClearFlags.SolidColor;
            // Entspricht dem obersten Himmel durch den Dunst, falls man steil nach oben aus dem Fenster schaut.
            camera.backgroundColor = Color.Lerp(RenderSettings.fogColor, SkyTop, 0.33f);
            camera.gameObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // Zweite Kamera für die gestochen scharfe Monitor-Oberfläche (siehe SharpScreen).
            var uiCamera = new GameObject("Bildschirm-Kamera").AddComponent<Camera>();
            uiCamera.transform.SetParent(camera.transform, false);
            uiCamera.nearClipPlane = 0.03f;
            uiCamera.farClipPlane = 10;
            uiCamera.cullingMask = 1 << 5;
            var uiData = uiCamera.GetUniversalAdditionalCameraData();
            uiData.renderType = CameraRenderType.Overlay;
            uiData.renderPostProcessing = false;
            cameraData.cameraStack.Add(uiCamera);
            uiCamera.enabled = false;

            var fps = player.AddComponent<FirstPersonController>();
            fps.playerCamera = camera;
            player.AddComponent<Interactor>().playerCamera = camera;

            var station = GameObject.Find("Arbeitsplatz PC").transform;
            var screenAnchor = Group("Bildschirmmitte", station);
            screenAnchor.position = ScreenCenter;
            var shoulder = Group("Schulterblick-Ziel", station);
            shoulder.position = new Vector3(1.35f, 1.0f, -2.2f);

            var seat = player.AddComponent<SeatController>();
            seat.player = fps;
            seat.screen = screenAnchor;
            seat.screenSize = new Vector2(0.72f, 0.405f);
            seat.screenFill = 0.82f;
            seat.overShoulderTarget = shoulder;
            station.GetComponent<PcStation>().seat = seat;

            var sharp = player.AddComponent<SharpScreen>();
            sharp.mainCamera = camera;
            sharp.uiCamera = uiCamera;
            sharp.seat = seat;

            return new Player { controller = fps, seat = seat, camera = camera, uiCamera = uiCamera };
        }

        static void BuildSystems(Player player)
        {
            // Monitor-Oberfläche
            var ui = new GameObject("Monitor UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.layer = 5;
            var canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = player.uiCamera;
            ui.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
            var rt = (RectTransform)ui.transform;
            rt.sizeDelta = new Vector2(1280, 720);
            rt.localScale = Vector3.one * (0.72f / 1280f);
            rt.position = ScreenCenter + new Vector3(0, 0, -0.001f);
            ui.AddComponent<DesktopOS>();

            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var game = new GameObject("Game");
            var story = game.AddComponent<StoryDirector>();
            story.storyJson = Json("story");
            story.filesJson = Json("files");
            story.mailsJson = Json("mails");
            story.chatsJson = Json("chats");
            var audio = game.AddComponent<AudioManager>();
            audio.overrides = new[]
            {
                new AudioManager.Override { id = "hupe", clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(PsxFolder + "/Car_Horn.ogg") }
            };
            audio.anchors = new[]
            {
                Anchor(game.transform, "door", new Vector3(1.4f, 1.2f, -3.9f)),
                Anchor(game.transform, "hallway", new Vector3(1.4f, 0.1f, -5.2f)),
                Anchor(game.transform, "stairs", new Vector3(1.7f, Half2 + 0.5f, -9f)),
                Anchor(game.transform, "window", new Vector3(-0.3f, 1.5f, 2.25f)),
                Anchor(game.transform, "desk", new Vector3(0.3f, 0.78f, 1.58f))
            };
            game.AddComponent<InputRouter>();
            game.AddComponent<HUD>();
            game.AddComponent<VhsOverlay>();
            game.AddComponent<PhoneController>();
            game.AddComponent<WorldActions>().flickerLights = Object.FindObjectsByType<FlickerLight>();

            var menuView = Group("Menue-Blick", game.transform);
            menuView.position = new Vector3(0.75f, 1.42f, -0.75f);
            menuView.LookAt(new Vector3(-0.95f, 1.02f, 1.9f));
            var save = game.AddComponent<SaveGame>();
            save.player = player.controller;
            save.seat = Object.FindFirstObjectByType<SeatController>();

            // Am Netz hängt außer den geschalteten Lampen nur der Monitor.
            game.AddComponent<PowerController>().mainsLights = new[] { GameObject.Find("Monitorlicht").GetComponent<Light>() };
            Object.FindFirstObjectByType<HideSpot>().player = player.controller;

            var menu = game.AddComponent<MenuController>();
            menu.player = player.controller;
            menu.menuView = menuView;
            menu.stage = BuildMenuStage();
            menu.typewriter = FontAsset("SpecialElite-Regular");
            menu.marker = FontAsset("PermanentMarker-Regular");

            var display = game.AddComponent<DisplaySettings>();
            display.mainCamera = player.camera;
            display.volume = Object.FindFirstObjectByType<Volume>();
        }

        static AudioManager.Anchor Anchor(Transform parent, string name, Vector3 position)
        {
            var t = Group("Audio " + name, parent);
            t.position = position;
            return new AudioManager.Anchor { name = name, transform = t };
        }
    }
}
