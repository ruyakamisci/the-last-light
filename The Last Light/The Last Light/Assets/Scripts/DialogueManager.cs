
using UnityEngine;
using UnityEngine.SceneManagement;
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

    void Start()
    {
        forestSpirit.isFollowing = false;

        OpenDialogue(
            "Yabancý... Bu ormana neden geldin?"
        );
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

    public void SendMessage()
    {
        if (isWaiting || introductionCompleted || isRejected)
            return;

        string answer = playerInput.text.Trim();

        if (string.IsNullOrEmpty(answer))
            return;

        isWaiting = true;
        playerInput.interactable = false;

        npcMessageText.text = "Ormanýn ruhu düþünüyor...";

        StartCoroutine(
            llmClient.SendChat(answer, OnLLMResponse)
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

        Debug.Log("Duygu: " + response.emotion);
        Debug.Log("Karar: " + response.decision);

        forestSpirit.SetEmotion(response.emotion);

        switch (response.decision)
        {
            case "accept":

                introductionCompleted = true;
                playerInput.interactable = false;

                Invoke(nameof(CloseDialogue), 10f);
                break;

            case "question":

                playerInput.interactable = true;
                break;

            case "reject":

                isRejected = true;
                playerInput.interactable = false;

                Invoke(nameof(RestartGame), 5f);
                break;

            default:

                npcMessageText.text =
                    "Seni anlayamadým. Tekrar anlat.";
                break;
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
