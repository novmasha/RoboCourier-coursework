using UnityEngine;

public class EnergySystem : MonoBehaviour
{
    public float maxEnergy = 100f;
    public float moveDrainPerSecond = 3f;

    public float CurrentEnergy { get; private set; }

    bool isMoving;

    void Start()
    {
        CurrentEnergy = maxEnergy;
    }

    void Update()
    {
        if (isMoving)
        {
            float drain = moveDrainPerSecond * Time.deltaTime;
            CurrentEnergy -= drain;
            CurrentEnergy = Mathf.Clamp(CurrentEnergy, 0f, maxEnergy);
        }

        if (HUDManager.Instance)
            HUDManager.Instance.SetBattery(CurrentEnergy, maxEnergy);
    }

    public void SetMoving(bool moving)
    {
        isMoving = moving;
    }

    public bool CanUseTurbo()
    {
        return CurrentEnergy > 5f;
    }

    public void ConsumeTurboEnergy(float amount)
    {
        CurrentEnergy -= amount;
        CurrentEnergy = Mathf.Clamp(CurrentEnergy, 0f, maxEnergy);
    }

    public void Charge(float amountPerSecond)
    {
        CurrentEnergy += amountPerSecond * Time.deltaTime;
        CurrentEnergy = Mathf.Clamp(CurrentEnergy, 0f, maxEnergy);
    }

    public void FullRecharge()
    {
        CurrentEnergy = maxEnergy;
    }
}