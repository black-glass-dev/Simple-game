using LanternsOfSaltwind.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LanternsOfSaltwind.UI
{
    public sealed class OrderDropTarget : MonoBehaviour, IDropHandler
    {
        private GameUI ui;
        private int orderIndex;

        public void Initialize(GameUI gameUI, int index)
        {
            ui = gameUI;
            orderIndex = index;
        }

        public void OnDrop(PointerEventData eventData)
        {
            BoardItemDragHandler dragged = eventData.pointerDrag == null ? null : eventData.pointerDrag.GetComponent<BoardItemDragHandler>();
            if (dragged != null && ui != null) ui.DropOnOrder(dragged.SourceCell, orderIndex);
        }
    }
}
