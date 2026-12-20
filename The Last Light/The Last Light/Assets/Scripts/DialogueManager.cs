using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public GameObject dialoguePanel;
    public TMP_Text npcMessageText;
    public TMP_InputField playerInput;

    public PlayerController playerController;
    public ForestSpirit forestSpirit;
    public LLMClient llmClient;

    private bool introductionCompleted = false;
    private bool isWaiting = false;
    private bool isRejected = false;

    private System.Action onNarrationFinished;

    void Start()
    {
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
        dialoguePanel.SetActive(true);

        npcMessageText.text = message;
        playerInput.text = "";
        playerInput.interactable = true;

        playerController.enabled = false;

        Rigidbody rb =
            playerController.GetComponent<Rigidbody>();

        rb.linearVelocity = Vector3.zero;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ShowNarration(
        string message,
        System.Action callback)
    {
        onNarrationFinished = callback;

        OpenDialogue(message);

        playerInput.interactable = false;

        Invoke(nameof(FinishNarration), 8f);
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

        Debug.Log("Duygu: " + response.emotion);
        Debug.Log("Karar: " + response.decision);

        if (response.decision == "reject")
        {
            isRejected = true;
            playerInput.interactable = false;

            Invoke(nameof(RestartGame), 5f);
            return;
        }

        if (!introductionCompleted)
        {
            if (response.decision == "accept")
            {
                introductionCompleted = true;
                playerInput.interactable = false;

                Invoke(nameof(CloseDialogue), 10f);
            }
        }
    }

    public void CloseDialogue()
    {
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