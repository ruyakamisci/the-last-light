using UnityEngine;

public class WolfEncounter : MonoBehaviour
{
    public QuizPuzzle wolfQuiz;

    public GameObject wolfVisual;

    public Transform[] respawnPoints;

    public float minDelay = 12f;
    public float maxDelay = 25f;

    private PlayerEnergy playerEnergy;
    private PlayerController playerController;
    private DialogueManager dialogueManager;
    private ForestHeart forestHeart;

    private float remainingTime;
    private bool hasTriggered = false;

    void Start()
    {
        playerEnergy =
            FindFirstObjectByType<PlayerEnergy>();

        dialogueManager =
            FindFirstObjectByType<DialogueManager>();

        forestHeart =
            FindFirstObjectByType<ForestHeart>();

        if (playerEnergy != null)
        {
            playerController =
                playerEnergy.GetComponent<PlayerController>();
        }

        if (wolfQuiz == null ||
            playerController == null ||
            dialogueManager == null)
        {
            Debug.LogError(
                "WolfEncounter referanslari eksik!"
            );

            enabled = false;
            return;
        }

        remainingTime = Random.Range(
            minDelay, maxDelay
        );

        if (wolfVisual != null)
        {
            wolfVisual.SetActive(false);
        }
    }

    void Update()
    {
        if (hasTriggered ||
            !playerController.enabled ||
            playerEnergy.energy <= 0)
            return;

        if (forestHeart != null && forestHeart.HasWon)
            return;

        // Yalnýzca serbest dolaþýrken süre ilerler
        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0)
        {
            StartEncounter();
        }
    }

    void StartEncounter()
    {
        hasTriggered = true;

        playerController.enabled = false;

        Rigidbody rb =
            playerController.GetComponent<Rigidbody>();

        if (rb != null)
            rb.linearVelocity = Vector3.zero;

        // Kurt modelini oyuncunun karþýsýna getir
        if (wolfVisual != null)
        {
            Transform player = playerController.transform;

            wolfVisual.transform.position =
                player.position + player.forward * 3f;

            Vector3 lookPosition = player.position;

            lookPosition.y =
                wolfVisual.transform.position.y;

            wolfVisual.transform.LookAt(lookPosition);

            wolfVisual.SetActive(true);
        }

        dialogueManager.ShowNarration(
            "Dur, yolcu! Ormanýn kadim muhafýzý " +
            "karþýmýza çýktý. Geçebilmek için " +
            "simya bilgini kanýtlamalýsýn.",
            () => wolfQuiz.OpenPuzzle(FinishEncounter)
        );
    }

    void FinishEncounter(bool success)
    {
        if (wolfVisual != null)
        {
            wolfVisual.SetActive(false);
        }

        if (success)
        {
            dialogueManager.ShowNarration(
                "Bilgin muhafýzý etkiledi. " +
                "Yolumuza devam edebiliriz.",
                RestorePlayer
            );
        }
        else
        {
            Vector3 respawnPosition =
                GetRespawnPosition();

            bool lost = playerEnergy.LoseRandomEssence(
                respawnPosition
            );

            string message = lost
                ? "Muhafýz bir ýþýk özünü senden aldý. " +
                  "Öz tekrar ormanda belirdi. Onu bulmalýyýz."
                : "Muhafýz uzaklaþtý. Dikkatli ol, yolcu.";

            dialogueManager.ShowNarration(
                message,
                RestorePlayer
            );
        }
    }

    Vector3 GetRespawnPosition()
    {
        if (respawnPoints != null &&
            respawnPoints.Length > 0)
        {
            int index = Random.Range(
                0, respawnPoints.Length
            );

            if (respawnPoints[index] != null)
            {
                return respawnPoints[index].position;
            }
        }

        // Prototip sahnesi için geçici konum
        return new Vector3(8f, 1f, 8f);
    }

    void RestorePlayer()
    {
        playerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}