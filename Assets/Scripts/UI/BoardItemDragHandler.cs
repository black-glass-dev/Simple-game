using UnityEngine;
using UnityEngine.EventSystems;
using LanternsOfSaltwind.Gameplay;

namespace LanternsOfSaltwind.UI
{
    public sealed class BoardItemDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private GameUI ui;
        private int cell;
        private int level;
        private GameObject ghost;
        private CanvasGroup canvasGroup;
        public int SourceCell { get { return cell; } }

        public void Initialize(GameUI gameUI, int sourceCell, int itemLevel)
        {
            ui = gameUI;
            cell = sourceCell;
            level = itemLevel;
            canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (ui == null) return;
            canvasGroup.alpha = 0.38f;
            canvasGroup.blocksRaycasts = false;
            ui.BeginDrag(cell, level, eventData, out ghost);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (ui != null) ui.MoveGhost(ghost, eventData);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (ui != null && eventData.button == PointerEventData.InputButton.Left)
                ui.TapBoardItem(cell);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (ghost != null) Destroy(ghost);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
            }
        }
    }
}
