using UnityEngine;

public class ChargeStation : MonoBehaviour
{
    public float chargeRate = 30f;

    void OnTriggerStay(Collider other)
    {
        EnergySystem energy = other.GetComponent<EnergySystem>();
        if (energy != null)
        {
            energy.Charge(chargeRate);
        }
    }
}