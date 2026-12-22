using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public GameObject dialoguePanel;
    public TMP_Text npcMessageText;
    public TMP_InputField playerInput;

    public PlayerController playerController;
    public ForestSpirit forestSpirit;
    public LLMClient llmClient;
    public VoiceClient voiceClient;

    private bool introductionCompleted = false;
    private bool isWaiting = false;
    private bool isRejected = false;

    private System.Action onNarrationFinished;
    private Coroutine pendingTransition;

    void Start()
    {
        if (voiceClient == null)
        {
            voiceClient =
                forestSpirit.GetComponent<VoiceClient>();
        }

        forestSpirit.isFollowing = false;

        OpenDialogue(
            "Yabancý... Bu ormana neden geldin?"
        );
    }

    void Update()
    {
        if (!introductionCompleted || isRejected || isWaiting)
            return;

        if (Keyboard.current == null)
            return;

        if (!dialoguePanel.activeSelf &&
            playerController.enabled &&
            Keyboard.current.tKey.wasPressedThisFrame)
        {
            OpenDialogue("Seni dinliyorum, yolcu.");
        }

        if (dialoguePanel.activeSelf &&
            playerInput.interactable &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseDialogue();
        }
    }

    public void OpenDialogue(string message)
    {
        CancelTransition();

        dialoguePanel.SetActive(true);

        playerInput.gameObject.SetActive(true);

        dialoguePanel.transform.Find("SendButton")
            ?.gameObject.SetActive(true);

        npcMessageText.text = message;
        playerInput.text = "";
        playerInput.interactable = true;

        playerController.enabled = false;

        Rigidbody rb =
            playerController.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Speak(message);
    }

    public void ShowNarration(
        string message,
        System.Action callback)
    {
        onNarrationFinished = callback;

        OpenDialogue(message);

        playerInput.interactable = false;
        playerInput.gameObject.SetActive(false);

        dialoguePanel.transform.Find("SendButton")
            ?.gameObject.SetActive(false);

        pendingTransition = StartCoroutine(
            WaitForVoice(8f, FinishNarration)
        );
    }

    void FinishNarration()
    {
        dialoguePanel.SetActive(false);

        playerInput.interactable = true;

        System.Action callback = onNarrationFinished;

        onNarrationFinished = null;

        if (callback != null)
        {
            callback.Invoke();
        }
        else
        {
            CloseDialogue();
        }
    }

    public void SendMessage()
    {
        if (isWaiting || isRejected ||
            !dialoguePanel.activeSelf ||
            !playerInput.interactable)
            return;

        string answer = playerInput.text.Trim();

        if (string.IsNullOrEmpty(answer))
            return;

        if (voiceClient != null)
        {
            voiceClient.StopSpeaking();
        }

        isWaiting = true;
        playerInput.interactable = false;

        npcMessageText.text = "Ormanýn ruhu düþünüyor...";

        string mode = introductionCompleted
            ? "conversation"
            : "introduction";

        StartCoroutine(
            llmClient.SendChat(
                answer, OnLLMResponse, mode
            )
        );
    }

    void OnLLMResponse(LLMClient.ChatResponse response)
    {
        isWaiting = false;
        playerInput.interactable = true;

        if (response == null ||
            string.IsNullOrWhiteSpace(response.message))
        {
            npcMessageText.text =
                "Baðlantý kurulamadý. Tekrar dene.";

            return;
        }

        npcMessageText.text = response.message;
        playerInput.text = "";

        forestSpirit.SetEmotion(response.emotion);

        Speak(response.message);

        Debug.Log("Duygu: " + response.emotion);
        Debug.Log("Karar: " + response.decision);

        if (response.decision == "reject")
        {
            isRejected = true;
            playerInput.interactable = false;

            pendingTransition = StartCoroutine(
                WaitForVoice(5f, RestartGame)
            );

            return;
        }

        if (!introductionCompleted)
        {
            if (response.decision == "accept")
            {
                introductionCompleted = true;
                playerInput.interactable = false;

                pendingTransition = StartCoroutine(
                    WaitForVoice(10f, CloseDialogue)
                );
            }
        }
    }

    void Speak(string message)
    {
        if (voiceClient != null)
        {
            voiceClient.Speak(message);
        }
    }

    IEnumerator WaitForVoice(
        float minimumTime,
        System.Action callback)
    {
        float elapsedTime = 0f;

        while (
            elapsedTime < minimumTime ||
            (voiceClient != null && voiceClient.IsSpeaking)
        )
        {
            elapsedTime += Time.unscaledDeltaTime;

            yield return null;
        }

        pendingTransition = null;

        callback?.Invoke();
    }

    void CancelTransition()
    {
        if (pendingTransition != null)
        {
            StopCoroutine(pendingTransition);
            pendingTransition = null;
        }
    }

    public void CloseDialogue()
    {
        CancelTransition();

        if (voiceClient != null)
        {
            voiceClient.StopSpeaking();
        }

        dialoguePanel.SetActive(false);

        playerController.enabled = true;
        forestSpirit.isFollowing = true;

        playerInput.interactable = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void RestartGame()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
}