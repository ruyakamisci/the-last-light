using UnityEngine;
using System.Collections;

public class WolfEncounter : MonoBehaviour
{
    public QuizPuzzle wolfQuiz;
    public GameObject wolfVisual;
    public Transform[] respawnPoints;

    public float minDelay = 12f;
    public float maxDelay = 25f;

    [Header("Tekrarlanan Kurt Karsilasmalari")]
    [Min(1)] public int maxEncounters = 3;
    [Min(0f)] public float repeatMinDelay = 60f;
    [Min(0f)] public float repeatMaxDelay = 120f;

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

    [Header("Saldiri Fizigi")]
    public float firstAttackForce = 1.8f;
    public float penaltyAttackForce = 3.5f;
    public float impactDelay = 0.35f;
    public float knockbackDuration = 0.25f;

    private Animator wolfAnimator;

    private PlayerEnergy playerEnergy;
    private PlayerController playerController;
    private Rigidbody playerRigidbody;
    private DialogueManager dialogueManager;
    private ForestHeart forestHeart;
    private ForestSafety safety;

    private float remainingTime;
    private bool hasTriggered = false;
    private int encountersStarted = 0;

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

            safety = playerEnergy.GetComponent<ForestSafety>();
            playerRigidbody =
                playerEnergy.GetComponent<Rigidbody>();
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

        remainingTime = Random.Range(minDelay, maxDelay);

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
            encountersStarted >= maxEncounters ||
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
        encountersStarted++;

        Debug.Log($"Kurt karsilasmasi: {encountersStarted}/{maxEncounters}");

        FreezePlayer();

        if (safety) safety.RememberPosition();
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

            wolfVisual.transform.position = wolfSpawnPosition;

            FacePosition(player.position);

            wolfVisual.SetActive(true);

            PlayAnimation("run");

            PlayWolfSound(
                growlSound, growlVolume, false
            );

            yield return MoveWolfAlongGround(targetPosition);

            FacePosition(player.position);

            yield return PerformAttack(firstAttackForce);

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
                FacePosition(
                    playerController.transform.position
                );

                yield return PerformAttack(penaltyAttackForce);
            }

            StopWolfSound();

            FacePosition(wolfSpawnPosition);

            PlayAnimation("run");

            yield return MoveWolfAlongGround(wolfSpawnPosition);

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
            bool lost = TryRespawnPosition(out var position) &&
                playerEnergy.LoseRandomEssence(position);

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

    IEnumerator PerformAttack(float force)
    {
        PlayAnimation("attack1");

        PlayWolfSound(
            attackSound, attackVolume, false
        );

        float hitTime = Mathf.Clamp(
            impactDelay, 0f, attackDuration
        );

        yield return new WaitForSeconds(hitTime);

        if (playerController.playerCamera != null)
        {
            StartCoroutine(
                CameraShake.Shake(
                    playerController.playerCamera,
                    0.30f,
                    force == penaltyAttackForce ? 0.12f : 0.08f
                )
            );
        }

        StartCoroutine(
            DamageFlash.Play(
                0.65f,
                force == penaltyAttackForce ? 0.85f : 0.55f
            )
        );

        float pushTime = Mathf.Clamp(
            knockbackDuration,
            0f,
            attackDuration - hitTime
        );

        yield return Knockback(force, pushTime);

        float remainingAttackTime =
            attackDuration - hitTime - pushTime;

        if (remainingAttackTime > 0f)
        {
            yield return new WaitForSeconds(
                remainingAttackTime
            );
        }
    }

    // Itme tam guclu baslar ve sure sonunda yumusakca sifira iner.
    IEnumerator Knockback(float force, float duration)
    {
        if (playerRigidbody == null ||
            playerRigidbody.isKinematic ||
            wolfVisual == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        Vector3 direction =
            playerController.transform.position -
            wolfVisual.transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = -playerController.transform.forward;
        }

        direction.Normalize();

        for (float elapsed = 0f;
            elapsed < duration;
            elapsed += Time.fixedDeltaTime)
        {
            float t = elapsed / duration;
            float speed = Mathf.Min(
                force * (1f - t * t),
                ClearDistance(direction, force * Time.fixedDeltaTime) /
                    Time.fixedDeltaTime
            );
            Vector3 push = direction * speed;

            playerRigidbody.linearVelocity = new Vector3(
                push.x,
                playerRigidbody.linearVelocity.y,
                push.z
            );

            yield return new WaitForFixedUpdate();
        }

        StopKnockback();
    }

    // Oyuncu engele yapismadan, kucuk bir bosluk birakarak durur.
    float ClearDistance(Vector3 direction, float distance)
    {
        const float gap = 0.1f;

        foreach (RaycastHit hit in playerRigidbody.SweepTestAll(
            direction, distance + gap, QueryTriggerInteraction.Ignore))
        {
            // Zemin ve hafif egimler engel sayilmaz.
            if (hit.normal.y < 0.5f)
                distance = Mathf.Min(distance, hit.distance - gap);
        }

        return Mathf.Max(0f, distance);
    }

    void StopKnockback()
    {
        if (playerRigidbody == null ||
            playerRigidbody.isKinematic)
            return;

        Vector3 velocity = playerRigidbody.linearVelocity;

        playerRigidbody.linearVelocity = new Vector3(
            0f,
            velocity.y,
            0f
        );
    }

    void PlayAnimation(string animationName)
    {
        if (wolfAnimator != null)
        {
            wolfAnimator.Play(animationName, 0, 0f);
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
        wolfAudio.volume = volume * ForestSound.Wolf;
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
                Quaternion.Euler(0f, rotationOffset, 0f);
        }
    }

    IEnumerator MoveWolfAlongGround(Vector3 target)
    {
        while (true)
        {
            Vector3 current = wolfVisual.transform.position;
            Vector3 horizontalTarget = new Vector3(
                target.x, current.y, target.z
            );

            if (Vector3.Distance(current, horizontalTarget) <= 0.15f)
            {
                wolfVisual.transform.position =
                    GetGroundPosition(horizontalTarget);
                yield break;
            }

            Vector3 nextPosition = Vector3.MoveTowards(
                current,
                horizontalTarget,
                Mathf.Max(0.1f, runSpeed) * Time.deltaTime
            );

            wolfVisual.transform.position =
                GetGroundPosition(nextPosition);

            yield return null;
        }
    }

    readonly RaycastHit[] groundHits = new RaycastHit[16];

    Vector3 GetGroundPosition(Vector3 position)
    {
        Vector3 rayOrigin = position + Vector3.up * 5f;

        int count = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, groundHits,
            20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        RaycastHit[] hits = groundHits;
        // A full buffer might omit the nearest valid hit in dense scenery.
        if (count == hits.Length)
        {
            hits = Physics.RaycastAll(rayOrigin, Vector3.down, 20f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }

        float closestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.transform.IsChildOf(
                playerController.transform))
                continue;

            if (wolfVisual != null &&
                hit.transform.IsChildOf(wolfVisual.transform))
                continue;

            if (hit.normal.y < 0.5f)
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;

                position.y = hit.point.y + wolfGroundOffset;
            }
        }

        return position;
    }

    void FreezePlayer()
    {
        playerController.enabled = false;

        if (playerRigidbody != null)
        {
            playerRigidbody.linearVelocity = Vector3.zero;
        }
    }

    bool TryRespawnPosition(out Vector3 point)
    {
        if (safety) return safety.TryRecovery(respawnPoints, out point);

        // Preserve SampleScene's existing respawn setup.
        if (respawnPoints != null &&
            respawnPoints.Length > 0)
        {
            int index = Random.Range(0, respawnPoints.Length);

            if (respawnPoints[index] != null)
            {
                point = respawnPoints[index].position;
                return true;
            }
        }

        point = new Vector3(8f, 1f, 8f);
        return true;
    }

    void RestorePlayer()
    {
        if (safety)
        {
            // Konum duzeltilse bile oyuncunun bakis yonu korunur.
            Quaternion facing = playerRigidbody.rotation;
            Quaternion look = playerController.playerCamera.localRotation;

            safety.CheckAfterAttack();

            playerRigidbody.rotation = facing;
            playerController.transform.rotation = facing;
            playerController.playerCamera.localRotation = look;
        }

        hasTriggered = false;

        if (encountersStarted < maxEncounters)
        {
            float min = Mathf.Max(0f, Mathf.Min(repeatMinDelay, repeatMaxDelay));
            float max = Mathf.Max(min, Mathf.Max(repeatMinDelay, repeatMaxDelay));
            remainingTime = Random.Range(min, max);
        }

        playerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}