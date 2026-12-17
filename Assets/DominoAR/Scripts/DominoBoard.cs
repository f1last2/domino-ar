using System;
using System.Collections.Generic;
using UnityEngine;

namespace DominoAR
{
    /// <summary>Gère tous les dominos posés : création, lancement, remise debout, score et sons.</summary>
    public class DominoBoard : MonoBehaviour
    {
        const float QuietTime = 1.5f; // temps sans nouvelle chute avant d'annoncer le résultat

        [SerializeField] Domino m_Prefab;
        [SerializeField] Transform m_Table; // sol invisible qui reçoit la physique et les ombres

        readonly List<Domino> m_Dominoes = new List<Domino>();
        AudioSource m_Audio;
        AudioClip m_Click;
        float m_LastEventTime, m_LastClickTime;

        /// <summary>Nombre de dominos posés.</summary>
        public int Count => m_Dominoes.Count;
        /// <summary>Nombre de dominos tombés depuis le lancement.</summary>
        public int FallenCount { get; private set; }
        /// <summary>Vrai pendant la chute ; redevient faux quand plus rien ne tombe.</summary>
        public bool IsRunning { get; private set; }
        /// <summary>Hauteur de la table de jeu.</summary>
        public float TableHeight => m_Table.position.y;

        /// <summary>Déclenché quand le nombre de dominos ou le score change.</summary>
        public event Action Changed;
        /// <summary>Déclenché à la fin de la chute ; vrai si tous les dominos sont tombés.</summary>
        public event Action<bool> Finished;

        void Awake()
        {
            Time.fixedDeltaTime = 0.01f; // petits objets = pas de simulation plus court
            m_Audio = gameObject.AddComponent<AudioSource>();
            m_Click = CreateClick();
            m_Table.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsRunning || Time.time - m_LastEventTime < QuietTime) return;
            IsRunning = false;
            Finished?.Invoke(FallenCount == Count);
        }

        /// <summary>Vrai du lancement jusqu'à « Relever » ou « Effacer ».</summary>
        public bool HasLaunched { get; private set; }

        /// <summary>Pose la table invisible, qui soutient les dominos.</summary>
        public void PlaceTable(Vector3 position)
        {
            m_Table.position = position;
            m_Table.gameObject.SetActive(true);
        }

        /// <summary>Ajoute un domino debout.</summary>
        public Domino Add(Pose pose, Color color)
        {
            var domino = Instantiate(m_Prefab, transform);
            domino.Setup(pose, color);
            domino.Fell += OnFell;
            m_Dominoes.Add(domino);
            Changed?.Invoke();
            return domino;
        }

        /// <summary>Retire les derniers dominos posés (geste annulé).</summary>
        public void RemoveLast(int count)
        {
            for (; count > 0 && m_Dominoes.Count > 0; count--)
            {
                var domino = m_Dominoes[m_Dominoes.Count - 1];
                m_Dominoes.RemoveAt(m_Dominoes.Count - 1);
                Destroy(domino.gameObject);
            }
            Changed?.Invoke();
        }

        /// <summary>En 3D, la table virtuelle reçoit déjà les ombres.</summary>
        public void ShowShadowPlane(bool visible)
        {
            foreach (var shadow in m_Table.GetComponentsInChildren<Renderer>(true)) shadow.enabled = visible;
        }

        /// <summary>Évite d'empiler deux dominos quand le tracé se croise.</summary>
        public bool IsFree(Vector3 position, float radius)
        {
            foreach (var domino in m_Dominoes)
            {
                Vector3 offset = domino.transform.position - position;
                offset.y = 0f;
                if (offset.sqrMagnitude < radius * radius) return false;
            }
            return true;
        }

        /// <summary>Active la physique et pousse un domino (le premier posé par défaut).</summary>
        public void Launch(Domino first = null)
        {
            if (Count == 0) return;
            if (first == null) first = m_Dominoes[0];
            if (!HasLaunched)
                foreach (var domino in m_Dominoes) domino.EnablePhysics();

            HasLaunched = IsRunning = true;
            m_LastEventTime = Time.time;
            // Le tout dernier domino n'a personne devant lui : on le pousse dans l'autre sens.
            first.Push(backwards: Count > 1 && first == m_Dominoes[Count - 1]);
            Changed?.Invoke();
        }

        /// <summary>Remet tous les dominos debout et le score à zéro.</summary>
        public void StandUpAll()
        {
            foreach (var domino in m_Dominoes) domino.StandUp();
            FallenCount = 0;
            HasLaunched = IsRunning = false;
            Changed?.Invoke();
        }

        /// <summary>Supprime tous les dominos et retire la table.</summary>
        public void Clear()
        {
            foreach (var domino in m_Dominoes) Destroy(domino.gameObject);
            m_Dominoes.Clear();
            m_Table.gameObject.SetActive(false);
            StandUpAll();
        }

        void OnFell(Domino domino)
        {
            FallenCount++;
            m_LastEventTime = Time.time;
            if (Time.time - m_LastClickTime > 0.02f)
            {
                m_LastClickTime = Time.time;
                // Le son monte au fil de la chaîne.
                m_Audio.pitch = Mathf.Lerp(0.9f, 1.5f, (float)FallenCount / Count);
                m_Audio.PlayOneShot(m_Click, 0.6f);
            }
            Changed?.Invoke();
        }

        /// <summary>Petit "clac" fabriqué par le code : aucun fichier audio à importer.</summary>
        static AudioClip CreateClick()
        {
            const int rate = 44100, length = rate / 20;
            var samples = new float[length];
            var random = new System.Random(1);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                samples[i] = (0.6f * Mathf.Sin(2 * Mathf.PI * 1800f * t) + 0.4f * noise) * Mathf.Exp(-t * 120f);
            }
            var clip = AudioClip.Create("Clac", length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
