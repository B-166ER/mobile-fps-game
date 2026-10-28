using UnityEngine;
using UnityEngine.EventSystems;

namespace MFPS.Mobile
{
    public class bl_TouchBloquer : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            if (!bl_MobileUtility.ActiveIgnoreTouches.Contains(eventData.pointerId))
            {
                bl_MobileUtility.ActiveIgnoreTouches.Add(eventData.pointerId);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (bl_MobileUtility.ActiveIgnoreTouches.Contains(eventData.pointerId))
            {
                bl_MobileUtility.ActiveIgnoreTouches.Remove(eventData.pointerId);
            }
        }
    }
}
