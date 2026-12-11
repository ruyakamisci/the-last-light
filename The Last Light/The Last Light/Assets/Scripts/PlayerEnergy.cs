
using UnityEngine;
using TMPro;

public class PlayerEnergy : MonoBehaviour
{
    public int energy = 0;
    public TMP_Text lightEssenceText;

    void Start()
    {
        UpdateUI();
    }

    public void AddEnergy(int amount)
    {
        energy += amount;

        Debug.Log("Toplam isik ozu: " + energy);

        UpdateUI();
    }

    public bool SpendEnergy(int amount)
    {
        if (amount <= 0 || energy < amount)
        {
            return false;
        }

        energy -= amount;

        UpdateUI();

        return true;
    }

    void UpdateUI()
    {
        lightEssenceText.text = "Iþýk Özü: " + energy;
    }
}
