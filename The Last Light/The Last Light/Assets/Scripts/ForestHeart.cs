using UnityEngine;
using UnityEngine.InputSystem;

public class ForestHeart : MonoBehaviour
{
    public PlayerEnergy playerEnergy;
    public Light heartLight;
    public Renderer lanternCore;

    public VictoryScreen victoryScreen;

    public int requiredEssence = 5;
    public int depositedEssence = 0;

    public float interactionDistance = 3f;
    public float maxIntensity = 3f;
    public float maxEmission = 4f;

    public Color emissionColor =
        new Color(1f, 0.824f, 0.424f);

    private Material coreMaterial;
    private PlayerController playerController;

    public bool HasWon { get; private set; }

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
        if (HasWon ||
            playerController == null ||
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

            Debug.Log(
                "Agaca aktarilan isik ozu: " +
                depositedEssence
            );

            if (depositedEssence >= requiredEssence)
            {
                WinGame();
            }
        }
    }

    void UpdateLight()
    {
        float progress = Mathf.Clamp01(
            (float)depositedEssence /
            Mathf.Max(1, requiredEssence)
        );

        heartLight.intensity = maxIntensity * progress;

        coreMaterial.SetColor(
            "_EmissionColor",
            emissionColor * maxEmission * progress
        );
    }

    void WinGame()
    {
        if (HasWon)
            return;

        HasWon = true;

        Debug.Log("Orman kurtarildi! Oyun kazanildi.");

        ForestSpirit spirit =
            FindFirstObjectByType<ForestSpirit>();

        if (spirit != null)
        {
            spirit.SetEmotion("happy");
        }

        if (victoryScreen == null)
        {
            Debug.LogError("Victory Screen baglanmamis!");
            return;
        }

        playerController.enabled = false;

        Rigidbody rb =
            playerController.GetComponent<Rigidbody>();

        if (rb != null)
            rb.linearVelocity = Vector3.zero;

        Invoke(nameof(ShowVictory), 2f);
    }

    void ShowVictory()
    {
        victoryScreen.ShowVictory();
    }
}