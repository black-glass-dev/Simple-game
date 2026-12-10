using LanternsOfSaltwind.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LanternsOfSaltwind.UI
{
    public sealed class BoardCellDropTarget : MonoBehaviour, IDropHandler, IPointerClickHandler
    {
        private GameUI ui;
        private int cell;

        public void Initialize(GameUI gameUI, int boardCell)
        {
            ui = gameUI;
            cell = boardCell;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (ui != null && eventData.button == PointerEventData.InputButton.Left)
                ui.TapEmptyCell(cell);
        }

        public void OnDrop(PointerEventData eventData)
        {
            BoardItemDragHandler dragged = eventData.pointerDrag == null ? null : eventData.pointerDrag.GetComponent<BoardItemDragHandler>();
            if (dragged != null && ui != null) ui.DropOnCell(dragged.SourceCell, cell);
        }
    }
}
