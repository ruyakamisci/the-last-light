using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class PlayerEnergy : MonoBehaviour
{
    public int energy = 0;

    public TMP_Text lightEssenceText;

    private List<LightOrb> heldOrbs =
        new List<LightOrb>();

    void Start()
    {
        UpdateUI();
    }

    public void CollectOrb(LightOrb orb)
    {
        heldOrbs.Add(orb);

        AddEnergy(orb.energyAmount);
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
            return false;

        energy -= amount;

        for (int i = 0; i < amount; i++)
        {
            if (heldOrbs.Count > 0)
            {
                heldOrbs.RemoveAt(0);
            }
        }

        UpdateUI();

        return true;
    }

    public bool LoseRandomEssence(Vector3 respawnPosition)
    {
        if (energy <= 0 || heldOrbs.Count == 0)
            return false;

        int index = Random.Range(0, heldOrbs.Count);

        LightOrb lostOrb = heldOrbs[index];

        heldOrbs.RemoveAt(index);

        energy--;

        lostOrb.RespawnAt(respawnPosition);

        UpdateUI();

        Debug.Log("Bir isik ozu kaybedildi!");

        return true;
    }

    void UpdateUI()
    {
        lightEssenceText.text = "Iþýk Özü: " + energy;
    }
}