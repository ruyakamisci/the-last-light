using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System;
using System.Collections;

public class MemoryPuzzle : PuzzleBase
{
    private const int Size = 5;

    private int[][] paths =
    {
        new int[] { 20, 21, 16, 17, 12, 7, 2 },

        new int[] { 20, 15, 16, 11, 12, 13, 8, 3, 4 },

        new int[] { 20, 21, 22, 17, 16, 11, 6,
                    7, 8, 13, 14, 9, 4 }
    };

    private Image[] cells = new Image[25];

    private TMP_Text statusText;
    private TMP_Text roundText;

    private int round;
    private int currentStep;

    private bool initialized = false;
    private bool isOpen = false;
    private bool acceptingInput = false;
    private bool solved = false;

    private Action<bool> onFinished;

    private Color normalColor =
        new Color32(44, 58, 48, 255);

    private Color lightColor =
        new Color32(255, 210, 108, 255);

    private Color playerColor =
        new Color32(117, 219, 189, 255);

    public override void OpenPuzzle(Action<bool> callback)
    {
        if (isOpen)
            return;

        isOpen = true;
        solved = false;

        round = 0;
        onFinished = callback;

        gameObject.SetActive(true);

        if (!initialized)
        {
            CreateInterface();
            initialized = true;
        }

        StartCoroutine(ShowPath());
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
            "Yankýlarýn Yolu",
            0, 270, 750, 50, 34
        );

        roundText = CreateText(
            transform,
            "",
            0, 220, 750, 40, 24
        );

        GameObject grid = new GameObject(
            "MemoryGrid",
            typeof(RectTransform),
            typeof(GridLayoutGroup)
        );

        grid.transform.SetParent(transform, false);

        RectTransform rect =
            grid.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(420, 420);
        rect.anchoredPosition = new Vector2(0, -10);

        GridLayoutGroup layout =
            grid.GetComponent<GridLayoutGroup>();

        layout.cellSize = new Vector2(80, 80);
        layout.spacing = new Vector2(5, 5);

        layout.childAlignment = TextAnchor.MiddleCenter;

        layout.constraint =
            GridLayoutGroup.Constraint.FixedColumnCount;

        layout.constraintCount = Size;

        for (int i = 0; i < Size * Size; i++)
        {
            GameObject cell = new GameObject(
                "MemoryCell_" + i,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button)
            );

            cell.transform.SetParent(grid.transform, false);

            Image image = cell.GetComponent<Image>();

            image.color = normalColor;

            cells[i] = image;

            Button button = cell.GetComponent<Button>();

            button.targetGraphic = image;

            button.transition = Selectable.Transition.None;

            int index = i;

            button.onClick.AddListener(
                () => SelectCell(index)
            );
        }

        statusText = CreateText(
            transform,
            "",
            0, -265, 750, 50, 22
        );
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

    void ClearBoard()
    {
        foreach (Image cell in cells)
        {
            cell.color = normalColor;
        }
    }

    IEnumerator ShowPath()
    {
        acceptingInput = false;

        currentStep = 1;

        ClearBoard();

        roundText.text = "Tur: " + (round + 1) + "/3";

        statusText.text =
            "Iþýðýn izini dikkatlice hatýrla...";

        yield return new WaitForSeconds(1.5f);

        int[] path = paths[round];

        // Tur ilerledikçe ýþýk daha hýzlý yanacak
        float flashDuration = 0.65f - round * 0.1f;

        foreach (int index in path)
        {
            cells[index].color = lightColor;

            yield return new WaitForSeconds(flashDuration);

            cells[index].color = normalColor;

            yield return new WaitForSeconds(0.15f);
        }

        ClearBoard();

        cells[path[0]].color = playerColor;

        statusText.text =
            "Þimdi ayný yolu sýrayla takip et.";

        acceptingInput = true;
    }

    void SelectCell(int index)
    {
        if (!acceptingInput || solved)
            return;

        int[] path = paths[round];

        if (index == path[currentStep])
        {
            cells[index].color = playerColor;

            currentStep++;

            if (currentStep >= path.Length)
            {
                acceptingInput = false;

                StartCoroutine(NextRound());
            }
        }
        else
        {
            acceptingInput = false;

            cells[index].color = Color.red;

            statusText.text =
                "Iþýðýn izini kaybettin. Tekrar dene.";

            StartCoroutine(RetryRound());
        }
    }

    IEnumerator RetryRound()
    {
        yield return new WaitForSeconds(1.5f);

        StartCoroutine(ShowPath());
    }

    IEnumerator NextRound()
    {
        statusText.text = "Doðru yolu buldun!";

        yield return new WaitForSeconds(1.5f);

        round++;

        if (round >= paths.Length)
        {
            solved = true;

            statusText.text =
                "Ormanýn yankýlarýný hatýrladýn!";

            Debug.Log("Hafiza bulmacasi tamamlandi!");

            yield return new WaitForSeconds(2f);

            ClosePuzzle(true);
        }
        else
        {
            StartCoroutine(ShowPath());
        }
    }

    void ClosePuzzle(bool success)
    {
        if (!isOpen)
            return;

        StopAllCoroutines();

        isOpen = false;
        acceptingInput = false;

        Action<bool> callback = onFinished;
        onFinished = null;

        gameObject.SetActive(false);

        callback?.Invoke(success);
    }
}