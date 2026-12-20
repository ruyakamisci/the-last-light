using UnityEngine;
using UnityEngine.InputSystem;

public class ForestHeart : MonoBehaviour
{
    public PlayerEnergy playerEnergy;
    public Light heartLight;
    public Renderer lanternCore;

    public int requiredEssence = 5;
    public int depositedEssence = 0;

    public float interactionDistance = 3f;
    public float maxIntensity = 3f;
    public float maxEmission = 4f;

    public Color emissionColor =
        new Color(1f, 0.824f, 0.424f);

    private Material coreMaterial;
    private PlayerController playerController;

    void Start()
    {
        playerController =
            playerEnergy.GetComponent<PlayerController>();

        coreMaterial = lanternCore.material;
        coreMaterial.EnableKeyword("_EMISSION");

        UpdateLight();
    }

    void Update()
    {
        // Diyalog veya bulmaca sýrasýnda etkileþimi engelle
        if (playerController == null ||
            !playerController.enabled ||
            Keyboard.current == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            playerEnergy.transform.position
        );

        if (distance <= interactionDistance)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                DepositEssence();
            }
        }
    }

    void DepositEssence()
    {
        if (depositedEssence >= requiredEssence)
            return;

        if (playerEnergy.SpendEnergy(1))
        {
            depositedEssence++;

            UpdateLight();

            Debug.Log("Agaca aktarilan isik ozu: "
                      + depositedEssence);
        }
    }

    void UpdateLight()
    {
        float progress =
            (float)depositedEssence / requiredEssence;

        heartLight.intensity = maxIntensity * progress;

        coreMaterial.SetColor(
            "_EmissionColor",
            emissionColor * maxEmission * progress
        );
    }
}