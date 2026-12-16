using UnityEngine;

[System.Serializable]
public class UpgradeLevel
{
    public int cost;
    public float value;
}

[CreateAssetMenu(fileName = "UpgradeSettings", menuName = "RoboCourier/Upgrade Settings")]
public class UpgradeSettings : ScriptableObject
{
    public UpgradeLevel[] speedLevels;
    public UpgradeLevel[] batteryCapacityLevels;
    public UpgradeLevel[] batteryEfficiencyLevels;
}