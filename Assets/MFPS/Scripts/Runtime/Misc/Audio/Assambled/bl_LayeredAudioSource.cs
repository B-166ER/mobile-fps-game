using System;
using UnityEngine;

namespace MFPS.Audio
{
    /// <summary>
    /// Play an audio clip using multiple audio sources to avoid overlapping.
    /// </summary>
    public class bl_LayeredAudioSource : MonoBehaviour
    {
        [Tooltip("If true, the script will create a new audio source if all the current audio sources are playing a sound.")]
        [LovattoToogle] public bool increaseLayersOnDemand = true;
        [Range(0, 1)] public float volume = 1;
        [SerializeField] private AudioSource[] m_AudioSources;

        private int m_CurrentSourceIndex = 0;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="clip"></param>
        /// <param name="volume"></param>
        /// <param name="pitch"></param>
        /// <param name="spatialBlend"></param>
        public void Play(AudioClip clip, float volume = 1, float pitch = 1, float spatialBlend = -1)
        {
            if (clip == null) return;

            int sourceCount = m_AudioSources == null ? 0 : m_AudioSources.Length;
            if (sourceCount == 0)
            {
                m_AudioSources = new AudioSource[1];
                m_AudioSources[0] = gameObject.AddComponent<AudioSource>();
                sourceCount = 1;
                m_CurrentSourceIndex = 0;
            }
            else if (m_CurrentSourceIndex < 0 || m_CurrentSourceIndex >= sourceCount)
            {
                m_CurrentSourceIndex = 0;
            }

            if (increaseLayersOnDemand)
            {
                int availableIndex = -1;
                for (int i = 0; i < sourceCount; i++)
                {
                    int index = (m_CurrentSourceIndex + i) % sourceCount;
                    AudioSource candidate = m_AudioSources[index];
                    if (candidate == null)
                    {
                        m_AudioSources[index] = gameObject.AddComponent<AudioSource>();
                        availableIndex = index;
                        break;
                    }

                    if (!candidate.isPlaying)
                    {
                        availableIndex = index;
                        break;
                    }
                }

                if (availableIndex < 0)
                {
                    Array.Resize(ref m_AudioSources, sourceCount + 1);
                    availableIndex = sourceCount;
                    m_AudioSources[availableIndex] = gameObject.AddComponent<AudioSource>();
                    sourceCount++;
                }

                m_CurrentSourceIndex = availableIndex;
            }
            else if (m_AudioSources[m_CurrentSourceIndex] == null)
            {
                m_AudioSources[m_CurrentSourceIndex] = gameObject.AddComponent<AudioSource>();
            }

            AudioSource source = m_AudioSources[m_CurrentSourceIndex];
            source.clip = clip;
            source.volume = this.volume * volume;
            source.pitch = pitch;
            if (spatialBlend >= 0) source.spatialBlend = spatialBlend;
            source.Play();

            m_CurrentSourceIndex = (m_CurrentSourceIndex + 1) % sourceCount;
        }
    }
}