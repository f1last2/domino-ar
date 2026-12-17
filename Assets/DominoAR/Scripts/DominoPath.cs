using System.Collections.Generic;
using UnityEngine;

namespace DominoAR
{
    /// <summary>Transforme un tracé quelconque en dominos régulièrement espacés.</summary>
    public static class DominoPath
    {
        /// <summary>Pose un domino tous les « spacing » mètres le long du tracé.</summary>
        /// <param name="path">Points du tracé, dans l'ordre.</param>
        /// <param name="spacing">Distance entre deux dominos, en mètres.</param>
        /// <returns>La position de la base et la direction de chaque domino.</returns>
        public static List<Pose> Resample(IReadOnlyList<Vector3> path, float spacing)
        {
            var poses = new List<Pose>();
            if (path == null || path.Count == 0 || spacing <= 0f) return poses;

            // 1. On avance le long du tracé et on pose un point tous les "spacing" mètres.
            var positions = new List<Vector3> { path[0] };
            float remaining = spacing;
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 from = path[i - 1];
                float length = Vector3.Distance(from, path[i]);
                while (length >= remaining)
                {
                    from = Vector3.MoveTowards(from, path[i], remaining);
                    positions.Add(from);
                    length -= remaining;
                    remaining = spacing;
                }
                remaining -= length;
            }

            // 2. Chaque domino regarde dans la direction moyenne de ses deux voisins.
            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 direction = positions[Mathf.Min(i + 1, positions.Count - 1)] - positions[Mathf.Max(i - 1, 0)];
                direction.y = 0f;
                var rotation = direction.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(direction) : Quaternion.identity;
                poses.Add(new Pose(positions[i], rotation));
            }
            return poses;
        }
    }
}
