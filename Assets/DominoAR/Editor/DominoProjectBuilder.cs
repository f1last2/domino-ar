using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace DominoAR.EditorTools
{
    /// <summary>Construit en un clic la scène, le prefab et les niveaux de départ.</summary>
    public static class DominoProjectBuilder
    {
        const string Root = "Assets/DominoAR";
        public const string LevelFolder = Root + "/Levels";
        public const string PrefabPath = Root + "/Prefabs/Domino.prefab";
        const string ScenePath = Root + "/Scenes/DominoAR.unity";
        const string PlanePrefabPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Prefabs/AR Feathered Plane.prefab";
        const string FontPath = "Assets/MobileARTemplateAssets/UI/Fonts/Inter-Regular.ttf";

        /// <summary>Crée le prefab, les niveaux manquants, la scène et la pièce de test.</summary>
        [MenuItem("Domino AR/Construire la scène", priority = 20)]
        public static void Build()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Domino AR", "La scène DominoAR existe déjà. La reconstruire ?", "Reconstruire", "Annuler"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (var folder in new[] { "Prefabs", "Scenes", "Levels", "Materials" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();

            CreateDominoPrefab();
            CreateLevels();
            CreateScene();
            DominoTestRoom.Create();
            CheckLevels();
        }

        /// <summary>Simule tous les niveaux et affiche le résultat dans la console.</summary>
        [MenuItem("Domino AR/Vérifier tous les niveaux", priority = 21)]
        public static void CheckLevels()
        {
            var report = new StringBuilder("Domino AR, vérification des niveaux\n");
            foreach (var guid in AssetDatabase.FindAssets("t:DominoLevel"))
            {
                var level = AssetDatabase.LoadAssetAtPath<DominoLevel>(AssetDatabase.GUIDToAssetPath(guid));
                var result = DominoValidator.Validate(level);
                report.AppendLine($"{(result.IsPerfect ? "OK   " : "ECHEC")} {level.displayName} : {result}");
            }
            Debug.Log(report);
            File.WriteAllText("Logs/DominoAR-niveaux.txt", report.ToString());
        }

        // ---------- Prefab ----------

        static Material CreateMaterial(string name, string shader)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void CreateDominoPrefab()
        {
            var material = CreateMaterial("Domino", "Universal Render Pipeline/Lit");
            material.SetFloat("_Smoothness", 0.6f);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Domino";
            go.transform.localScale = new Vector3(Domino.Width, Domino.Height, Domino.Thickness);
            go.GetComponent<Renderer>().sharedMaterial = material;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.isKinematic = true;
            go.AddComponent<Domino>();

            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ---------- Niveaux ----------

        static void CreateLevels()
        {
            CreateLevel("01_Vague", "La vague", new Color(0.1f, 0.85f, 0.75f), new Color(0.3f, 0.35f, 1f),
                t => new Vector2(Mathf.Lerp(-0.35f, 0.35f, t), 0.12f * Mathf.Sin(t * 4f * Mathf.PI)));
            CreateLevel("02_Spirale", "La spirale", new Color(1f, 0.8f, 0.1f), new Color(1f, 0.2f, 0.45f), t =>
            {
                float angle = t * 5.5f * Mathf.PI, radius = Mathf.Lerp(0.38f, 0.07f, t);
                return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            });
            // Le coeur reste ouvert en haut et sa pointe est arrondie, sinon les dominos se bloquent.
            CreateLevel("03_Coeur", "Le coeur", new Color(1f, 0.25f, 0.35f), new Color(1f, 0.6f, 0.8f), t =>
            {
                float a = Mathf.Lerp(0.6f, 2f * Mathf.PI - 0.6f, t);
                float x = 16f * Mathf.Pow(Mathf.Sin(a), 3f);
                float y = 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a);
                return new Vector2(x, Mathf.Max(y, -14f)) * 0.02f;
            });
        }

        static void CreateLevel(string file, string displayName, Color start, Color end, Func<float, Vector2> curve)
        {
            string path = $"{LevelFolder}/{file}.asset";
            if (File.Exists(path)) return; // on garde les modifications faites dans l'éditeur
            var level = ScriptableObject.CreateInstance<DominoLevel>();
            level.displayName = displayName;
            level.startColor = start;
            level.endColor = end;
            for (int i = 0; i <= 200; i++) level.points.Add(curve(i / 200f));
            AssetDatabase.CreateAsset(level, path);
        }

        // ---------- Scène ----------

        static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ouvrir une scène décharge les assets inutilisés : on les charge donc après, jamais avant.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<Domino>();
            var levels = AssetDatabase.FindAssets("t:DominoLevel", new[] { LevelFolder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<DominoLevel>).ToArray();

            var sun = new GameObject("Lumière").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);

            // La partie RA est éteinte dans la scène : DominoMode l'allume si le téléphone est compatible.
            var session = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            session.SetActive(false);
            var origin = CreateOrigin(out var camera);
            var planes = origin.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            planes.planePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlanePrefabPath);
            var raycaster = origin.AddComponent<ARRaycastManager>();

            var table = new GameObject("Table invisible", typeof(BoxCollider));
            var box = table.GetComponent<BoxCollider>();
            box.size = new Vector3(6f, 0.1f, 6f);
            box.center = new Vector3(0f, -0.05f, 0f);
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "Ombres";
            UnityEngine.Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(table.transform, false);
            shadow.transform.localPosition = Vector3.up * 0.001f;
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.one * 6f;
            shadow.GetComponent<Renderer>().sharedMaterial = CreateMaterial("Ombres", "URP Shadow Receiver");

            var board = new GameObject("Plateau").AddComponent<DominoBoard>();
            SetFields(board, ("m_Prefab", prefab), ("m_Table", table.transform));

            var game = new GameObject("Jeu").AddComponent<DominoGame>();
            var mode = new GameObject("Mode RA ou 3D").AddComponent<DominoMode>();
            CreateUI(game, mode, out var message, out var score, out var modeLabel);
            SetFields(game, ("m_Board", board), ("m_Raycaster", raycaster), ("m_Planes", planes),
                ("m_Camera", camera), ("m_Message", message), ("m_Score", score));
            SetList(game, "m_Levels", levels);

            var orbit = camera.gameObject.AddComponent<OrbitCamera>();
            var arComponents = new Behaviour[]
            {
                camera.GetComponent<ARCameraManager>(), camera.GetComponent<ARCameraBackground>(),
                camera.GetComponent<TrackedPoseDriver>(), planes, raycaster,
            };
            foreach (var component in arComponents) component.enabled = false;
            SetFields(mode, ("m_Game", game), ("m_Board", board), ("m_Session", session), ("m_Room", CreateRoom()),
                ("m_Orbit", orbit), ("m_Camera", camera), ("m_ButtonLabel", modeLabel));
            SetList(mode, "m_ARComponents", arComponents);

            EditorSceneManager.SaveScene(scene, ScenePath);

            // La scène du projet passe en premier ; les scènes d'exemple restent dans la liste, désactivées.
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)
                .Select(s => new EditorBuildSettingsScene(s.path, false)));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }

        // ---------- Pièce du mode 3D ----------

        static GameObject CreateRoom()
        {
            var room = new GameObject("Pièce 3D");
            // Simple Lit : mat, sans reflets, et plus léger pour les petits téléphones.
            var wood = CreateMatteMaterial("Table3D", Color.white);
            wood.SetTexture("_BaseMap", CreateWoodTexture());
            var dark = CreateMatteMaterial("Pied3D", new Color(0.12f, 0.10f, 0.10f));
            var floor = CreateMatteMaterial("Sol3D", new Color(0.20f, 0.27f, 0.36f));

            const float size = DominoGame.TableRadius * 2f;
            var table = AddShape(room, "Table", PrimitiveType.Cylinder, wood, Vector3.zero, new Vector3(size, 0.04f, size));
            table.GetComponent<MeshFilter>().sharedMesh = CreateDiscMesh();
            AddShape(room, "Pied", PrimitiveType.Cylinder, dark, new Vector3(0f, -0.4f, 0f), new Vector3(0.12f, 0.36f, 0.12f));
            AddShape(room, "Socle", PrimitiveType.Cylinder, dark, new Vector3(0f, -0.75f, 0f), new Vector3(0.6f, 0.02f, 0.6f));
            var ground = AddShape(room, "Sol", PrimitiveType.Plane, floor, new Vector3(0f, -0.77f, 0f), Vector3.one * 2f);
            ground.GetComponent<Renderer>().receiveShadows = false; // trop loin pour des ombres propres
            return room;
        }

        static GameObject AddShape(GameObject parent, string name, PrimitiveType type, Material material, Vector3 position, Vector3 scale)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>()); // décor seulement
            shape.transform.SetParent(parent.transform, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        static Material CreateMatteMaterial(string name, Color color)
        {
            var material = CreateMaterial(name, "Universal Render Pipeline/Simple Lit");
            material.shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            material.SetColor("_BaseColor", color);
            material.SetColor("_SpecColor", Color.black);
            material.SetFloat("_SpecularHighlights", 0f);
            material.DisableKeyword("_SPECGLOSSMAP");
            material.DisableKeyword("_SPECULAR_COLOR");
            return material;
        }

        /// <summary>Disque bien rond (le cylindre d'Unity n'a que 20 côtés). Dessus à y = 0, diamètre 1, épaisseur 1.</summary>
        static Mesh CreateDiscMesh()
        {
            const string path = Root + "/Materials/Disque3D.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;

            const int sides = 96;
            var vertices = new List<Vector3> { Vector3.zero };
            var normals = new List<Vector3> { Vector3.up };
            var uvs = new List<Vector2> { Vector2.one * 0.5f };
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                var outward = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                var rim = outward * 0.5f;
                // Dessus, puis haut et bas du bord.
                vertices.AddRange(new[] { rim, rim, rim + Vector3.down });
                normals.AddRange(new[] { Vector3.up, outward, outward });
                var uv = new Vector2(rim.x + 0.5f, rim.z + 0.5f);
                uvs.AddRange(new[] { uv, uv, uv });
                if (i == sides) break;
                int v = 1 + i * 3;
                triangles.AddRange(new[] { 0, v, v + 3 });
                triangles.AddRange(new[] { v + 1, v + 2, v + 4, v + 4, v + 2, v + 5 });
            }
            mesh = new Mesh { name = "Disque3D" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Texture de bois calculée : des planches et des veines, sans image à importer.</summary>
        static Texture2D CreateWoodTexture()
        {
            const string path = Root + "/Materials/Bois3D.png";
            const int size = 512, planks = 6;
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
                var light = new Color(0.72f, 0.50f, 0.31f);
                var dark = new Color(0.50f, 0.31f, 0.18f);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float plank = (float)x / size * planks;
                    int index = (int)plank;
                    float edge = Mathf.Min(plank - index, 1f - (plank - index));
                    float grain = Mathf.PerlinNoise(x * 0.11f + index * 37f, y * 0.006f + index * 11f);
                    float tone = Mathf.PerlinNoise(index * 5.3f, 0.5f) * 0.4f;
                    var color = Color.Lerp(light, dark, grain * 0.6f + tone);
                    texture.SetPixel(x, y, edge < 0.015f ? color * 0.6f : color);
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static GameObject CreateOrigin(out Camera camera)
        {
            var origin = new GameObject("XR Origin").AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(origin.transform, false);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(ARCameraManager), typeof(ARCameraBackground), typeof(TrackedPoseDriver));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(offset.transform, false);
            camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Color;
            camera.backgroundColor = new Color(0.13f, 0.17f, 0.24f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 20f;
            origin.CameraFloorOffsetObject = offset;
            origin.Camera = camera;

            // La caméra virtuelle suit les mouvements du téléphone.
            var position = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            var driver = cameraObject.GetComponent<TrackedPoseDriver>();
            driver.positionInput = new InputActionProperty(position);
            driver.rotationInput = new InputActionProperty(rotation);
            return origin.gameObject;
        }

        static void SetFields(UnityEngine.Object target, params (string name, UnityEngine.Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in fields) serialized.FindProperty(name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetList(UnityEngine.Object target, string name, UnityEngine.Object[] values)
        {
            var serialized = new SerializedObject(target);
            var list = serialized.FindProperty(name);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Interface ----------

        static void CreateUI(DominoGame game, DominoMode mode, out Text message, out Text score, out Text modeLabel)
        {
            var canvas = new GameObject("Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var banner = new GameObject("Bandeau", typeof(Image)).GetComponent<Image>();
            banner.transform.SetParent(canvas.transform, false);
            banner.color = new Color(0.05f, 0.07f, 0.12f, 0.6f);
            banner.raycastTarget = false;
            banner.rectTransform.anchorMin = new Vector2(0f, 1f);
            banner.rectTransform.anchorMax = Vector2.one;
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.sizeDelta = new Vector2(0f, 350f);

            score = CreateText(canvas.transform, "Score", 96, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(700f, 130f));
            message = CreateText(canvas.transform, "Message", 44, new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(920f, 130f));

            CreateButton(canvas.transform, "Niveau", 0, new Color(0.2f, 0.24f, 0.35f), game.OnLevelButton);
            CreateButton(canvas.transform, "Lancer", 1, new Color(0.9f, 0.25f, 0.2f), game.OnLaunchButton);
            CreateButton(canvas.transform, "Relever", 2, new Color(0.2f, 0.24f, 0.35f), game.OnStandUpButton);
            CreateButton(canvas.transform, "Effacer", 3, new Color(0.2f, 0.24f, 0.35f), game.OnClearButton);

            modeLabel = CreateButton(canvas.transform, "RA", 0, new Color(0.1f, 0.5f, 0.55f), mode.OnModeButton);
            var corner = (RectTransform)modeLabel.transform.parent;
            corner.name = "Bouton mode";
            corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one;
            corner.anchoredPosition = new Vector2(-30f, -120f);
            corner.sizeDelta = new Vector2(150f, 100f);
        }

        static Text CreateText(Transform parent, string name, int size, Vector2 anchor, Vector2 position, Vector2 dimensions)
        {
            var text = new GameObject(name, typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -3f);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = dimensions;
            return text;
        }

        static Text CreateButton(Transform parent, string label, int column, Color color, UnityEngine.Events.UnityAction action)
        {
            var image = new GameObject("Bouton " + label, typeof(Image), typeof(Button)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.3f;
            image.color = color;
            // Chaque bouton occupe une part de la largeur : rien ne touche les bords, quel que soit l'écran.
            const float margin = 0.03f, width = (1f - 2f * margin) / 4f;
            image.rectTransform.anchorMin = new Vector2(margin + column * width, 0f);
            image.rectTransform.anchorMax = new Vector2(margin + (column + 1) * width, 0f);
            image.rectTransform.anchoredPosition = new Vector2(0f, 190f);
            image.rectTransform.sizeDelta = new Vector2(-16f, 130f);
            UnityEventTools.AddPersistentListener(image.GetComponent<Button>().onClick, action);
            var text = CreateText(image.transform, label, 42, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(235f, 130f));
            text.text = label;
            return text;
        }
    }
}
