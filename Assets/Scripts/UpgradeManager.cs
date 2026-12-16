using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance;

    public UpgradeSettings settings;
    public RobotController robot;
    public EnergySystem energySystem;

    int speedLevel;
    int batteryCapacityLevel;
    int batteryEfficiencyLevel;

    const string SpeedKey = "Upgrade_SpeedLevel";
    const string CapacityKey = "Upgrade_BatteryCapacityLevel";
    const string EfficiencyKey = "Upgrade_BatteryEfficiencyLevel";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadUpgrades();
    }

    void Start()
    {
        ApplyAllUpgrades();
    }

    public void ApplyAllUpgrades()
    {
        ApplySpeedUpgrade();
        ApplyBatteryCapacityUpgrade();
        ApplyBatteryEfficiencyUpgrade();
    }

    void ApplySpeedUpgrade()
    {
        if (!robot || settings == null || settings.speedLevels == null || settings.speedLevels.Length == 0) return;
        int index = Mathf.Clamp(speedLevel, 0, settings.speedLevels.Length - 1);
        float v = settings.speedLevels[index].value;
        robot.maxForwardSpeed = v;
        robot.maxReverseSpeed = v * 0.5f;
    }

    void ApplyBatteryCapacityUpgrade()
    {
        if (!energySystem || settings == null || settings.batteryCapacityLevels == null || settings.batteryCapacityLevels.Length == 0) return;
        int index = Mathf.Clamp(batteryCapacityLevel, 0, settings.batteryCapacityLevels.Length - 1);
        float v = settings.batteryCapacityLevels[index].value;
        energySystem.maxEnergy = v;
        energySystem.FullRecharge();
    }

    void ApplyBatteryEfficiencyUpgrade()
    {
        if (!energySystem || settings == null || settings.batteryEfficiencyLevels == null || settings.batteryEfficiencyLevels.Length == 0) return;
        int index = Mathf.Clamp(batteryEfficiencyLevel, 0, settings.batteryEfficiencyLevels.Length - 1);
        float v = settings.batteryEfficiencyLevels[index].value;
        energySystem.moveDrainPerSecond = v;
    }

    bool CanAfford(int cost)
    {
        if (DeliveryManager.Instance == null) return false;
        return DeliveryManager.Instance.GetTotalCredits() >= cost;
    }

    void Spend(int cost)
    {
        if (DeliveryManager.Instance == null) return;
        int credits = DeliveryManager.Instance.GetTotalCredits();
        credits -= cost;
        if (credits < 0) credits = 0;
        DeliveryManager.Instance.SetTotalCredits(credits);
        SaveCredits();
    }

    public bool TryUpgradeSpeed()
    {
        if (settings == null || settings.speedLevels == null) return false;
        if (speedLevel >= settings.speedLevels.Length - 1) return false;

        int nextLevel = speedLevel + 1;
        int cost = settings.speedLevels[nextLevel].cost;

        if (!CanAfford(cost)) return false;

        Spend(cost);
        speedLevel = nextLevel;
        ApplySpeedUpgrade();
        SaveUpgrades();
        return true;
    }

    public bool TryUpgradeBatteryCapacity()
    {
        if (settings == null || settings.batteryCapacityLevels == null) return false;
        if (batteryCapacityLevel >= settings.batteryCapacityLevels.Length - 1) return false;

        int nextLevel = batteryCapacityLevel + 1;
        int cost = settings.batteryCapacityLevels[nextLevel].cost;

        if (!CanAfford(cost)) return false;

        Spend(cost);
        batteryCapacityLevel = nextLevel;
        ApplyBatteryCapacityUpgrade();
        SaveUpgrades();
        return true;
    }

    public bool TryUpgradeBatteryEfficiency()
    {
        if (settings == null || settings.batteryEfficiencyLevels == null) return false;
        if (batteryEfficiencyLevel >= settings.batteryEfficiencyLevels.Length - 1) return false;

        int nextLevel = batteryEfficiencyLevel + 1;
        int cost = settings.batteryEfficiencyLevels[nextLevel].cost;

        if (!CanAfford(cost)) return false;

        Spend(cost);
        batteryEfficiencyLevel = nextLevel;
        ApplyBatteryEfficiencyUpgrade();
        SaveUpgrades();
        return true;
    }

    public int GetSpeedLevel() => speedLevel;
    public int GetBatteryCapacityLevel() => batteryCapacityLevel;
    public int GetBatteryEfficiencyLevel() => batteryEfficiencyLevel;

    void SaveUpgrades()
    {
        PlayerPrefs.SetInt(SpeedKey, speedLevel);
        PlayerPrefs.SetInt(CapacityKey, batteryCapacityLevel);
        PlayerPrefs.SetInt(EfficiencyKey, batteryEfficiencyLevel);
        PlayerPrefs.Save();
    }

    void LoadUpgrades()
    {
        speedLevel = PlayerPrefs.GetInt(SpeedKey, 0);
        batteryCapacityLevel = PlayerPrefs.GetInt(CapacityKey, 0);
        batteryEfficiencyLevel = PlayerPrefs.GetInt(EfficiencyKey, 0);
    }

    public void SaveCredits()
    {
        if (DeliveryManager.Instance == null) return;
        PlayerPrefs.SetInt("PlayerCredits", DeliveryManager.Instance.GetTotalCredits());
        PlayerPrefs.Save();
    }

    public void LoadCredits()
    {
        if (DeliveryManager.Instance == null) return;
        int credits = PlayerPrefs.GetInt("PlayerCredits", 0);
        DeliveryManager.Instance.SetTotalCredits(credits);
    }
}