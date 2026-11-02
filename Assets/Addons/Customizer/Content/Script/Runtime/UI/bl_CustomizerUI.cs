using UnityEngine;
using UnityEngine.UI;

namespace MFPS.Addon.Customizer
{
    public class bl_CustomizerUI : MonoBehaviour
    {
        [SerializeField] private Button[] topButtons = null;
        [SerializeField] private GameObject[] sidePanels = null;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="index"></param>
        public void OnSelectedTopButton(int index)
        {
            for (int i = 0; i < topButtons.Length; i++)
            {
                topButtons[i].interactable = i != index;
            }
        }

        public void SetActiveSidePanels(bool active)
        {
            for (int i = 0; i < sidePanels.Length; i++)
            {
                sidePanels[i].SetActive(active);
            }
        }

        private static bl_CustomizerUI _instance;
        public static bl_CustomizerUI Instance
        {
            get
            {
                if (_instance == null) { _instance = FindAnyObjectByType<bl_CustomizerUI>(); }
                return _instance;
            }
        }
    }
}