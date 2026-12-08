using System;
using System.Collections.Generic;

namespace LanternsOfSaltwind.Gameplay
{
    [Serializable]
    public sealed class BoardItem
    {
        public int cell;
        public int level;

        public BoardItem(int cell, int level)
        {
            this.cell = cell;
            this.level = level;
        }
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int saveVersion = SaveService.CurrentVersion;
        public List<BoardItem> items = new List<BoardItem>();
        public int energy = 12;
        public long energyTimestampUtcTicks;
        public int coins;
        public int experience;
        public int storyIndex;
        public bool storyPending = true;
        public bool[] completedOrders = new bool[3];
        public string restorationChoice = string.Empty;
        public bool tutorialMergeDone;
    }

    public sealed class OrderDefinition
    {
        public readonly string Customer;
        public readonly string Initial;
        public readonly string Request;
        public readonly int ItemLevel;
        public readonly int Coins;
        public readonly int Experience;

        public OrderDefinition(string customer, string initial, string request, int itemLevel, int coins, int experience)
        {
            Customer = customer;
            Initial = initial;
            Request = request;
            ItemLevel = itemLevel;
            Coins = coins;
            Experience = experience;
        }
    }

    public static class GameCatalog
    {
        public const int BoardWidth = 5;
        public const int BoardHeight = 4;
        public const int CellCount = BoardWidth * BoardHeight;
        public const int MaxItemLevel = 4;
        public const int MaxEnergy = 12;
        public const int EnergyRegenSeconds = 120;
        public const int RestorationCost = 8;

        public static readonly string[] ItemNames = { "", "Duneleaf", "Tea sprig", "Tea tin", "Warm cup" };
        public static readonly string[] ItemMarks = { "", "LEAF", "SPRIG", "TIN", "CUP" };
        public static readonly string[] Story =
        {
            "Mara: Saltwater reached every shelf. Help me bring the Lantern Room back to life?",
            "Neri: The lighthouse logbook is gone. I spotted its brass clasp near the tide stairs.",
            "Mara: A warm room brings the harbor together. Then we can follow that clue.",
            "Neri: The clasp bears the old ferrywright's mark. The trail leads to the breakwater."
        };

        public static readonly OrderDefinition[] Orders =
        {
            new OrderDefinition("Neri", "N", "A tea sprig", 2, 6, 6),
            new OrderDefinition("Pella", "P", "A fresh duneleaf", 1, 5, 5),
            new OrderDefinition("Neri", "N", "A warm cup", 4, 9, 9)
        };
    }
}
