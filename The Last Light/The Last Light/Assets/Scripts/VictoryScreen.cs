using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class VictoryScreen : MonoBehaviour
{
    private bool initialized = false;

    public void ShowVictory()
    {
        gameObject.SetActive(true);

        if (!initialized)
        {
            CreateInterface();

            initialized = true;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CreateInterface()
    {
        CreateText(
            transform,
            "Iþýk Geri Döndü",
            0, 180, 1000, 100, 64
        );

        CreateText(
            transform,
            "5 / 5 Iþýk Özü",
            0, 75, 800, 60, 34
        );

        CreateText(
            transform,
            "Orman artýk karanlýðýn esiri deðil.\n" +
            "Senin sayende yeniden hayat buldu, yolcu.",
            0, -20, 1000, 130, 28
        );

        GameObject buttonObject = new GameObject(
            "RestartButton",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(transform, false);

        RectTransform rect =
            buttonObject.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(300, 70);

        rect.anchoredPosition = new Vector2(0, -180);

        Image image = buttonObject.GetComponent<Image>();

        image.color = new Color32(145, 114, 63, 255);

        Button button = buttonObject.GetComponent<Button>();

        button.targetGraphic = image;

        button.onClick.AddListener(RestartGame);

        CreateText(
            buttonObject.transform,
            "Yeniden Oyna",
            0, 0, 290, 60, 27
        );
    }

    void CreateText(
        Transform parent,
        string content,
        float x, float y,
        float width, float height,
        int fontSize)
    {
        GameObject obj = new GameObject(
            "VictoryText",
            typeof(RectTransform)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);

        TextMeshProUGUI text =
            obj.AddComponent<TextMeshProUGUI>();

        text.text = content;
        text.fontSize = fontSize;

        text.alignment = TextAlignmentOptions.Center;

        text.color = new Color32(243, 209, 138, 255);

        text.raycastTarget = false;
    }

    void RestartGame()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
}