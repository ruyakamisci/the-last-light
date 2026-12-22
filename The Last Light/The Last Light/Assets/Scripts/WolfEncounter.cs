using UnityEngine;
using System.Collections;

public class WolfEncounter : MonoBehaviour
{
    public QuizPuzzle wolfQuiz;
    public GameObject wolfVisual;
    public Transform[] respawnPoints;

    public float minDelay = 12f;
    public float maxDelay = 25f;

    public float spawnDistance = 10f;
    public float attackDistance = 3.5f;
    public float runSpeed = 5f;
    public float attackDuration = 1.2f;

    public float wolfGroundOffset = 0f;
    public float rotationOffset = 0f;

    [Header("Kurt Sesleri")]
    public AudioSource wolfAudio;
    public AudioClip growlSound;
    public AudioClip attackSound;
    public AudioClip battleIdleSound;

    [Range(0f, 1f)]
    public float growlVolume = 0.85f;

    [Range(0f, 1f)]
    public float attackVolume = 1f;

    [Range(0f, 1f)]
    public float idleVolume = 0.25f;

    private Animator wolfAnimator;

    private PlayerEnergy playerEnergy;
    private PlayerController playerController;
    private DialogueManager dialogueManager;
    private ForestHeart forestHeart;

    private float remainingTime;
    private bool hasTriggered = false;

    private Vector3 wolfSpawnPosition;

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
            wolfAnimator =
                wolfVisual.GetComponentInChildren<Animator>(true);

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

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0)
        {
            StartEncounter();
        }
    }

    void StartEncounter()
    {
        hasTriggered = true;

        FreezePlayer();

        StartCoroutine(AttackSequence());
    }

    IEnumerator AttackSequence()
    {
        if (wolfVisual != null)
        {
            Transform player = playerController.transform;

            Vector3 forward = player.forward;
            forward.y = 0f;
            forward.Normalize();

            wolfSpawnPosition = GetGroundPosition(
                player.position + forward * spawnDistance
            );

            Vector3 targetPosition = GetGroundPosition(
                player.position + forward * attackDistance
            );

            wolfVisual.transform.position =
                wolfSpawnPosition;

            FacePosition(player.position);

            wolfVisual.SetActive(true);

            PlayAnimation("run");

            PlayWolfSound(
                growlSound, growlVolume, false
            );

            while (Vector3.Distance(
                wolfVisual.transform.position,
                targetPosition) > 0.15f)
            {
                wolfVisual.transform.position =
                    Vector3.MoveTowards(
                        wolfVisual.transform.position,
                        targetPosition,
                        runSpeed * Time.deltaTime
                    );

                yield return null;
            }

            FacePosition(player.position);

            PlayAnimation("attack1");

            PlayWolfSound(
                attackSound, attackVolume, false
            );

            yield return new WaitForSeconds(
                attackDuration
            );

            PlayAnimation("battleidle");

            PlayWolfSound(
                battleIdleSound, idleVolume, true
            );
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
        FreezePlayer();

        StartCoroutine(LeaveSequence(success));
    }

    IEnumerator LeaveSequence(bool success)
    {
        if (wolfVisual != null)
        {
            StopWolfSound();

            if (!success)
            {
                PlayAnimation("attack1");

                PlayWolfSound(
                    attackSound, attackVolume, false
                );

                yield return new WaitForSeconds(
                    attackDuration
                );
            }

            StopWolfSound();

            FacePosition(wolfSpawnPosition);

            PlayAnimation("run");

            while (Vector3.Distance(
                wolfVisual.transform.position,
                wolfSpawnPosition) > 0.15f)
            {
                wolfVisual.transform.position =
                    Vector3.MoveTowards(
                        wolfVisual.transform.position,
                        wolfSpawnPosition,
                        runSpeed * Time.deltaTime
                    );

                yield return null;
            }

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

    void PlayAnimation(string animationName)
    {
        if (wolfAnimator != null)
        {
            wolfAnimator.Play(
                animationName, 0, 0f
            );
        }
    }

    void PlayWolfSound(
        AudioClip clip,
        float volume,
        bool loop)
    {
        if (wolfAudio == null)
            return;

        wolfAudio.Stop();

        if (clip == null)
            return;

        wolfAudio.clip = clip;
        wolfAudio.volume = volume;
        wolfAudio.loop = loop;

        wolfAudio.Play();
    }

    void StopWolfSound()
    {
        if (wolfAudio != null)
        {
            wolfAudio.Stop();
            wolfAudio.loop = false;
        }
    }

    void FacePosition(Vector3 position)
    {
        Vector3 direction =
            position - wolfVisual.transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            wolfVisual.transform.rotation =
                Quaternion.LookRotation(direction) *
                Quaternion.Euler(
                    0f, rotationOffset, 0f
                );
        }
    }

    Vector3 GetGroundPosition(Vector3 position)
    {
        Vector3 rayOrigin =
            position + Vector3.up * 5f;

        RaycastHit[] hits = Physics.RaycastAll(
            rayOrigin,
            Vector3.down,
            20f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(
                playerController.transform))
                continue;

            if (wolfVisual != null &&
                hit.transform.IsChildOf(
                    wolfVisual.transform))
                continue;

            if (hit.normal.y < 0.5f)
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;

                position.y =
                    hit.point.y + wolfGroundOffset;
            }
        }

        return position;
    }

    void FreezePlayer()
    {
        playerController.enabled = false;

        Rigidbody rb =
            playerController.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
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

        return new Vector3(8f, 1f, 8f);
    }

    void RestorePlayer()
    {
        playerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}