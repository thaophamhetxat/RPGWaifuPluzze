using UnityEngine;
using UnityEngine.EventSystems;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Rotates the MainHall hero root around its Y axis on horizontal pointer/touch drag.
    /// Placed on a fullscreen transparent UI zone below Header and NavBar so buttons take priority.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainHallHeroRotate : MonoBehaviour, IDragHandler
    {
        [SerializeField] private Transform heroRoot;
        [SerializeField] private float degreesPerPixel = 0.3f;

        public Transform HeroRoot => heroRoot;
        public float DegreesPerPixel => degreesPerPixel;

        public void OnDrag(PointerEventData eventData)
        {
            if (heroRoot == null || eventData == null)
            {
                return;
            }

            float yawDelta = -eventData.delta.x * degreesPerPixel;
            heroRoot.Rotate(0f, yawDelta, 0f, Space.Self);
        }
    }
}
