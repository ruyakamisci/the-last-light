using UnityEngine;

public class LightOrb : MonoBehaviour
{
    public int energyAmount = 1;

    public PuzzleBase lightPuzzle;

    [TextArea(2, 5)]
    public string puzzleIntro;

    public int requiredPreviousEssence = 0;

    private DialogueManager dialogueManager;
    private ForestHeart forestHeart;

    private bool introShown = false;

    void Start()
    {
        dialogueManager =
            FindFirstObjectByType<DialogueManager>();

        forestHeart =
            FindFirstObjectByType<ForestHeart>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerEnergy playerEnergy =
            other.GetComponent<PlayerEnergy>();

        PlayerController playerController =
            other.GetComponent<PlayerController>();

        if (playerEnergy == null ||
            playerController == null ||
            !playerController.enabled ||
            lightPuzzle == null)
            return;

        int totalEssence = playerEnergy.energy;

        if (forestHeart != null)
        {
            totalEssence += forestHeart.depositedEssence;
        }

        // Önceki ýþýk özlerinin toplanma þartý
        if (totalEssence < requiredPreviousEssence)
        {
            if (dialogueManager != null)
            {
                dialogueManager.ShowNarration(
                    "Henüz bu sýnava hazýr deðilsin. " +
                    "Önce diðer ýþýk özlerini bulmalýsýn.",
                    () => RestorePlayer(playerController)
                );
            }

            return;
        }

        playerController.enabled = false;

        Rigidbody rb = other.GetComponent<Rigidbody>();

        if (rb != null)
            rb.linearVelocity = Vector3.zero;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Ýlk karþýlaþmada ruh sýnavý açýklar
        if (!introShown &&
            dialogueManager != null &&
            !string.IsNullOrWhiteSpace(puzzleIntro))
        {
            introShown = true;

            dialogueManager.ShowNarration(
                puzzleIntro,
                () => StartPuzzle(playerEnergy, playerController)
            );
        }
        else
        {
            StartPuzzle(playerEnergy, playerController);
        }
    }

    void StartPuzzle(
        PlayerEnergy playerEnergy,
        PlayerController playerController)
    {
        lightPuzzle.OpenPuzzle(success =>
        {
            if (success)
            {
                playerEnergy.AddEnergy(energyAmount);

                Destroy(gameObject);
            }

            RestorePlayer(playerController);
        });
    }

    void RestorePlayer(PlayerController playerController)
    {
        playerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}