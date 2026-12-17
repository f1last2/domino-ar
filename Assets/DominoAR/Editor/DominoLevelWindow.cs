using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DominoAR.EditorTools
{
    /// <summary>Éditeur de niveaux : on dessine le tracé à la souris et on teste la chaîne sans lancer le jeu.</summary>
    public class DominoLevelWindow : EditorWindow
    {
        const float TableSize = 1f; // la grille représente 1 m x 1 m

        DominoLevel m_Level;
        string m_Report;
        MessageType m_ReportType;

        [MenuItem("Domino AR/Éditeur de niveaux", priority = 0)]
        static void Open() => GetWindow<DominoLevelWindow>("Domino Level Editor").minSize = new Vector2(380f, 560f);

        void OnEnable()
        {
            Undo.undoRedoPerformed += Repaint;
            if (m_Level == null) m_Level = Selection.activeObject as DominoLevel;
            if (m_Level == null)
            {
                var guids = AssetDatabase.FindAssets("t:DominoLevel");
                if (guids.Length > 0)
                    m_Level = AssetDatabase.LoadAssetAtPath<DominoLevel>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        void OnGUI()
        {
            // Réservé en premier : l'identifiant reste le même pendant tout le dessin.
            int gridControl = GUIUtility.GetControlID(FocusType.Passive);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                m_Level = (DominoLevel)EditorGUILayout.ObjectField("Niveau", m_Level, typeof(DominoLevel), false);
                if (EditorGUI.EndChangeCheck()) m_Report = null;
                if (GUILayout.Button("Nouveau", GUILayout.Width(80f))) CreateLevel();
            }
            if (m_Level == null)
            {
                EditorGUILayout.HelpBox("Choisis un niveau ou crée-en un nouveau.", MessageType.Info);
                return;
            }

            EditorGUI.BeginChangeCheck();
            string displayName = EditorGUILayout.TextField("Nom", m_Level.displayName);
            float spacing = EditorGUILayout.Slider("Espacement (m)", m_Level.spacing, 0.025f, 0.06f);
            Color start = EditorGUILayout.ColorField("Couleur de départ", m_Level.startColor);
            Color end = EditorGUILayout.ColorField("Couleur d'arrivée", m_Level.endColor);
            if (EditorGUI.EndChangeCheck())
            {
                Record("Modifier le niveau");
                m_Level.displayName = displayName;
                m_Level.spacing = spacing;
                m_Level.startColor = start;
                m_Level.endColor = end;
            }

            var poses = m_Level.GetPoses();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Effacer")) { Record("Effacer le tracé"); m_Level.points.Clear(); }
                if (GUILayout.Button("Lisser")) Smooth();
                if (GUILayout.Button("Tester la chaîne")) Test();
            }
            // Toujours affiché, pour que la grille ne bouge pas quand le résultat change.
            if (string.IsNullOrEmpty(m_Report)) EditorGUILayout.HelpBox("Dessine un tracé, puis teste la chaîne.", MessageType.Info);
            else EditorGUILayout.HelpBox(m_Report, m_ReportType);
            EditorGUILayout.LabelField($"{poses.Count} dominos  -  dessine dans la grille (1 carreau = 10 cm)");

            Rect area = GUILayoutUtility.GetRect(100f, 10000f, 100f, 10000f);
            float size = Mathf.Min(area.width, area.height) - 8f;
            var grid = new Rect(area.center.x - size / 2f, area.y + 4f, size, size);
            HandleMouse(grid, gridControl);
            if (Event.current.type == EventType.Repaint) Draw(grid, poses);
        }

        void HandleMouse(Rect grid, int id)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && grid.Contains(e.mousePosition))
            {
                GUIUtility.hotControl = id;
                Record("Dessiner le tracé");
                // Un nouveau trait prolonge le tracé existant ; "Effacer" pour repartir de zéro.
                m_Level.points.Add(ToTable(grid, e.mousePosition));
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                Vector2 point = ToTable(grid, e.mousePosition);
                if (Vector2.Distance(point, m_Level.points[m_Level.points.Count - 1]) > 0.01f)
                {
                    m_Level.points.Add(point);
                    EditorUtility.SetDirty(m_Level);
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                AssetDatabase.SaveAssetIfDirty(m_Level);
                e.Use();
            }
        }

        void Draw(Rect grid, List<Pose> poses)
        {
            EditorGUI.DrawRect(grid, new Color(0.13f, 0.14f, 0.17f));
            for (int i = 0; i <= 10; i++)
            {
                var color = new Color(1f, 1f, 1f, i == 5 ? 0.18f : 0.06f);
                EditorGUI.DrawRect(new Rect(grid.x + grid.width * i / 10f, grid.y, 1f, grid.height), color);
                EditorGUI.DrawRect(new Rect(grid.x, grid.y + grid.height * i / 10f, grid.width, 1f), color);
            }

            for (int i = 0; i < poses.Count; i++)
            {
                Vector3 side = poses[i].rotation * Vector3.right * (Domino.Width / 2f);
                Vector3 front = poses[i].rotation * Vector3.forward * (Domino.Thickness / 2f);
                Vector3 p = poses[i].position;
                Handles.color = m_Level.GetColor(i, poses.Count);
                Handles.DrawAAConvexPolygon(
                    ToScreen(grid, p - side - front), ToScreen(grid, p + side - front),
                    ToScreen(grid, p + side + front), ToScreen(grid, p - side + front));
            }
            if (poses.Count > 0)
                GUI.Label(new Rect(ToScreen(grid, poses[0].position), new Vector2(60f, 18f)), "Départ", EditorStyles.whiteMiniLabel);
        }

        static Vector2 ToTable(Rect grid, Vector2 mouse)
        {
            return new Vector2(
                Mathf.Clamp01((mouse.x - grid.x) / grid.width) - 0.5f,
                0.5f - Mathf.Clamp01((mouse.y - grid.y) / grid.height)) * TableSize;
        }

        static Vector3 ToScreen(Rect grid, Vector3 p)
        {
            return new Vector3(grid.center.x + p.x / TableSize * grid.width, grid.center.y - p.z / TableSize * grid.height);
        }

        /// <summary>Algorithme de Chaikin : chaque angle est remplacé par deux points plus doux.</summary>
        void Smooth()
        {
            var old = m_Level.points;
            if (old.Count < 3) return;
            Record("Lisser le tracé");
            var smooth = new List<Vector2> { old[0] };
            for (int i = 0; i < old.Count - 1; i++)
            {
                smooth.Add(Vector2.Lerp(old[i], old[i + 1], 0.25f));
                smooth.Add(Vector2.Lerp(old[i], old[i + 1], 0.75f));
            }
            smooth.Add(old[old.Count - 1]);
            // On garde un point par centimètre environ pour ne pas grossir à chaque clic.
            var path = new List<Vector3>();
            foreach (var p in smooth) path.Add(new Vector3(p.x, 0f, p.y));
            m_Level.points = DominoPath.Resample(path, 0.01f).ConvertAll(p => new Vector2(p.position.x, p.position.z));
        }

        void Test()
        {
            var result = DominoValidator.Validate(m_Level);
            m_Report = result.IsPerfect ? $"Niveau réussi : {result}" : $"La chaîne s'arrête : {result}";
            m_ReportType = result.IsPerfect ? MessageType.Info : MessageType.Warning;
        }

        void Record(string action)
        {
            Undo.RecordObject(m_Level, action);
            EditorUtility.SetDirty(m_Level);
            m_Report = null;
        }

        void CreateLevel()
        {
            string path = EditorUtility.SaveFilePanelInProject("Nouveau niveau", "Niveau", "asset", "", DominoProjectBuilder.LevelFolder);
            if (string.IsNullOrEmpty(path)) return;
            m_Level = CreateInstance<DominoLevel>();
            m_Level.displayName = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(m_Level, path);
            m_Report = null;
        }
    }
}
