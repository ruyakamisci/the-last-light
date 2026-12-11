
using UnityEngine;

public class LightOrb : MonoBehaviour
{
    public int energyAmount = 1;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerEnergy playerEnergy =
                other.GetComponent<PlayerEnergy>();

            if (playerEnergy != null)
            {
                playerEnergy.AddEnergy(energyAmount);
                Destroy(gameObject);
            }
        }
    }
}
