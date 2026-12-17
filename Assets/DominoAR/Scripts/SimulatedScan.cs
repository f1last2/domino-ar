#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.XR.Simulation;

namespace DominoAR
{
    /// <summary>
    /// Éditeur seulement : balaie la pièce pendant les premières secondes, comme le ferait un joueur,
    /// car XR Simulation ne détecte les surfaces que lorsque la caméra bouge.
    /// </summary>
    class SimulatedScan : MonoBehaviour
    {
        const float Duration = 6f;

        Transform m_Device;
        Quaternion m_StartRotation;
        float m_Time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindFirstObjectByType<DominoGame>() != null) new GameObject("Balayage simulé", typeof(SimulatedScan));
        }

        void Update()
        {
            if (m_Device == null)
            {
                var device = FindFirstObjectByType<SimulationCameraPoseProvider>();
                if (device == null || Time.timeSinceLevelLoad < 0.5f) return;
                m_Device = device.transform;
                m_StartRotation = m_Device.rotation;
            }

            m_Time += Time.deltaTime;
            float strength = 1f - Mathf.Clamp01(m_Time - Duration + 1f); // retour au calme la dernière seconde
            float yaw = 18f * Mathf.Sin(m_Time * 4f) * strength;
            float pitch = 9f * Mathf.Sin(m_Time * 2.7f) * strength;
            m_Device.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * m_StartRotation * Quaternion.AngleAxis(pitch, Vector3.right);
            if (m_Time >= Duration) Destroy(gameObject);
        }
    }
}
#endif
