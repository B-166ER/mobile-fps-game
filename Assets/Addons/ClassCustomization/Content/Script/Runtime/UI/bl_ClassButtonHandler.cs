using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MFPS.Addon.ClassCustomization
{
    public class bl_ClassButtonHandler : MonoBehaviour
    {
        public bl_ClassCustomize m_ScriptTarget;
        public PlayerClass m_PlayerClass = PlayerClass.Assault;
        public TextMeshProUGUI classNameText;
        public Image backgroundImg;
        private Color defaultBgColor, defaultTextColor;
        private bool fetchedDefaultColors = false;
        /// <summary>
        /// 
        /// </summary>
        private void Start()
        {
            if (classNameText != null)
            {
                classNameText.text = m_PlayerClass.DisplayName().ToUpper();
            }
        }

        public void SendNewClass()
        {
            m_ScriptTarget.ChangeClass(m_PlayerClass);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="selected"></param>
        public void SetSelected(bool selected)
        {
            if (!fetchedDefaultColors)
            {
                if (backgroundImg != null) defaultBgColor = backgroundImg.color;
                if (classNameText != null) defaultTextColor = classNameText.color;
                fetchedDefaultColors = true;
            }

            if (backgroundImg != null)
            {
                backgroundImg.color = selected ? defaultBgColor.InvertColor() : defaultBgColor;
            }
            if (classNameText != null)
            {
                classNameText.color = selected ? defaultTextColor.InvertColor() : defaultTextColor;
            }
        }
    }
}