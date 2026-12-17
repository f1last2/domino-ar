using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DominoAR.EditorTools
{
    /// <summary>Crée une pièce virtuelle avec une table, utilisée par XR Simulation pour tester sans téléphone.</summary>
    public static class DominoTestRoom
    {
        const string Folder = "Assets/DominoAR/TestRoom";
        const string PrefabPath = Folder + "/PieceDeTest.prefab";
        const string EnvironmentType = "UnityEngine.XR.Simulation.SimulationEnvironment";

        [MenuItem("Domino AR/Créer la pièce de test", priority = 22)]
        public static void Create()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var root = new GameObject("PieceDeTest");
            var floor = GetMaterial("Sol", new Color(0.62f, 0.60f, 0.57f));
            var wall = GetMaterial("Mur", new Color(0.80f, 0.82f, 0.80f));
            var wood = GetMaterial("Bois", new Color(0.50f, 0.33f, 0.20f));
            var accent = GetMaterial("Accent", new Color(0.15f, 0.38f, 0.42f));

            Box(root, "Sol", floor, new Vector3(0f, -0.05f, 0.5f), new Vector3(5f, 0.1f, 5f));
            Box(root, "Mur du fond", wall, new Vector3(0f, 1.25f, 2.5f), new Vector3(5f, 2.5f, 0.1f));
            Box(root, "Mur de gauche", wall, new Vector3(-2.5f, 1.25f, 0.5f), new Vector3(0.1f, 2.5f, 5f));
            Box(root, "Mur de droite", wall, new Vector3(2.5f, 1.25f, 0.5f), new Vector3(0.1f, 2.5f, 5f));
            Box(root, "Plateau de table", wood, new Vector3(0f, 0.73f, 0.1f), new Vector3(1.8f, 0.04f, 1.2f));
            foreach (float x in new[] { -0.82f, 0.82f })
                foreach (float z in new[] { -0.42f, 0.62f })
                    Box(root, "Pied", wood, new Vector3(x, 0.355f, z), new Vector3(0.06f, 0.71f, 0.06f));
            Box(root, "Livre", accent, new Vector3(0.72f, 0.77f, 0.55f), new Vector3(0.2f, 0.04f, 0.14f));

            var light = new GameObject("Lumière de la pièce").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Ce composant d'Unity est interne : on le retrouve par son nom.
            var type = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.FullName == EnvironmentType);
            if (type == null)
            {
                Object.DestroyImmediate(root);
                Debug.LogError("XR Simulation est introuvable : vérifie le paquet AR Foundation.");
                return;
            }
            var environment = new SerializedObject(root.AddComponent(type));
            environment.FindProperty("m_CameraStartingPose.position").vector3Value = new Vector3(0f, 1.5f, -0.65f);
            environment.FindProperty("m_CameraStartingPose.rotation").quaternionValue = Quaternion.Euler(47f, 0f, 0f);
            environment.FindProperty("m_CameraMovementBounds").boundsValue = new Bounds(new Vector3(0f, 1.2f, 0.5f), new Vector3(4.6f, 2.2f, 4.6f));
            environment.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            SetSimulationProperty("XRSimulationPreferences", "m_EnvironmentPrefab", p => p.objectReferenceValue = prefab);
            SetSimulationProperty("XRSimulationRuntimeSettings", "m_EnvironmentScanParams.m_RaysPerCast", p => p.intValue = 80);
            AssetDatabase.SaveAssets();
        }

        static void SetSimulationProperty(string type, string property, System.Action<SerializedProperty> change)
        {
            bool found = false;
            foreach (var guid in AssetDatabase.FindAssets("t:" + type, new[] { "Assets" }))
            {
                var settings = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
                var target = settings.FindProperty(property);
                if (target == null) continue;
                change(target);
                settings.ApplyModifiedPropertiesWithoutUndo();
                found = true;
            }
            if (!found) Debug.LogWarning($"Réglage {type}.{property} introuvable, valeur par défaut conservée.");
        }

        static Material GetMaterial(string name, Color color)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void Box(GameObject root, string name, Material material, Vector3 position, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(root.transform, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
