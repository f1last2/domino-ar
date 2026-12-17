using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace DominoAR
{
    /// <summary>
    /// Relie le doigt (ou la souris), la table (réelle ou virtuelle) et le plateau.
    /// Glisser sur la table = tracer une ligne. Toucher un domino = le pousser.
    /// </summary>
    public class DominoGame : MonoBehaviour
    {
        /// <summary>Rayon de la table virtuelle du mode 3D, en mètres.</summary>
        public const float TableRadius = 0.7f;
        const float SameHeight = 0.05f;
        const float CancelTime = 0.3f; // délai pendant lequel un 2e doigt annule le tracé

        [SerializeField] DominoBoard m_Board;
        [SerializeField] ARRaycastManager m_Raycaster;
        [SerializeField] ARPlaneManager m_Planes;
        [SerializeField] Camera m_Camera;
        [SerializeField] DominoLevel[] m_Levels;
        [SerializeField] Text m_Message;
        [SerializeField] Text m_Score;
        [SerializeField, Range(0.025f, 0.06f)] float m_Spacing = 0.035f;

        static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();
        static readonly List<RaycastResult> s_UIHits = new List<RaycastResult>();

        bool m_Dragging, m_HasMoved;
        Vector2 m_PressPosition;
        Domino m_PressedDomino, m_LastDomino;
        Vector3 m_LastPoint;
        int m_NextLevel;
        bool m_IsAR;
        float m_PressTime;
        int m_StrokeCount;

        void OnEnable()
        {
            m_Board.Changed += RefreshScore;
            m_Board.Finished += ShowResult;
            m_Planes.trackablesChanged.AddListener(OnPlanesChanged);
        }

        void OnDisable()
        {
            m_Board.Changed -= RefreshScore;
            m_Board.Finished -= ShowResult;
            m_Planes.trackablesChanged.RemoveListener(OnPlanesChanged);
        }

        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep; // l'écran reste allumé pendant qu'on vise la table
            RefreshScore();
        }

        /// <summary>Change de mode : on repart d'une table vide.</summary>
        public void SetAR(bool enable)
        {
            m_IsAR = enable;
            m_Dragging = false;
            m_Board.Clear();
            ShowPlanes(true);
            if (!enable) m_Message.text = "Trace une ligne avec ton doigt\nDeux doigts pour tourner et zoomer";
            else if (m_Planes.trackables.count > 0) m_Message.text = "Trace une ligne avec ton doigt";
            else m_Message.text = "Bouge doucement le téléphone pour trouver une table";
        }

        /// <summary>Affiche un message en haut de l'écran.</summary>
        public void ShowMessage(string text) => m_Message.text = text;

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            if (OrbitCamera.TwoFingers)
            {
                CancelStroke();
                return;
            }
            Vector2 position = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame && !IsOverUI(position)) BeginPress(position);
            else if (m_Dragging && pointer.press.isPressed) Drag(position);
            if (m_Dragging && pointer.press.wasReleasedThisFrame) EndPress();
        }

        /// <summary>Le doigt se pose : on retient le point et le domino touchés.</summary>
        void BeginPress(Vector2 position)
        {
            m_Dragging = true;
            m_HasMoved = false;
            m_PressPosition = position;
            m_PressTime = Time.time;
            m_StrokeCount = 0;
            m_LastDomino = null;
            m_PressedDomino = FindDomino(position);
            if (!TryGetTablePoint(position, out m_LastPoint)) m_Dragging = m_PressedDomino != null;
        }

        /// <summary>Le doigt glisse : on prolonge la ligne de dominos.</summary>
        void Drag(Vector2 position)
        {
            if (!m_HasMoved && (position - m_PressPosition).magnitude < Screen.dpi * 0.06f) return;
            m_HasMoved = true;

            if (m_Board.HasLaunched)
            {
                m_Message.text = "Appuie sur « Relever » avant de modifier";
                return;
            }
            if (!TryGetTablePoint(position, out var point)) return;

            // On pose autant de dominos que nécessaire pour rattraper le doigt.
            Vector3 offset = point - m_LastPoint;
            offset.y = 0f;
            while (offset.magnitude >= m_Spacing)
            {
                var rotation = Quaternion.LookRotation(offset);
                if (m_LastDomino == null) Place(new Pose(m_LastPoint, rotation));
                m_LastPoint += offset.normalized * m_Spacing;
                Place(new Pose(m_LastPoint, rotation));
                offset = point - m_LastPoint;
                offset.y = 0f;
            }
        }

        /// <summary>Un deuxième doigt arrive : c'était un geste de caméra, pas un tracé.</summary>
        void CancelStroke()
        {
            if (!m_Dragging) return;
            m_Dragging = false;
            if (Time.time - m_PressTime < CancelTime) m_Board.RemoveLast(m_StrokeCount);
        }

        /// <summary>Le doigt se lève sans avoir glissé : on pousse ou on pose un domino.</summary>
        void EndPress()
        {
            m_Dragging = false;
            if (m_HasMoved) return;

            if (m_PressedDomino != null) Launch(m_PressedDomino);
            else if (!m_Board.HasLaunched)
            {
                // Simple toucher : un seul domino, orienté dans le sens du regard.
                Vector3 forward = Vector3.ProjectOnPlane(m_Camera.transform.forward, Vector3.up);
                Place(new Pose(m_LastPoint, Quaternion.LookRotation(forward)));
            }
        }

        void Place(Pose pose)
        {
            if (m_Board.Count == 0) m_Board.PlaceTable(pose.position);
            if (!m_Board.IsFree(pose.position, m_Spacing * 0.6f)) return;
            var color = Color.HSVToRGB(Mathf.Repeat(m_Board.Count * 0.012f, 1f), 0.75f, 1f);
            m_LastDomino = m_Board.Add(pose, color);
            m_StrokeCount++;
            m_Message.text = "Touche un domino pour le pousser";
        }

        // ---------- Boutons ----------

        /// <summary>Pousse le premier domino.</summary>
        public void OnLaunchButton()
        {
            if (m_Board.Count == 0) m_Message.text = "Trace d'abord une ligne avec ton doigt";
            else if (!m_Board.HasLaunched) Launch(null);
        }

        /// <summary>Remet les dominos debout pour rejouer.</summary>
        public void OnStandUpButton()
        {
            m_Board.StandUpAll();
            ShowPlanes(true);
            m_Message.text = "Prêt !";
        }

        /// <summary>Vide la table.</summary>
        public void OnClearButton()
        {
            m_Board.Clear();
            ShowPlanes(true);
            m_Message.text = "Trace une ligne avec ton doigt";
        }

        /// <summary>Pose le niveau suivant au centre de l'écran.</summary>
        public void OnLevelButton()
        {
            if (m_Levels.Length == 0) return;
            m_Board.Clear();
            var center = Vector3.zero; // en 3D : le milieu de la table virtuelle
            if (m_IsAR && !TryGetTablePoint(new Vector2(Screen.width, Screen.height) / 2f, out center))
            {
                m_Message.text = "Vise une table avec le centre de l'écran";
                return;
            }

            var level = m_Levels[m_NextLevel];
            m_NextLevel = (m_NextLevel + 1) % m_Levels.Length;
            Vector3 forward = Vector3.ProjectOnPlane(m_Camera.transform.forward, Vector3.up);
            var facing = Quaternion.LookRotation(forward);

            m_Board.PlaceTable(center);
            var poses = level.GetPoses();
            for (int i = 0; i < poses.Count; i++)
            {
                var pose = new Pose(center + facing * poses[i].position, facing * poses[i].rotation);
                m_Board.Add(pose, level.GetColor(i, poses.Count));
            }
            m_Message.text = level.displayName;
        }

        void Launch(Domino first)
        {
            ShowPlanes(false);
            m_Message.text = "";
            m_Board.Launch(first);
        }

        // ---------- AR et outils ----------

        /// <summary>Trouve le point de la table visé à l'écran : surface détectée en RA, table virtuelle en 3D.</summary>
        bool TryGetTablePoint(Vector2 screenPosition, out Vector3 point)
        {
            point = default;
            if (!m_IsAR)
            {
                var ray = m_Camera.ScreenPointToRay(screenPosition);
                if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return false;
                point = ray.GetPoint(distance);
                return point.magnitude < TableRadius - 0.04f;
            }
            if (!m_Raycaster.Raycast(screenPosition, s_Hits, TrackableType.PlaneWithinPolygon)) return false;
            foreach (var hit in s_Hits)
            {
                if (hit.pose.up.y < 0.9f) continue; // surface non horizontale
                point = hit.pose.position;
                if (m_Board.Count == 0) return true;
                // Une fois la partie commencée, tout reste sur la même table.
                if (Mathf.Abs(point.y - m_Board.TableHeight) > SameHeight) continue;
                point.y = m_Board.TableHeight;
                return true;
            }
            return false;
        }

        /// <summary>Renvoie le domino touché, ou null.</summary>
        Domino FindDomino(Vector2 screenPosition)
        {
            var ray = m_Camera.ScreenPointToRay(screenPosition);
            return Physics.SphereCast(ray, 0.01f, out var hit, 10f) ? hit.collider.GetComponent<Domino>() : null;
        }

        /// <summary>Évite de poser un domino en appuyant sur un bouton.</summary>
        static bool IsOverUI(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = position };
            EventSystem.current.RaycastAll(data, s_UIHits);
            return s_UIHits.Count > 0;
        }

        void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> changes)
        {
            foreach (var plane in changes.added)
            {
                // Les plans bougent sans cesse : la physique utilise notre table fixe, pas leurs colliders.
                foreach (var planeCollider in plane.GetComponentsInChildren<Collider>()) planeCollider.enabled = false;
                if (m_Board.Count == 0) m_Message.text = "Trace une ligne avec ton doigt";
                if (m_Board.HasLaunched) plane.gameObject.SetActive(false);
            }
        }

        void ShowPlanes(bool visible)
        {
            foreach (var plane in m_Planes.trackables) plane.gameObject.SetActive(visible && m_IsAR);
        }

        void RefreshScore() => m_Score.text = $"{m_Board.FallenCount} / {m_Board.Count}";

        void ShowResult(bool perfect)
        {
            m_Message.text = perfect
                ? "Parfait, tout est tombé !"
                : $"Il reste {m_Board.Count - m_Board.FallenCount} dominos debout";
        }
    }
}
