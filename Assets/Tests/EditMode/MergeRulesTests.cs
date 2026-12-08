using LanternsOfSaltwind.Gameplay;
using NUnit.Framework;

namespace LanternsOfSaltwind.Tests
{
    public sealed class MergeRulesTests
    {
        private GameSaveData state;

        [SetUp]
        public void SetUp()
        {
            state = new GameSaveData();
            state.items.Add(new BoardItem(1, 1));
            state.items.Add(new BoardItem(2, 1));
            state.items.Add(new BoardItem(5, 2));
        }

        [Test]
        public void MatchingItemsMergeIntoNextLevelAndClearSource()
        {
            Assert.That(MergeRules.TryMoveOrMerge(state, 1, 2), Is.True);
            Assert.That(state.items.Count, Is.EqualTo(2));
            Assert.That(MergeRules.FindItemAt(state, 1), Is.EqualTo(-1));
            Assert.That(state.items[MergeRules.FindItemAt(state, 2)].level, Is.EqualTo(2));
            Assert.That(MergeRules.IsBoardValid(state), Is.True);
        }

        [TestCase(1, 5)]
        [TestCase(2, 5)]
        [TestCase(1, 1)]
        [TestCase(-1, 2)]
        [TestCase(1, GameCatalog.CellCount)]
        public void InvalidOrMismatchedOccupiedDropsDoNotMutateBoard(int from, int to)
        {
            int count = state.items.Count;
            Assert.That(MergeRules.TryMoveOrMerge(state, from, to), Is.False);
            Assert.That(state.items.Count, Is.EqualTo(count));
            Assert.That(MergeRules.IsBoardValid(state), Is.True);
        }

        [Test]
        public void EmptyCellDropMovesItemWithoutChangingItsLevel()
        {
            Assert.That(MergeRules.TryMoveOrMerge(state, 1, 4), Is.True);
            Assert.That(MergeRules.FindItemAt(state, 1), Is.EqualTo(-1));
            Assert.That(state.items[MergeRules.FindItemAt(state, 4)].level, Is.EqualTo(1));
        }

        [Test]
        public void MaxLevelItemsCannotMergePastTheChainEnd()
        {
            state.items.Clear();
            state.items.Add(new BoardItem(0, GameCatalog.MaxItemLevel));
            state.items.Add(new BoardItem(1, GameCatalog.MaxItemLevel));
            Assert.That(MergeRules.TryMoveOrMerge(state, 0, 1), Is.False);
            Assert.That(state.items.Count, Is.EqualTo(2));
        }

        [Test]
        public void GeneratorRejectsOccupiedCellAndBoardFullHasNoEmptyCell()
        {
            Assert.That(MergeRules.TryGenerate(state, 1, 1, out _), Is.False);
            state.items.Clear();
            for (int cell = 0; cell < GameCatalog.CellCount; cell++)
                state.items.Add(new BoardItem(cell, 1));
            Assert.That(MergeRules.FirstEmptyCell(state), Is.EqualTo(-1));
            Assert.That(MergeRules.TryGenerate(state, 1, 0, out _), Is.False);
        }

        [Test]
        public void DeliverRequiresExactItemLevelAndRemovesOnlyValidItem()
        {
            Assert.That(MergeRules.TryDeliver(state, 1, 2), Is.False);
            Assert.That(MergeRules.TryDeliver(state, 1, 1), Is.True);
            Assert.That(MergeRules.FindItemAt(state, 1), Is.EqualTo(-1));
            Assert.That(MergeRules.TryDeliver(state, 1, 1), Is.False);
        }

        [Test]
        public void InvalidBoardCannotBeMutatedByMovementOrGeneration()
        {
            state.items[1].cell = state.items[0].cell;
            int count = state.items.Count;

            Assert.That(MergeRules.TryMoveOrMerge(state, 1, 2), Is.False);
            Assert.That(MergeRules.TryGenerate(state, 1, 3, out _), Is.False);
            Assert.That(state.items.Count, Is.EqualTo(count));
        }

        [Test]
        public void EveryConfiguredOrderIsReachableFromTheLevelOneGenerator()
        {
            Assert.That(GameCatalog.Orders.Length, Is.GreaterThan(0));
            foreach (OrderDefinition order in GameCatalog.Orders)
            {
                Assert.That(order, Is.Not.Null);
                Assert.That(order.ItemLevel, Is.InRange(1, GameCatalog.MaxItemLevel));
                Assert.That(order.ItemLevel, Is.LessThan(GameCatalog.ItemNames.Length));
                Assert.That(order.Coins, Is.GreaterThanOrEqualTo(0));
                Assert.That(order.Experience, Is.GreaterThanOrEqualTo(0));
            }
        }

        [Test]
        public void BoardValidationRejectsDuplicateCellsAndInvalidLevels()
        {
            state.items.Add(new BoardItem(1, 4));
            Assert.That(MergeRules.IsBoardValid(state), Is.False);
            state.items.RemoveAt(state.items.Count - 1);
            state.items[0].level = GameCatalog.MaxItemLevel + 1;
            Assert.That(MergeRules.IsBoardValid(state), Is.False);
        }
    }
}
