using UnityEngine;

public class TutorialHints : MonoBehaviour
{
    public EnergySystem energySystem;
    bool lowEnergyHintShown;

    void Update()
    {
        if (!lowEnergyHintShown && energySystem.CurrentEnergy / energySystem.maxEnergy < 0.3f)
        {
            lowEnergyHintShown = true;
            if (HUDManager.Instance)
                HUDManager.Instance.ShowMessage("Батарея низкая! Заедьте на зарядную станцию (иконка молнии).", 4f);
        }
    }
}