using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace DominoAR
{
    /// <summary>
    /// Caméra du mode 3D : tourne autour de la table.
    /// Deux doigts = tourner et zoomer. À la souris : clic droit et molette.
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        const float MinDistance = 0.5f, MaxDistance = 2.6f, MinPitch = 20f, MaxPitch = 88f;

        float m_Yaw, m_Pitch, m_Distance;
        bool m_WasPinching;
        Vector2 m_LastCenter;
        float m_LastGap;

        /// <summary>Vrai quand au moins deux doigts touchent l'écran.</summary>
        public static bool TwoFingers => FindFingers(out _, out _);

        void OnEnable()
        {
            m_Yaw = 0f;
            m_Pitch = 52f;
            m_Distance = 1.9f;
            Apply();
        }

        void Update()
        {
            if (FindFingers(out var first, out var second))
            {
                Vector2 a = first.position.ReadValue(), b = second.position.ReadValue();
                Vector2 center = (a + b) / 2f;
                float gap = Mathf.Max(Vector2.Distance(a, b), 1f);
                if (m_WasPinching)
                {
                    Rotate((center - m_LastCenter) * (180f / Screen.width));
                    Zoom(m_LastGap / gap);
                }
                m_WasPinching = true;
                m_LastCenter = center;
                m_LastGap = gap;
            }
            else m_WasPinching = false;

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed) Rotate(mouse.delta.ReadValue() * 0.25f);
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f) Zoom(scroll > 0f ? 0.9f : 1.1f);
            }
            Apply();
        }

        void Rotate(Vector2 degrees)
        {
            m_Yaw += degrees.x;
            m_Pitch = Mathf.Clamp(m_Pitch - degrees.y, MinPitch, MaxPitch);
        }

        void Zoom(float factor) => m_Distance = Mathf.Clamp(m_Distance * factor, MinDistance, MaxDistance);

        void Apply()
        {
            var rotation = Quaternion.Euler(m_Pitch, m_Yaw, 0f);
            transform.SetPositionAndRotation(rotation * Vector3.back * m_Distance, rotation);
        }

        static bool FindFingers(out TouchControl first, out TouchControl second)
        {
            first = second = null;
            if (Touchscreen.current == null) return false;
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.isPressed) continue;
                if (first == null) first = touch;
                else
                {
                    second = touch;
                    return true;
                }
            }
            return false;
        }
    }
}
