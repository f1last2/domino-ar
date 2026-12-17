using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DominoAR.EditorTools
{
    /// <summary>Simule un niveau dans une scène temporaire pour vérifier que la chaîne va jusqu'au bout.</summary>
    public static class DominoValidator
    {
        public struct Result
        {
            public int Count, Fallen;
            public float Duration;
            public bool IsPerfect => Count > 0 && Fallen == Count;
            public override string ToString() => $"{Fallen}/{Count} dominos tombés en {Duration:0.0} s";
        }

        /// <summary>Pousse le premier domino et simule jusqu'à 1,5 s sans nouvelle chute.</summary>
        public static Result Validate(DominoLevel level)
        {
            var result = new Result();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DominoProjectBuilder.PrefabPath);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var table = new GameObject("Table", typeof(BoxCollider));
                EditorSceneManager.MoveGameObjectToScene(table, scene);
                var box = table.GetComponent<BoxCollider>();
                box.size = new Vector3(6f, 0.1f, 6f);
                box.center = new Vector3(0f, -0.05f, 0f);

                var poses = level.GetPoses();
                var dominoes = new Domino[poses.Count];
                for (int i = 0; i < poses.Count; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    dominoes[i] = go.GetComponent<Domino>();
                    dominoes[i].Setup(poses[i], Color.white);
                    dominoes[i].Fell += _ => result.Fallen++;
                }
                result.Count = dominoes.Length;
                if (result.Count == 0) return result;

                foreach (var domino in dominoes) domino.EnablePhysics();
                dominoes[0].Push();

                const float step = 0.01f;
                var physics = scene.GetPhysicsScene();
                float lastFall = 0f;
                for (float time = 0f; time - lastFall < 1.5f; time += step)
                {
                    physics.Simulate(step);
                    int before = result.Fallen;
                    foreach (var domino in dominoes) domino.CheckFall();
                    if (result.Fallen > before) lastFall = time;
                }
                result.Duration = lastFall;
                return result;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
