using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace DominoAR
{
    /// <summary>
    /// Choisit entre la réalité augmentée et le mode 3D (table virtuelle).
    /// Le jeu démarre toujours en 3D, puis passe en RA si le téléphone est prêt.
    /// </summary>
    public class DominoMode : MonoBehaviour
    {
        [SerializeField] DominoGame m_Game;
        [SerializeField] DominoBoard m_Board;
        [SerializeField] GameObject m_Session;
        [SerializeField] Behaviour[] m_ARComponents;
        [SerializeField] GameObject m_Room;
        [SerializeField] OrbitCamera m_Orbit;
        [SerializeField] Camera m_Camera;
        [SerializeField] Text m_ButtonLabel;

        bool m_IsAR, m_Busy;

        IEnumerator Start()
        {
            SetAR(false);
            m_Busy = true;
            yield return ARSession.CheckAvailability();
            m_Busy = false;
            // Si le joueur a déjà commencé, on ne l'interrompt pas.
            if (ARSession.state >= ARSessionState.Ready && m_Board.Count == 0) SetAR(true);
        }

        /// <summary>Bouton RA / 3D.</summary>
        public void OnModeButton()
        {
            if (!m_Busy) StartCoroutine(Switch());
        }

        IEnumerator Switch()
        {
            if (m_IsAR)
            {
                SetAR(false);
                yield break;
            }

            m_Busy = true;
            // Propose d'installer le composant RA de Google, seulement si le joueur l'a demandé.
            if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
            m_Busy = false;

            if (ARSession.state >= ARSessionState.Ready) SetAR(true);
            else m_Game.ShowMessage("RA indisponible sur ce téléphone, continue en 3D");
        }

        /// <summary>Allume un mode et éteint l'autre.</summary>
        void SetAR(bool enable)
        {
            m_IsAR = enable;
            m_Room.SetActive(!enable);
            m_Orbit.enabled = !enable;
            foreach (var component in m_ARComponents) component.enabled = enable;
            m_Session.SetActive(enable);
            if (!enable)
            {
                // La RA impose la projection de la vraie caméra : on remet celle d'Unity.
                m_Camera.ResetProjectionMatrix();
                m_Camera.fieldOfView = 60f;
            }
#if UNITY_EDITOR
            // Dans l'éditeur, la pièce de test d'XR Simulation (couche 30) ne doit pas apparaître en 3D.
            m_Camera.cullingMask &= ~(1 << 30);
#endif
            m_ButtonLabel.text = enable ? "3D" : "RA";
            m_Board.ShowShadowPlane(enable);
            m_Game.SetAR(enable);
        }
    }
}
