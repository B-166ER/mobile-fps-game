using MFPSEditor;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MFPS.Audio
{
    [System.Serializable]
    public class bl_VirtualAudioController
    {
        [ScriptableDrawer] public bl_AudioBank audioBank;
        public int numberOfAudioInstances = 10;

        private readonly List<bl_AudioInstance> audioInstances = new();
        private bool isInit = false;
        private int currentInstance = 0;

        /// <summary>
        /// 
        /// </summary>
        public void Initialized(MonoBehaviour parent)
        {
            if (isInit || parent == null) return;

            GameObject g = new("Audio List");
            Transform root = g.transform;
            root.parent = parent.transform;
            root.localPosition = Vector3.zero;
            root.localEulerAngles = Vector3.zero;

            g = new GameObject("Audio Instance");
            g.transform.parent = root;
            bl_AudioInstance ai = g.AddComponent<bl_AudioInstance>();
            ai.Init();
            audioInstances.Add(ai);
            g.SetActive(false);
            ai.ID = 0;

            var template = g;

            int instanceCount = Mathf.Max(1, numberOfAudioInstances);
            for (int i = 1; i < instanceCount; i++)
            {
                g = GameObject.Instantiate(template) as GameObject;
                g.transform.parent = root;
                ai = g.GetComponent<bl_AudioInstance>();
                ai.ID = i;
                ai.Init();
                g.SetActive(false);
                audioInstances.Add(ai);
            }
            isInit = true;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="audioName"></param>
        /// <returns></returns>
        public bl_AudioInstance PlayClip(string audioName)
        {
            if (audioBank == null || audioBank.AudioBank == null) return null;

            int index = FindAudioIndex(audioName);
            if (index < 0) { Debug.LogWarning("Clip: " + audioName + " not found"); return null; }
            return PlayClip(index);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="audioName"></param>
        /// <returns></returns>
        public bl_AudioInstance PlayClipAtPoint(string audioName, Vector3 position)
        {
            if (audioBank == null || audioBank.AudioBank == null) return null;

            int index = FindAudioIndex(audioName);
            if (index < 0) { Debug.LogWarning("Clip: " + audioName + " not found"); return null; }
            return PlayClipAtPoint(index, position);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="clip"></param>
        /// <param name="position"></param>
        /// <param name="volume"></param>
        /// <param name="spatial"></param>
        /// <returns></returns>
        public bl_AudioInstance PlayClipAtPoint(AudioClip clip, Vector3 position, float volume = 1, float spatial = 1)
        {
            if (clip == null) return null;

            bl_AudioInstance ai = GetAudioInstance();
            if (ai == null) return null;

            ai.transform.position = position;
            ai.gameObject.SetActive(true);
            ai.SetInstance(clip, volume, false, spatial);

            return ai;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public bl_AudioInstance PlayClip(int id)
        {
            if (audioBank == null || audioBank.AudioBank == null || id < 0 || id >= audioBank.AudioBank.Count) return null;

            bl_AudioBank.AudioInfo info = audioBank.AudioBank[id];
            if (info == null || info.Clip == null) return null;

            bl_AudioInstance ai = GetAudioInstance();
            if (ai == null) return null;

            ai.gameObject.SetActive(true);
            ai.SetInstance(info);
            return ai;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public bl_AudioInstance PlayClipAtPoint(int id, Vector3 position)
        {
            if (audioBank == null || audioBank.AudioBank == null || id < 0 || id >= audioBank.AudioBank.Count) return null;

            bl_AudioBank.AudioInfo info = audioBank.AudioBank[id];
            if (info == null || info.Clip == null) return null;

            bl_AudioInstance ai = GetAudioInstance();
            if (ai == null) return null;

            ai.transform.position = position;
            ai.gameObject.SetActive(true);
            ai.SetInstance(info);
            return ai;
        }

        /// <summary>
        /// Get one of the pre-created audio instances
        /// </summary>
        /// <returns></returns>
        public bl_AudioInstance GetAudioInstance(bool nonPlaying = true)
        {
            if (!isInit || audioInstances.Count == 0) return null;

            if (currentInstance < 0 || currentInstance >= audioInstances.Count) currentInstance = 0;
            bl_AudioInstance ai = audioInstances[currentInstance];
            if (nonPlaying)
            {
                currentInstance = (currentInstance + 1) % audioInstances.Count;
                if (ai == null) { ai = CreateNewInstance(); }
                ai?.PrepareForCheckout();
                return ai;
            }
            else
            {
                if (ai.IsPlaying)
                {
                    ai = null;
                    for (int i = 0; i < audioInstances.Count; i++)
                    {
                        if (!audioInstances[i].IsPlaying) { ai = audioInstances[i]; currentInstance = i; break; }
                    }
                }
                if (ai == null) { ai = CreateNewInstance(); }
                ai?.PrepareForCheckout();
                return ai;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="audioName"></param>
        public void StopClip(string audioName)
        {
            for (int i = 0; i < audioInstances.Count; i++)
            {
                if (audioInstances[i].IsPlayingClip(audioName))
                {
                    audioInstances[i].Stop();
                    break;
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public bl_AudioBank.AudioInfo GetAudioInfo(string name)
        {
            return audioBank == null ? null : audioBank.AudioBank.Find(x => x.Name == name);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="indexID"></param>
        /// <returns></returns>
        public bl_AudioBank.AudioInfo GetAudioInfo(int indexID)
        {
            return audioBank == null || audioBank.AudioBank == null || indexID < 0 || indexID >= audioBank.AudioBank.Count ? null : audioBank.AudioBank[indexID];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public bl_AudioInstance CreateNewInstance()
        {
            if (!isInit) { return null; }

            GameObject g = GameObject.Instantiate(audioInstances[0].gameObject) as GameObject;
            g.transform.parent = audioInstances[0].transform.parent;
            bl_AudioInstance ai = g.GetComponent<bl_AudioInstance>();
            audioInstances.Add(ai);
            ai.Init();
            ai.ID = audioInstances.Count - 1;
            return ai;
        }

        /// <summary>
        /// Finds a bank entry without allocating lowercase strings or a captured predicate.
        /// </summary>
        private int FindAudioIndex(string audioName)
        {
            if (string.IsNullOrEmpty(audioName)) return -1;

            for (int i = 0; i < audioBank.AudioBank.Count; i++)
            {
                bl_AudioBank.AudioInfo info = audioBank.AudioBank[i];
                if (info != null && string.Equals(info.Name, audioName, StringComparison.OrdinalIgnoreCase)) return i;
            }

            return -1;
        }
    }
}