namespace LanternsOfSaltwind.Gameplay
{
    /// <summary>Pure deterministic board rules. Cell indices are row-major, from 0 to CellCount - 1.</summary>
    public static class MergeRules
    {
        public static int FindItemAt(GameSaveData state, int cell)
        {
            if (state == null || state.items == null) return -1;
            for (int i = 0; i < state.items.Count; i++)
                if (state.items[i] != null && state.items[i].cell == cell) return i;
            return -1;
        }

        public static bool IsCellValid(int cell)
        {
            return cell >= 0 && cell < GameCatalog.CellCount;
        }

        public static bool TryMoveOrMerge(GameSaveData state, int fromCell, int toCell)
        {
            if (!IsBoardValid(state) || !IsCellValid(fromCell) || !IsCellValid(toCell) || fromCell == toCell)
                return false;

            int fromIndex = FindItemAt(state, fromCell);
            if (fromIndex < 0) return false;

            int toIndex = FindItemAt(state, toCell);
            if (toIndex < 0)
            {
                state.items[fromIndex].cell = toCell;
                return true;
            }

            BoardItem source = state.items[fromIndex];
            BoardItem target = state.items[toIndex];
            if (source.level < 1 || source.level >= GameCatalog.MaxItemLevel || source.level != target.level)
                return false;

            target.level++;
            state.items.RemoveAt(fromIndex);
            return true;
        }

        public static bool TryGenerate(GameSaveData state, int level, int preferredCell, out int placedCell)
        {
            placedCell = -1;
            if (!IsBoardValid(state) || level < 1 || level > GameCatalog.MaxItemLevel ||
                !IsCellValid(preferredCell) || FindItemAt(state, preferredCell) >= 0)
                return false;

            state.items.Add(new BoardItem(preferredCell, level));
            placedCell = preferredCell;
            return true;
        }

        public static bool TryDeliver(GameSaveData state, int cell, int requiredLevel)
        {
            if (!IsBoardValid(state) || !IsCellValid(cell) || requiredLevel < 1 || requiredLevel > GameCatalog.MaxItemLevel)
                return false;
            int itemIndex = FindItemAt(state, cell);
            if (itemIndex < 0 || state.items[itemIndex].level != requiredLevel) return false;
            state.items.RemoveAt(itemIndex);
            return true;
        }

        public static int FirstEmptyCell(GameSaveData state)
        {
            if (state == null || state.items == null || !IsBoardValid(state)) return -1;
            for (int cell = 0; cell < GameCatalog.CellCount; cell++)
                if (FindItemAt(state, cell) < 0) return cell;
            return -1;
        }

        public static bool IsBoardValid(GameSaveData state)
        {
            if (state == null || state.items == null) return false;
            for (int i = 0; i < state.items.Count; i++)
            {
                BoardItem current = state.items[i];
                if (current == null || !IsCellValid(current.cell) || current.level < 1 || current.level > GameCatalog.MaxItemLevel)
                    return false;
                for (int j = i + 1; j < state.items.Count; j++)
                    if (state.items[j] != null && state.items[j].cell == current.cell) return false;
            }
            return true;
        }
    }
}
