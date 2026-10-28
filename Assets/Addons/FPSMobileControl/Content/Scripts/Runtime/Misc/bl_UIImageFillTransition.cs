using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MFPS.Mobile
{
    public class bl_UIImageFillTransition : MonoBehaviour
    {
        [Tooltip("The UI Image component whose fill amount will be animated.")]
        [SerializeField] private Image targetImage;
        private Coroutine fillRoutine;

        /// <summary>
        /// Starts a transition to fill the UI Image from 0 to 1 over the given duration.
        /// </summary>
        /// <param name="duration">The duration of the transition in seconds.</param>
        public void StartFillTransition(float duration)
        {
            if (targetImage == null)
            {
                Debug.LogWarning("Target Image is not assigned.");
                return;
            }
            SetActive(true);
            if (fillRoutine != null) StopCoroutine(fillRoutine);
            fillRoutine = StartCoroutine(FillImageCoroutine(duration));
        }

        private IEnumerator FillImageCoroutine(float duration)
        {
            float elapsed = 0f;
            targetImage.fillAmount = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                targetImage.fillAmount = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            targetImage.fillAmount = 1f; // Ensure it's fully filled at the end.
            yield return new WaitForSeconds(0.2f);
            SetActive(false);
            fillRoutine = null;
        }

        public void SetActive(bool active)
        {
            targetImage.gameObject.SetActive(active);
        }
    }
}
