using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Baut die Wohnung samt Licht, Post-Processing und allen Systemen neu.
    /// Achtung: überschreibt Assets/_Project/Scenes/Wohnung.unity (Handarbeit an der Szene geht verloren).
    /// Raum und Möbel: Props, Licht und Außenwelt: World, Spieler und Systeme: Systems, Archivfotos: PhotoStudio.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const string Root = "Assets/_Project";
        const string ScenePath = Root + "/Scenes/Wohnung.unity";
        const string MaterialDir = Root + "/Art/Materials";

        [MenuItem("Nachtschicht/Szene neu bauen")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        [MenuItem("Nachtschicht/Story-Daten prüfen")]
        static void Validate()
        {
            T Load<T>(string name) => JsonUtility.FromJson<T>(
                AssetDatabase.LoadAssetAtPath<TextAsset>($"{Root}/Data/Story/{name}.json").text);
            var problems = StoryValidator.Check(Load<StoryFile>("story"), Load<FileSystemData>("files"),
                Load<MailFile>("mails"), Load<ChatFile>("chats"));
            if (problems.Count == 0) Debug.Log("[Story] Daten sind in Ordnung.");
            else foreach (var p in problems) Debug.LogWarning("[Story] " + p);
        }

        public static void Build()
        {
            EnsureFolder(MaterialDir);
            EnsureFolder(Root + "/Art/Generated");
            MeshFactory.Reset();
            AssetLibrary.Reset();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMaterials();
            PrepareCharacters();
            BuildShell();
            BuildFrontDoor();
            BuildDesk();
            BuildFurniture();
            BuildHallwayProps();
            BuildLights();
            BuildWindow();
            BuildOutside();
            BuildStairwell();
            BuildStairMan();
            BuildAtmosphere();
            var player = BuildPlayer();
            BuildSystems(player);
            BuildZones(player.controller.transform);
            BuildScares(player.controller);
            BuildCameras(player.controller);
            BuildStream(player.controller);
            BuildPhotos();
            BuildJourney(player.controller);
            BuildTower(player.controller);
            BuildShip(player.controller);
            BuildKino(player.controller);
            BuildItemIcons();
            BuildHeldItem(player.controller.gameObject, player.camera);

            PlayerSettings.runInBackground = true;
            PlayerSettings.allowHDRDisplaySupport = true; // HDR schaltet der Spieler selbst ein
            PlayerSettings.useHDRDisplay = false;
            PlayerSettings.productName = "Nightshift Archive 4";
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath && !s.path.EndsWith("SampleScene.unity")))
                .ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Nachtschicht] Wohnung gebaut: " + ScenePath);
        }

        // ================= Materialien =================

        static Material wall, ceiling, floor, wood, rug, wool, denim, curtainCloth, trim, dark, black, metal, chrome,
            paper, cardboard, mugRed, coffee, led, leather;

        static void CreateMaterials()
        {
            wall = AssetLibrary.Surface("Wand", "painted_plaster_wall", 2.2f, "#97a3a0", 0.55f, 0.8f);
            ceiling = AssetLibrary.Surface("Decke", "white_plaster_02", 2f, "#bfbcb6", 0.4f, 0.6f);
            floor = AssetLibrary.Surface("Boden", "wooden_floor_02", 2.4f, "#c4ad9a", 0.95f);
            wood = AssetLibrary.Surface("Holz", "walnut_veneer", 1.3f, "#b09484", 0.85f, 0.5f);
            rug = AssetLibrary.Surface("Teppich", "dirty_carpet", 0.9f, "#8a5550", 0.1f, 1.4f);
            wool = AssetLibrary.Surface("Wolle", "wool_boucle", 0.45f, "#64789a", 0.2f, 1.2f);
            denim = AssetLibrary.Surface("Stoff", "denim_fabric_03", 0.5f, "#6b7488", 0.2f);
            curtainCloth = AssetLibrary.Surface("Vorhang", "denim_fabric_03", 0.55f, "#54706c", 0.15f);

            trim = Mat("Lack", "#b9b4a8", 0.45f);
            dark = Mat("Kunststoff", "#202228", 0.45f);
            black = Mat("Schwarz", "#0c0d10", 0.6f);
            metal = Mat("Metall", "#7d8088", 0.55f, metallic: 0.85f);
            chrome = Mat("Chrom", "#c8cad0", 0.85f, metallic: 1f);
            paper = Mat("Papier", "#cfc5ad");
            cardboard = Mat("Karton", "#8a6c4a", 0.05f);
            mugRed = Mat("Tasse", "#8e3430", 0.7f);
            coffee = Mat("Kaffee", "#24140b", 0.85f);
            leather = Mat("Leder", "#2b211c", 0.35f);
            led = Mat("LED", "#3f8cff", emission: new Color(0.4f, 1.2f, 3f));
        }

        static Material Mat(string name, string hex, float smoothness = 0.08f, Color? emission = null,
            bool unlit = false, bool transparent = false, float metallic = 0)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", UIFactory.Hex(hex));
            if (!unlit)
            {
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; // sonst schaltet URP das Leuchten ab
            }
            if (transparent)
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ================= Grundformen =================

        static TextAsset Json(string name) => AssetDatabase.LoadAssetAtPath<TextAsset>($"{Root}/Data/Story/{name}.json");

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            if (parent != null) t.SetParent(parent, true);
            return t;
        }

        static GameObject Shape(string name, Transform parent, Vector3 position, Mesh mesh, Material material,
            Quaternion? rotation = null)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Quader mit abgerundeten Kanten.</summary>
        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material,
            bool collider = true, float radius = 0.006f)
        {
            var go = Shape(name, parent, center, MeshFactory.RoundedBox(size, radius), material);
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>Stehender Zylinder mit leicht gebrochenen Kanten.</summary>
        static GameObject Rod(string name, Transform parent, Vector3 bottom, float radius, float height, Material material,
            int segments = 24)
        {
            float b = Mathf.Min(radius, height) * 0.12f;
            var mesh = MeshFactory.Lathe($"rod{radius:F4}_{height:F4}_{segments}", new[]
            {
                new Vector2(0, 0), new Vector2(radius - b, 0), new Vector2(radius, b), new Vector2(radius, height - b),
                new Vector2(radius - b, height), new Vector2(0, height)
            }, segments);
            return Shape(name, parent, bottom, mesh, material);
        }

        static GameObject Cable(Transform parent, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float radius = 0.004f) =>
            Shape("Kabel", parent, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(a, b, c, d), radius), black);

        static GameObject Quad(string name, Transform parent, Vector3 center, Vector2 size, Material material,
            Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>
        /// Stellt ein Poly-Haven-Modell mit der Unterkante auf "floorPoint". Vorne ist bei Drehung 0 die +Z-Seite.
        /// </summary>
        static GameObject Model(string id, Transform parent, Vector3 floorPoint, float yaw, float scale = 1f)
        {
            var go = AssetLibrary.Model(id);
            go.transform.localScale *= scale;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation;
            var bounds = BoundsOf(go);
            go.transform.position += floorPoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            go.transform.SetParent(parent, true);
            return go;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        /// <summary>Achsparalleler Kollisionsquader um ein Objekt.</summary>
        static BoxCollider Solid(Transform parent, GameObject target)
        {
            var bounds = BoundsOf(target);
            var go = new GameObject("Kollision");
            go.transform.SetParent(parent, true);
            go.transform.position = bounds.center;
            var box = go.AddComponent<BoxCollider>();
            box.size = bounds.size;
            return box;
        }

        static void Inspect(Transform target, string id, string prompt, params string[] thoughts)
        {
            var i = target.gameObject.AddComponent<Inspectable>();
            i.id = id;
            i.prompt = prompt;
            i.thoughts = thoughts;
        }
    }
}
