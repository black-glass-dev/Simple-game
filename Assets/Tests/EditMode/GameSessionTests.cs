using LanternsOfSaltwind.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace LanternsOfSaltwind.Tests
{
    public sealed class GameSessionTests
    {
        private const string SaveKey = "saltwind.local-save.v1";

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(SaveKey);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(SaveKey);
        }

        [Test]
        public void MissingLocalSaveStartsWithAPlayableTutorialBoard()
        {
            GameSaveData data = SaveService.Load();

            Assert.That(MergeRules.IsBoardValid(data), Is.True);
            Assert.That(data.items.Count, Is.EqualTo(2));
            Assert.That(data.tutorialMergeDone, Is.False);
            Assert.That(data.storyPending, Is.True);
        }

        [Test]
        public void CompletingAValidOrderAwardsCoinsExperienceAndRemovesTheItem()
        {
            GameSaveData seed = new GameSaveData();
            seed.items.Add(new BoardItem(3, 2));
            SaveService.Save(seed);
            GameSession session = new GameSession();

            session.Deliver(3, 0);

            Assert.That(session.Data.completedOrders[0], Is.True);
            Assert.That(session.Data.coins, Is.EqualTo(GameCatalog.Orders[0].Coins));
            Assert.That(session.Data.experience, Is.EqualTo(GameCatalog.Orders[0].Experience));
            Assert.That(MergeRules.FindItemAt(session.Data, 3), Is.EqualTo(-1));
        }

        [Test]
        public void WrongOrderItemDoesNotConsumeOrReward()
        {
            GameSaveData seed = new GameSaveData();
            seed.items.Add(new BoardItem(3, 1));
            SaveService.Save(seed);
            GameSession session = new GameSession();

            session.Deliver(3, 0);

            Assert.That(session.Data.completedOrders[0], Is.False);
            Assert.That(session.Data.coins, Is.Zero);
            Assert.That(MergeRules.FindItemAt(session.Data, 3), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void OutOfRangeSavedCellFallsBackToFreshBoard()
        {
            PlayerPrefs.SetString(SaveKey, "{\"saveVersion\":1,\"items\":[{\"cell\":99,\"level\":1}]}");

            GameSaveData data = SaveService.Load();

            Assert.That(MergeRules.IsBoardValid(data), Is.True);
            Assert.That(data.items.Count, Is.EqualTo(2));
            Assert.That(MergeRules.FindItemAt(data, 6), Is.GreaterThanOrEqualTo(0));
            Assert.That(MergeRules.FindItemAt(data, 7), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void FullBoardRecoveryClearsTheLowestLevelItemAndPersistsSpace()
        {
            GameSaveData seed = new GameSaveData();
            for (int cell = 0; cell < GameCatalog.CellCount; cell++)
                seed.items.Add(new BoardItem(cell, cell == 0 ? 1 : 2));
            SaveService.Save(seed);
            GameSession session = new GameSession();

            session.ClearOneSmallItem();

            Assert.That(session.Data.items.Count, Is.EqualTo(GameCatalog.CellCount - 1));
            Assert.That(MergeRules.FirstEmptyCell(session.Data), Is.EqualTo(0));
            Assert.That(session.Data.items[0].level, Is.EqualTo(2));
            Assert.That(MergeRules.IsBoardValid(session.Data), Is.True);
        }

        [Test]
        public void RestorationChoiceCostsShellsChangesPaintAndUnlocksStoryAndOrder()
        {
            GameSaveData seed = new GameSaveData();
            seed.completedOrders[0] = true;
            seed.completedOrders[1] = true;
            seed.coins = 11;
            seed.storyIndex = 2;
            seed.storyPending = false;
            SaveService.Save(seed);
            GameSession session = new GameSession();

            session.Restore("Coral");

            Assert.That(session.Data.restorationChoice, Is.EqualTo("Coral"));
            Assert.That(session.Data.coins, Is.EqualTo(11 - GameCatalog.RestorationCost));
            Assert.That(session.Data.storyIndex, Is.EqualTo(3));
            Assert.That(session.Data.storyPending, Is.True);
            Assert.That(session.IsOrderVisible(2), Is.True);
        }

        [Test]
        public void CorruptLocalSaveFallsBackToFreshPlayableBoard()
        {
            PlayerPrefs.SetString(SaveKey, "this is not valid JSON");

            GameSaveData data = SaveService.Load();

            Assert.That(MergeRules.IsBoardValid(data), Is.True);
            Assert.That(data.energy, Is.EqualTo(GameCatalog.MaxEnergy));
            Assert.That(data.items.Count, Is.EqualTo(2));
        }
    }
}
