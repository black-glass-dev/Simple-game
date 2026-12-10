using System;
using UnityEngine;

namespace LanternsOfSaltwind.Gameplay
{
    public sealed class GameSession
    {
        public GameSaveData Data { get; private set; }
        public event Action Changed;
        public event Action<string> Feedback;
        public event Action<int> Merged;

        public GameSession()
        {
            Data = SaveService.Load();
            SaveService.Save(Data);
        }

        public bool IsOrderVisible(int orderIndex)
        {
            return orderIndex >= 0 && orderIndex < GameCatalog.Orders.Length &&
                   (orderIndex < 2 || !string.IsNullOrEmpty(Data.restorationChoice));
        }

        public void Generate()
        {
            SaveService.RegenerateEnergy(Data);
            int cell = MergeRules.FirstEmptyCell(Data);
            if (cell < 0)
            {
                Notify("Board's full. Deliver an order, move a piece, or clear one small sprig.");
                return;
            }
            if (Data.energy <= 0)
            {
                Notify("The kettle is resting. Your next free energy arrives in a little while.");
                return;
            }
            if (!MergeRules.TryGenerate(Data, 1, cell, out _))
            {
                Notify("There isn't a clear spot for a new duneleaf yet.");
                return;
            }
            Data.energy--;
            if (Data.energy == GameCatalog.MaxEnergy - 1) Data.energyTimestampUtcTicks = DateTime.UtcNow.Ticks;
            Notify("A fresh duneleaf sprig! Find its twin to brew something better.");
            Persist();
        }

        public void MoveOrMerge(int fromCell, int toCell)
        {
            int sourceIndex = MergeRules.FindItemAt(Data, fromCell);
            int targetIndex = MergeRules.FindItemAt(Data, toCell);
            bool merge = sourceIndex >= 0 && targetIndex >= 0 &&
                         Data.items[sourceIndex].level == Data.items[targetIndex].level &&
                         Data.items[sourceIndex].level < GameCatalog.MaxItemLevel;
            if (!MergeRules.TryMoveOrMerge(Data, fromCell, toCell))
            {
                Notify("Match two identical items to merge, or drop onto an empty tile to move.");
                return;
            }
            if (merge)
            {
                Merged?.Invoke(toCell);
                Data.tutorialMergeDone = true;
                Notify("Lovely! A crisp little merge. You've made a " + GameCatalog.ItemNames[Data.items[MergeRules.FindItemAt(Data, toCell)].level] + ".");
            }
            else Notify("Moved into a clear space.");
            Persist();
        }

        public void Deliver(int cell, int orderIndex)
        {
            if (!IsOrderVisible(orderIndex) || Data.completedOrders[orderIndex])
            {
                Notify("That order is already on its way.");
                return;
            }
            OrderDefinition order = GameCatalog.Orders[orderIndex];
            if (!MergeRules.TryDeliver(Data, cell, order.ItemLevel))
            {
                Notify("That isn't the requested item yet. Keep merging or try another order.");
                return;
            }
            Data.completedOrders[orderIndex] = true;
            Data.coins += order.Coins;
            Data.experience += order.Experience;
            int completedOrderCount = 0;
            for (int i = 0; i < Data.completedOrders.Length; i++)
                if (Data.completedOrders[i]) completedOrderCount++;
            UnlockStory(Mathf.Min(completedOrderCount, 2));
            Notify(order.Customer + " is delighted! +" + order.Coins + " shells and +" + order.Experience + " XP.");
            Persist();
        }

        public void Restore(string choice)
        {
            if (!string.IsNullOrEmpty(Data.restorationChoice))
            {
                Notify("The Lantern Room is already welcoming guests again.");
                return;
            }
            if (!Data.completedOrders[0] || !Data.completedOrders[1] || Data.coins < GameCatalog.RestorationCost)
            {
                Notify("Finish the first two harbor orders to earn enough shells for the restoration.");
                return;
            }
            if (choice != "Sea-glass" && choice != "Coral") return;
            Data.coins -= GameCatalog.RestorationCost;
            Data.restorationChoice = choice;
            Data.experience += 8;
            UnlockStory(3);
            Notify("The Lantern Room shines in " + choice.ToLowerInvariant() + "! A new clue is waiting.");
            Persist();
        }

        public void AcknowledgeStory()
        {
            if (!Data.storyPending) return;
            Data.storyPending = false;
            Notify("Your next step: " + ObjectiveText());
            Persist();
        }

        public void ClearOneSmallItem()
        {
            if (Data.items.Count == 0)
            {
                Notify("The board is already clear.");
                return;
            }
            if (MergeRules.FirstEmptyCell(Data) >= 0)
            {
                Notify("Only clear a tile when the board is full; every item could still help with an order.");
                return;
            }
            int index = -1;
            int lowestLevel = int.MaxValue;
            for (int i = 0; i < Data.items.Count; i++)
            {
                if (Data.items[i] != null && Data.items[i].level < lowestLevel)
                {
                    index = i;
                    lowestLevel = Data.items[i].level;
                }
            }
            if (index < 0) return;
            string name = GameCatalog.ItemNames[Data.items[index].level];
            Data.items.RemoveAt(index);
            Notify("Cleared one " + name.ToLowerInvariant() + " to make room. No reward was spent.");
            Persist();
        }

        public void RefreshAfterResume()
        {
            SaveService.RegenerateEnergy(Data);
            Persist();
        }

        public string ObjectiveText()
        {
            if (!Data.tutorialMergeDone) return "First: tap two matching Duneleaf sprigs, or drag one onto the other.";
            if (!Data.completedOrders[0]) return "Next: deliver your Tea sprig to Neri.";
            if (!Data.completedOrders[1]) return "Next: tap the kettle, then deliver a fresh Duneleaf to Pella.";
            if (string.IsNullOrEmpty(Data.restorationChoice)) return "Choose a paint color and restore the Lantern Room.";
            if (!Data.completedOrders[2]) return "Clue found: merge up to a Warm cup and deliver Neri's order.";
            return "The harbor is brighter. Keep helping your neighbors uncover the logbook trail.";
        }

        public string StatusText()
        {
            if (Data.storyPending) return "A story moment is ready - tap the note to continue.";
            if (Data.items.Count == 0) return "A quiet board. Tap the kettle to start another brew.";
            if (Data.energy < GameCatalog.MaxEnergy) return "Kettle energy " + Data.energy + "/" + GameCatalog.MaxEnergy + "  /  +1 every 2 min";
            return "Kettle ready  /  " + Data.energy + "/" + GameCatalog.MaxEnergy + " energy";
        }

        private void UnlockStory(int index)
        {
            if (index <= Data.storyIndex) return;
            Data.storyIndex = Mathf.Clamp(index, 0, GameCatalog.Story.Length - 1);
            Data.storyPending = true;
        }

        private void Notify(string message)
        {
            Feedback?.Invoke(message);
            Changed?.Invoke();
        }

        private void Persist()
        {
            SaveService.Save(Data);
            Changed?.Invoke();
        }
    }
}
