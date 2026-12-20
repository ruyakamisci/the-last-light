using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System;

public class BlockPuzzle : PuzzleBase
{
    private const int Size = 7;

    private string[] level =
    {
        "#######",
        "#.BPT.#",
        "#.#.#.#",
        "#.....#",
        "#BB#.T#",
        "#T....#",
        "#######"
    };

    private char[,] board = new char[Size, Size];
    private bool[,] blocks = new bool[Size, Size];

    private Image[,] cells = new Image[Size, Size];
    private TMP_Text[,] labels = new TMP_Text[Size, Size];

    private int playerRow;
    private int playerCol;
    private int moves;

    private TMP_Text statusText;

    private bool initialized = false;
    private bool isOpen = false;
    private bool solved = false;

    private Action<bool> onFinished;

    public override void OpenPuzzle(Action<bool> callback)
    {
        if (isOpen)
            return;

        isOpen = true;
        onFinished = callback;

        gameObject.SetActive(true);

        if (!initialized)
        {
            CreateInterface();
            initialized = true;
        }

        ResetPuzzle();
    }

    void Update()
    {
        if (!isOpen || solved || Keyboard.current == null)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            ClosePuzzle(false);
            return;
        }

        if (keyboard.rKey.wasPressedThisFrame)
        {
            ResetPuzzle();
            return;
        }

        if (keyboard.wKey.wasPressedThisFrame ||
            keyboard.upArrowKey.wasPressedThisFrame)
        {
            Move(-1, 0);
        }
        else if (keyboard.sKey.wasPressedThisFrame ||
                 keyboard.downArrowKey.wasPressedThisFrame)
        {
            Move(1, 0);
        }
        else if (keyboard.aKey.wasPressedThisFrame ||
                 keyboard.leftArrowKey.wasPressedThisFrame)
        {
            Move(0, -1);
        }
        else if (keyboard.dKey.wasPressedThisFrame ||
                 keyboard.rightArrowKey.wasPressedThisFrame)
        {
            Move(0, 1);
        }
    }

    void CreateInterface()
    {
        CreateText(
            transform,
            "Mühürlü Geçit",
            0, 280, 780, 45, 34
        );

        CreateText(
            transform,
            "Taþlarý hedeflere it. WASD: Hareket | R: Sýfýrla",
            0, 235, 800, 40, 21
        );

        GameObject grid = new GameObject(
            "BlockGrid",
            typeof(RectTransform),
            typeof(GridLayoutGroup)
        );

        grid.transform.SetParent(transform, false);

        RectTransform gridRect =
            grid.GetComponent<RectTransform>();

        gridRect.sizeDelta = new Vector2(444, 444);

        gridRect.anchoredPosition = new Vector2(0, -10);

        GridLayoutGroup layout =
            grid.GetComponent<GridLayoutGroup>();

        layout.cellSize = new Vector2(60, 60);
        layout.spacing = new Vector2(4, 4);

        layout.childAlignment = TextAnchor.MiddleCenter;

        layout.constraint =
            GridLayoutGroup.Constraint.FixedColumnCount;

        layout.constraintCount = Size;

        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                GameObject cell = new GameObject(
                    "Cell_" + r + "_" + c,
                    typeof(RectTransform),
                    typeof(Image)
                );

                cell.transform.SetParent(
                    grid.transform, false
                );

                cells[r, c] = cell.GetComponent<Image>();

                labels[r, c] = CreateText(
                    cell.transform,
                    "", 0, 0, 60, 60, 17
                );
            }
        }

        statusText = CreateText(
            transform,
            "",
            0, -270, 780, 45, 24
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

    void ResetPuzzle()
    {
        solved = false;
        moves = 0;

        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                char tile = level[r][c];

                blocks[r, c] = tile == 'B';

                board[r, c] =
                    tile == '#' || tile == 'T'
                    ? tile
                    : '.';

                if (tile == 'P')
                {
                    playerRow = r;
                    playerCol = c;
                }
            }
        }

        RefreshBoard();
    }

    bool IsWalkable(int r, int c)
    {
        if (r < 0 || r >= Size ||
            c < 0 || c >= Size)
            return false;

        return board[r, c] != '#';
    }

    void Move(int dr, int dc)
    {
        int nextRow = playerRow + dr;
        int nextCol = playerCol + dc;

        // Duvar kontrolü
        if (!IsWalkable(nextRow, nextCol))
            return;

        // Önümüzde taþ varsa itmeye çalýþ
        if (blocks[nextRow, nextCol])
        {
            int blockRow = nextRow + dr;
            int blockCol = nextCol + dc;

            if (!IsWalkable(blockRow, blockCol))
                return;

            if (blocks[blockRow, blockCol])
                return;

            blocks[nextRow, nextCol] = false;
            blocks[blockRow, blockCol] = true;
        }

        playerRow = nextRow;
        playerCol = nextCol;

        moves++;

        RefreshBoard();
        CheckWin();
    }

    void RefreshBoard()
    {
        int completedTargets = 0;

        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                cells[r, c].color =
                    new Color32(44, 58, 48, 255);

                labels[r, c].text = "";

                labels[r, c].color =
                    new Color32(235, 210, 160, 255);

                if (board[r, c] == '#')
                {
                    cells[r, c].color =
                        new Color32(90, 85, 77, 255);
                }

                if (board[r, c] == 'T')
                {
                    cells[r, c].color =
                        new Color32(92, 83, 47, 255);

                    labels[r, c].text = "HEDEF";
                    labels[r, c].fontSize = 13;
                }

                if (blocks[r, c])
                {
                    cells[r, c].color =
                        new Color32(141, 105, 63, 255);

                    labels[r, c].text = "TAÞ";
                    labels[r, c].fontSize = 18;

                    if (board[r, c] == 'T')
                    {
                        completedTargets++;

                        cells[r, c].color =
                            new Color32(86, 150, 90, 255);
                    }
                }

                if (r == playerRow && c == playerCol)
                {
                    cells[r, c].color =
                        new Color32(80, 190, 165, 255);

                    labels[r, c].text = "SEN";
                    labels[r, c].fontSize = 18;
                    labels[r, c].color = Color.black;
                }
            }
        }

        statusText.text =
            "Hedef: " + completedTargets +
            "/3     Hareket: " + moves;
    }

    void CheckWin()
    {
        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                if (board[r, c] == 'T' &&
                    !blocks[r, c])
                    return;
            }
        }

        solved = true;

        statusText.text = "Mühürlü geçit açýldý!";

        Debug.Log("Tas bulmacasi tamamlandi!");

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