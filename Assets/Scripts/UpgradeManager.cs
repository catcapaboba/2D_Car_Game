using System;
using System.Collections.Generic;
using UnityEngine;

public enum UpgradeType
{
    Engine,
    FuelTank,
    Suspension,
    Tires
}

public readonly struct UpgradeMetadata
{
    public readonly UpgradeType Type;
    public readonly string DisplayName;
    public readonly string Description;
    public readonly int BaseCost;
    public readonly int CostStep;
    public readonly int MaxLevel;

    public UpgradeMetadata(
        UpgradeType type,
        string displayName,
        string description,
        int baseCost,
        int costStep,
        int maxLevel)
    {
        Type = type;
        DisplayName = displayName;
        Description = description;
        BaseCost = baseCost;
        CostStep = costStep;
        MaxLevel = maxLevel;
    }
}

/// <summary>
/// Persistent progression and car upgrade service backed by PlayerPrefs JSON.
/// </summary>
public static class UpgradeManager
{
    private const string SaveKey = "Race2D_Progress_v1";

    [Serializable]
    private class ProgressSaveData
    {
        public int coins = 0;
        public int engineLevel = 1;
        public int fuelTankLevel = 1;
        public int suspensionLevel = 1;
        public int tiresLevel = 1;
        public float[] bestTimes = new float[8];
        public bool[] completedLevels = new bool[8];
    }

    private static readonly Dictionary<UpgradeType, UpgradeMetadata> Catalog =
        new Dictionary<UpgradeType, UpgradeMetadata>
        {
            {
                UpgradeType.Engine,
                new UpgradeMetadata(
                    UpgradeType.Engine,
                    "Двигун",
                    "Більша швидкість і розгін",
                    baseCost: 30,
                    costStep: 30,
                    maxLevel: 5)
            },
            {
                UpgradeType.FuelTank,
                new UpgradeMetadata(
                    UpgradeType.FuelTank,
                    "Паливний бак",
                    "Більше палива та економія",
                    baseCost: 25,
                    costStep: 25,
                    maxLevel: 5)
            },
            {
                UpgradeType.Suspension,
                new UpgradeMetadata(
                    UpgradeType.Suspension,
                    "Підвіска",
                    "М'якше та стабільніше на пагорбах",
                    baseCost: 25,
                    costStep: 25,
                    maxLevel: 5)
            },
            {
                UpgradeType.Tires,
                new UpgradeMetadata(
                    UpgradeType.Tires,
                    "Колеса і баланс",
                    "Краще зчеплення і контроль у повітрі",
                    baseCost: 25,
                    costStep: 25,
                    maxLevel: 5)
            }
        };

    private static ProgressSaveData cachedData;

    public static event Action OnProgressChanged;

    private static ProgressSaveData Data
    {
        get
        {
            if (cachedData == null)
            {
                Load();
            }
            return cachedData;
        }
    }

    public static int Coins => Data.coins;

    public static IReadOnlyDictionary<UpgradeType, UpgradeMetadata> AllUpgrades => Catalog;

    public static UpgradeMetadata GetMetadata(UpgradeType type) => Catalog[type];

    public static int GetLevel(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Engine: return Data.engineLevel;
            case UpgradeType.FuelTank: return Data.fuelTankLevel;
            case UpgradeType.Suspension: return Data.suspensionLevel;
            case UpgradeType.Tires: return Data.tiresLevel;
            default: return 1;
        }
    }

    public static bool IsMaxLevel(UpgradeType type)
    {
        return GetLevel(type) >= Catalog[type].MaxLevel;
    }

    public static int GetUpgradeCost(UpgradeType type)
    {
        UpgradeMetadata meta = Catalog[type];
        int level = GetLevel(type);
        if (level >= meta.MaxLevel) return 0;
        return meta.BaseCost + (level - 1) * meta.CostStep;
    }

    public static void AddCoins(int amount)
    {
        if (amount <= 0) return;
        Data.coins += amount;
        Save();
        OnProgressChanged?.Invoke();
    }

    public static bool TryPurchaseUpgrade(UpgradeType type)
    {
        if (IsMaxLevel(type)) return false;

        int cost = GetUpgradeCost(type);
        if (Data.coins < cost) return false;

        Data.coins -= cost;
        SetLevel(type, GetLevel(type) + 1);
        Save();
        RaceAudioManager.Instance?.PlayUpgrade();
        OnProgressChanged?.Invoke();
        return true;
    }

    public static bool IsLevelCompleted(int buildIndex)
    {
        if (buildIndex < 0) return false;
        EnsureLevelArrays(buildIndex);
        return Data.completedLevels[buildIndex];
    }

    public static float GetBestTime(int buildIndex)
    {
        if (buildIndex < 0) return 0f;
        EnsureLevelArrays(buildIndex);
        return Data.bestTimes[buildIndex];
    }

    public static bool RecordLevelComplete(int buildIndex, float runTimeSeconds)
    {
        if (buildIndex < 0) return false;
        EnsureLevelArrays(buildIndex);

        Data.completedLevels[buildIndex] = true;
        bool isNewRecord = Data.bestTimes[buildIndex] <= 0.001f || runTimeSeconds < Data.bestTimes[buildIndex];
        if (isNewRecord && runTimeSeconds > 0f)
        {
            Data.bestTimes[buildIndex] = runTimeSeconds;
        }

        Save();
        OnProgressChanged?.Invoke();
        return isNewRecord;
    }

    private static void EnsureLevelArrays(int buildIndex)
    {
        int needed = Mathf.Max(8, buildIndex + 1);
        if (Data.bestTimes == null || Data.bestTimes.Length < needed)
        {
            Array.Resize(ref Data.bestTimes, needed);
        }
        if (Data.completedLevels == null || Data.completedLevels.Length < needed)
        {
            Array.Resize(ref Data.completedLevels, needed);
        }
    }

    public static void ResetProgress()
    {
        cachedData = new ProgressSaveData();
        Save();
        OnProgressChanged?.Invoke();
    }

    // Derived vehicle stats
    public static float GetMaxMotorSpeed()
    {
        int lvl = GetLevel(UpgradeType.Engine);
        return 950f + (lvl - 1) * 220f;
    }

    public static float GetAccelerationRate()
    {
        int lvl = GetLevel(UpgradeType.Engine);
        return 1400f + (lvl - 1) * 450f;
    }

    public static float GetMaxMotorTorque()
    {
        int lvl = GetLevel(UpgradeType.Engine);
        return 10000f + (lvl - 1) * 2500f;
    }

    public static float GetMaxFuel()
    {
        int lvl = GetLevel(UpgradeType.FuelTank);
        return 100f + (lvl - 1) * 30f;
    }

    public static float GetFuelConsumptionPerSecond()
    {
        int lvl = GetLevel(UpgradeType.FuelTank);
        return 7.5f * Mathf.Pow(0.92f, lvl - 1);
    }

    public static float GetSuspensionFrequency()
    {
        int lvl = GetLevel(UpgradeType.Suspension);
        return 12f + (lvl - 1) * 4f;
    }

    public static float GetSuspensionDamping()
    {
        int lvl = GetLevel(UpgradeType.Suspension);
        return Mathf.Clamp(0.68f + (lvl - 1) * 0.06f, 0.5f, 0.95f);
    }

    public static float GetAirControlTorque()
    {
        int lvl = GetLevel(UpgradeType.Tires);
        return 10f + (lvl - 1) * 2.5f;
    }

    public static float GetWheelFrictionMultiplier()
    {
        int lvl = GetLevel(UpgradeType.Tires);
        return 1f + (lvl - 1) * 0.15f;
    }

    private static void SetLevel(UpgradeType type, int value)
    {
        int clamped = Mathf.Clamp(value, 1, Catalog[type].MaxLevel);
        switch (type)
        {
            case UpgradeType.Engine:
                Data.engineLevel = clamped;
                break;
            case UpgradeType.FuelTank:
                Data.fuelTankLevel = clamped;
                break;
            case UpgradeType.Suspension:
                Data.suspensionLevel = clamped;
                break;
            case UpgradeType.Tires:
                Data.tiresLevel = clamped;
                break;
        }
    }

    private static void Load()
    {
        if (PlayerPrefs.HasKey(SaveKey))
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                cachedData = JsonUtility.FromJson<ProgressSaveData>(json);
            }
        }

        if (cachedData == null)
        {
            cachedData = new ProgressSaveData();
        }
    }

    private static void Save()
    {
        string json = JsonUtility.ToJson(Data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }
}
