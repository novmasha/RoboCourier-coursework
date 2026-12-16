using UnityEngine;

public class GarageUIController : MonoBehaviour
{
    public static GarageUIController Instance;

    public KeyCode toggleKey = KeyCode.Tab;

    bool isOpen;
    RobotController robot;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        robot = FindObjectOfType<RobotController>();
        if (HUDManager.Instance)
            HUDManager.Instance.HideGarage();
        isOpen = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (isOpen)
                CloseGarage();
            else
                OpenGarage();
        }

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseGarage();
        }
    }

    public void OpenGarage()
    {
        if (HUDManager.Instance && UpgradeManager.Instance != null)
        {
            HUDManager.Instance.ShowGarage(
                UpgradeManager.Instance.GetSpeedLevel(),
                UpgradeManager.Instance.GetBatteryCapacityLevel(),
                UpgradeManager.Instance.GetBatteryEfficiencyLevel());
        }

        if (robot)
            robot.controlsEnabled = false;

        isOpen = true;
    }

    public void CloseGarage()
    {
        if (HUDManager.Instance)
            HUDManager.Instance.HideGarage();

        if (robot)
            robot.controlsEnabled = true;

        isOpen = false;
    }

    public void UpgradeSpeed()
    {
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.TryUpgradeSpeed();

        OpenGarage();
    }

    public void UpgradeBatteryCapacity()
    {
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.TryUpgradeBatteryCapacity();

        OpenGarage();
    }

    public void UpgradeBatteryEfficiency()
    {
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.TryUpgradeBatteryEfficiency();

        OpenGarage();
    }
}