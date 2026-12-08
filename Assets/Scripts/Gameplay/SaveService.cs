using System;
using UnityEngine;

namespace LanternsOfSaltwind.Gameplay
{
    public static class SaveService
    {
        public const int CurrentVersion = 1;
        private const string SaveKey = "saltwind.local-save.v1";

        public static GameSaveData NewGame()
        {
            GameSaveData data = new GameSaveData();
            data.energy = GameCatalog.MaxEnergy;
            data.energyTimestampUtcTicks = DateTime.UtcNow.Ticks;
            data.items.Add(new BoardItem(6, 1));
            data.items.Add(new BoardItem(7, 1));
            return data;
        }

        public static GameSaveData Load()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return NewGame();
            try
            {
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(PlayerPrefs.GetString(SaveKey));
                if (data == null || data.saveVersion != CurrentVersion || data.items == null || !MergeRules.IsBoardValid(data))
                    return NewGame();
                if (data.completedOrders == null || data.completedOrders.Length != GameCatalog.Orders.Length)
                    data.completedOrders = new bool[GameCatalog.Orders.Length];
                data.energy = Mathf.Clamp(data.energy, 0, GameCatalog.MaxEnergy);
                data.coins = Mathf.Max(0, data.coins);
                data.experience = Mathf.Max(0, data.experience);
                data.storyIndex = Mathf.Clamp(data.storyIndex, 0, GameCatalog.Story.Length - 1);
                data.restorationChoice = data.restorationChoice ?? string.Empty;
                RegenerateEnergy(data);
                return data;
            }
            catch (Exception)
            {
                // Missing, malformed, or incompatible local data safely starts a fresh session.
                return NewGame();
            }
        }

        public static void Save(GameSaveData data)
        {
            if (data == null || !MergeRules.IsBoardValid(data)) return;
            data.saveVersion = CurrentVersion;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void RegenerateEnergy(GameSaveData data)
        {
            if (data == null) return;
            long now = DateTime.UtcNow.Ticks;
            if (data.energyTimestampUtcTicks <= 0 || data.energyTimestampUtcTicks > now)
                data.energyTimestampUtcTicks = now;
            long interval = TimeSpan.FromSeconds(GameCatalog.EnergyRegenSeconds).Ticks;
            if (data.energy < GameCatalog.MaxEnergy)
            {
                long elapsed = Math.Max(0, now - data.energyTimestampUtcTicks);
                int gained = (int)Math.Min(GameCatalog.MaxEnergy - data.energy, elapsed / interval);
                data.energy += gained;
                data.energyTimestampUtcTicks += gained * interval;
            }
            else data.energyTimestampUtcTicks = now;
        }
    }
}
