using UnityEngine;

public class OutOfEnergyHandler : MonoBehaviour
{
    public EnergySystem energySystem;
    public RobotController robot;
    public Transform basePoint;
    public int returnToBaseCost = 10;

    bool panelShown;

    void Update()
    {
        if (!energySystem) return;

        if (!panelShown && energySystem.CurrentEnergy <= 0.01f)
        {
            panelShown = true;

            bool isTutorial = DeliveryManager.Instance != null && DeliveryManager.Instance.isTutorialShift;
            int cost = isTutorial ? 0 : returnToBaseCost;

            if (HUDManager.Instance)
                HUDManager.Instance.ShowOutOfEnergy(isTutorial, cost);
        }
    }

    public void OnReturnToBaseButton()
    {
        if (!energySystem || !robot || !basePoint) return;

        bool isTutorial = DeliveryManager.Instance != null && DeliveryManager.Instance.isTutorialShift;

        if (!isTutorial && DeliveryManager.Instance != null)
        {
            int currentCredits = DeliveryManager.Instance.GetTotalCredits();
            currentCredits -= returnToBaseCost;
            if (currentCredits < 0) currentCredits = 0;
            DeliveryManager.Instance.SetTotalCredits(currentCredits);
        }

        var controller = robot.GetComponent<CharacterController>();
        if (controller) controller.enabled = false;

        robot.transform.position = basePoint.position;
        robot.transform.rotation = basePoint.rotation;

        if (controller) controller.enabled = true;

        energySystem.FullRecharge();

        if (HUDManager.Instance)
            HUDManager.Instance.HideOutOfEnergy();

        panelShown = false;
    }
}