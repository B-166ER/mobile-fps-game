using UnityEngine;

namespace MFPS.GameModes.Demolition
{
    public class bl_DemolitionBombEffects : MonoBehaviour
    {
        [Tooltip("AudioSource to play beep sound.")]
        public AudioSource beepSource;
        [Tooltip("Light to flicker in sync with beep.")]
        public Light beepLight;
        [Tooltip("Minimum beep interval near zero.")]
        public float minBeepInterval = 0.15f;
        [Tooltip("Maximum beep interval at start.")]
        public float maxBeepInterval = 1.2f;
        [Tooltip("Light flicker duration after beep.")]
        public float lightOnDuration = 0.05f;

        private float timer;
        private float nextBeepTime;
        private float lightTimer;

        void OnEnable()
        {
            timer = bl_Demolition.Instance.DetonationTime;
            nextBeepTime = 0f;
            beepSource.loop = false;
            if (beepLight != null) beepLight.enabled = false;
        }

        void Update()
        {
            if (timer <= 0f)
            {
                beepSource.loop = true;
                if (!beepSource.isPlaying)
                {
                    beepSource.Play();
                }
                return;
            }

            timer -= Time.deltaTime;
            nextBeepTime -= Time.deltaTime;
            lightTimer -= Time.deltaTime;

            if (nextBeepTime <= 0f)
            {
                beepSource.Play();
                if (beepLight != null)
                {
                    beepLight.enabled = true;
                    lightTimer = lightOnDuration;
                }

                float t = 1f - (timer / bl_Demolition.Instance.DetonationTime);
                float interval = Mathf.Lerp(maxBeepInterval, minBeepInterval, t * t);
                nextBeepTime = Mathf.Clamp(interval, minBeepInterval, maxBeepInterval);
            }

            if (beepLight != null && lightTimer <= 0f && beepLight.enabled)
            {
                beepLight.enabled = false;
            }
        }
    }
}