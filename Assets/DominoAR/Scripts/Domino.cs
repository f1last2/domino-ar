using System;
using UnityEngine;

namespace DominoAR
{
    /// <summary>Un domino : immobile tant que la partie n'est pas lancée, puis géré par la physique.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class Domino : MonoBehaviour
    {
        /// <summary>Dimensions d'un domino, en mètres.</summary>
        public const float Width = 0.04f, Height = 0.08f, Thickness = 0.012f;
        /// <summary>Inclinaison, en degrés, à partir de laquelle un domino compte comme tombé.</summary>
        const float FallenAngle = 25f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        Rigidbody m_Body;
        Pose m_StartPose;
        Vector3 m_PushDirection;

        /// <summary>Vrai dès que le domino est tombé, jusqu'à ce qu'on le relève.</summary>
        public bool HasFallen { get; private set; }
        /// <summary>Déclenché une seule fois, au moment de la chute.</summary>
        public event Action<Domino> Fell;

        /// <summary>Prépare un domino qui vient d'être créé.</summary>
        /// <param name="pose">Position de la base du domino et direction de la chute.</param>
        public void Setup(Pose pose, Color color)
        {
            m_Body = GetComponent<Rigidbody>();
            // Réglages pour des objets de quelques centimètres (les valeurs par défaut visent le mètre).
            GetComponent<BoxCollider>().contactOffset = 0.001f;
            m_Body.solverIterations = 12;
            m_Body.solverVelocityIterations = 4;
            m_Body.sleepThreshold = 0.0005f;

            SetPose(pose);
            SetColor(color);
        }

        /// <summary>Change la place de départ du domino et le met debout.</summary>
        public void SetPose(Pose pose)
        {
            m_StartPose = new Pose(pose.position + Vector3.up * (Height / 2f), pose.rotation);
            m_PushDirection = pose.rotation * Vector3.forward;
            StandUp();
        }

        /// <summary>Change la couleur de ce domino sans créer de nouveau matériau.</summary>
        public void SetColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            GetComponent<Renderer>().SetPropertyBlock(block);
        }

        /// <summary>Remet le domino debout à sa place de départ.</summary>
        public void StandUp()
        {
            if (!m_Body.isKinematic)
            {
                m_Body.linearVelocity = Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
            }
            m_Body.isKinematic = true;
            // Sans ceci, l'interpolation ramènerait le domino à son ancienne position.
            m_Body.interpolation = RigidbodyInterpolation.None;
            transform.SetPositionAndRotation(m_StartPose.position, m_StartPose.rotation);
            m_Body.position = m_StartPose.position;
            m_Body.rotation = m_StartPose.rotation;
            HasFallen = false;
        }

        /// <summary>Laisse la physique bouger le domino (au lancement).</summary>
        public void EnablePhysics()
        {
            m_Body.interpolation = RigidbodyInterpolation.Interpolate;
            m_Body.isKinematic = false;
        }

        /// <summary>Donne un petit coup en haut du domino, vers l'avant ou vers l'arrière.</summary>
        public void Push(bool backwards = false)
        {
            Vector3 direction = backwards ? -m_PushDirection : m_PushDirection;
            Vector3 top = transform.position + Vector3.up * (Height * 0.45f);
            m_Body.AddForceAtPosition(direction * (m_Body.mass * 0.35f), top, ForceMode.Impulse);
        }

        /// <summary>Signale la chute une seule fois, dès que le domino est assez penché.</summary>
        public void CheckFall()
        {
            if (HasFallen || Vector3.Angle(transform.up, Vector3.up) < FallenAngle) return;
            HasFallen = true;
            Fell?.Invoke(this);
        }

        void FixedUpdate()
        {
            if (!m_Body.isKinematic) CheckFall();
        }
    }
}
