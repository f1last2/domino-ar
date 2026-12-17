using System.Collections.Generic;
using UnityEngine;

namespace DominoAR
{
    /// <summary>Un niveau : un tracé (en mètres, vu de dessus) que l'on remplit de dominos.</summary>
    [CreateAssetMenu(menuName = "Domino AR/Niveau", fileName = "Niveau")]
    public class DominoLevel : ScriptableObject
    {
        /// <summary>Nom affiché dans le jeu.</summary>
        public string displayName = "Nouveau niveau";
        /// <summary>Distance entre deux dominos, en mètres.</summary>
        [Range(0.025f, 0.06f)] public float spacing = 0.035f;
        /// <summary>Couleur du premier domino ; les suivants vont peu à peu vers endColor.</summary>
        public Color startColor = new Color(1f, 0.35f, 0.25f);
        /// <summary>Couleur du dernier domino.</summary>
        public Color endColor = new Color(0.2f, 0.55f, 1f);
        /// <summary>Points du tracé, en mètres, autour du centre de la table.</summary>
        public List<Vector2> points = new List<Vector2>();

        /// <summary>Positions et rotations des dominos, autour de l'origine.</summary>
        public List<Pose> GetPoses()
        {
            var path = new List<Vector3>(points.Count);
            foreach (var p in points) path.Add(new Vector3(p.x, 0f, p.y));
            return DominoPath.Resample(path, spacing);
        }

        /// <summary>Couleur du domino numéro index sur un total de count.</summary>
        public Color GetColor(int index, int count)
        {
            return Color.Lerp(startColor, endColor, count <= 1 ? 0f : index / (count - 1f));
        }
    }
}
