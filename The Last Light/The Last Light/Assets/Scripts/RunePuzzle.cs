using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System;

public class RunePuzzle : PuzzleBase
{
    private string[] initialOrder =
    {
        "Güneþ", "Kök", "Ay",
        "Damla", "Yaprak", "Yýldýz"
    };

    private string[] correctOrder =
    {
        "Yaprak", "Ay", "Yýldýz",
        "Kök", "Damla", "Güneþ"
    };

    private string[] currentOrder;

    private Button[] runeButtons = new Button[6];
    private TMP_Text[] runeTexts = new TMP_Text[6];

    private TMP_Text statusText;

    private int selectedIndex = -1;

    private bool initialized = false;
    private bool isOpen = false;
    private bool solved = false;

    private Action<bool> onFinished;

    private Color normalColor =
        new Color32(81, 66, 46, 255);

    private Color selectedColor =
        new Color32(166, 126, 55, 255);

    public override void OpenPuzzle(Action<bool> callback)
    {
        if (isOpen)
            return;

        isOpen = true;
        solved = false;
        selectedIndex = -1;

        onFinished = callback;

        gameObject.SetActive(true);

        if (!initialized)
        {
            CreateInterface();
            initialized = true;
        }

        currentOrder = (string[])initialOrder.Clone();

        statusText.text =
            "Ýki sembole týklayarak yerlerini deðiþtir.";

        UpdateButtons();
    }

    void Update()
    {
        if (isOpen && !solved &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePuzzle(false);
        }
    }

    void CreateInterface()
    {
        CreateText(
            transform,
            "Kadim Kehanet",
            0, 260, 850, 50, 34
        );

        string clues =
            "Ay ile Güneþ arasýnda üç sembol bulunur.\n" +
            "Kök, Damla'nýn hemen solundadýr.\n" +
            "Yýldýz, Yaprak ile Güneþ arasýndadýr.\n" +
            "Damla uçlarda deðildir.\n" +
            "Ay, Kök'ten önce; Yaprak, Ay'dan önce gelir.\n" +
            "Yýldýz, Damla'dan önce gelir.";

        TMP_Text clueText = CreateText(
            transform,
            clues,
            0, 110, 850, 220, 25
        );

        clueText.alignment = TextAlignmentOptions.Left;

        // Altý sembol butonu oluþtur
        for (int i = 0; i < 6; i++)
        {
            float x = (i - 2.5f) * 145f;

            Button button = CreateButton(
                "Rune_" + i,
                x, -85, 135, 100
            );

            runeButtons[i] = button;

            runeTexts[i] = CreateText(
                button.transform,
                "",
                0, 0, 130, 90, 24
            );

            int index = i;

            button.onClick.AddListener(
                () => SelectRune(index)
            );
        }

        statusText = CreateText(
            transform,
            "",
            0, -165, 850, 45, 22
        );

        Button checkButton = CreateButton(
            "CheckButton",
            0, -240, 240, 60
        );

        CreateText(
            checkButton.transform,
            "Mührü Aç",
            0, 0, 230, 55, 24
        );

        checkButton.onClick.AddListener(CheckSolution);
    }

    TMP_Text CreateText(
        Transform parent,
        string content,
        float x, float y,
        float width, float height,
        int fontSize)
    {
        GameObject obj = new GameObject(
            "PuzzleText",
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

        text.color = new Color32(235, 210, 160, 255);

        text.raycastTarget = false;

        return text;
    }

    Button CreateButton(
        string objectName,
        float x, float y,
        float width, float height)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        obj.transform.SetParent(transform, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(width, height);

        rect.anchoredPosition = new Vector2(x, y);

        Image image = obj.GetComponent<Image>();

        image.color = normalColor;

        Button button = obj.GetComponent<Button>();

        button.targetGraphic = image;

        button.transition = Selectable.Transition.None;

        return button;
    }

    void SelectRune(int index)
    {
        if (solved)
            return;

        if (selectedIndex == -1)
        {
            selectedIndex = index;
        }
        else if (selectedIndex == index)
        {
            selectedIndex = -1;
        }
        else
        {
            // Ýki sembolün yerini deðiþtir
            string temp = currentOrder[selectedIndex];

            currentOrder[selectedIndex] =
                currentOrder[index];

            currentOrder[index] = temp;

            selectedIndex = -1;
        }

        UpdateButtons();
    }

    void UpdateButtons()
    {
        for (int i = 0; i < 6; i++)
        {
            runeTexts[i].text = currentOrder[i];

            runeButtons[i].image.color =
                i == selectedIndex
                ? selectedColor
                : normalColor;
        }
    }

    void CheckSolution()
    {
        if (solved)
            return;

        for (int i = 0; i < correctOrder.Length; i++)
        {
            if (currentOrder[i] != correctOrder[i])
            {
                statusText.text =
                    "Kehanet henüz tamamlanmadý. Tekrar düþün.";

                return;
            }
        }

        solved = true;

        statusText.text = "Kadim kehanet gerçekleþti!";

        Debug.Log("Sembol bulmacasi tamamlandi!");

        Invoke(nameof(FinishPuzzle), 2f);
    }

    void FinishPuzzle()
    {
        ClosePuzzle(true);
    }

    void ClosePuzzle(bool success)
    {
        if (!isOpen)
            return;

        isOpen = false;

        Action<bool> callback = onFinished;

        onFinished = null;

        gameObject.SetActive(false);

        callback?.Invoke(success);
    }
}