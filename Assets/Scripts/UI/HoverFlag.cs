using UnityEngine;
using UnityEngine.EventSystems;

namespace MonsterAttackTD
{
    /// <summary>Remembers whether the mouse is over this UI element (used for upgrade previews).</summary>
    public class HoverFlag : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool IsHovered { get; private set; }
        public void OnPointerEnter(PointerEventData eventData) => IsHovered = true;
        public void OnPointerExit(PointerEventData eventData) => IsHovered = false;
        void OnDisable() => IsHovered = false;
    }
}
