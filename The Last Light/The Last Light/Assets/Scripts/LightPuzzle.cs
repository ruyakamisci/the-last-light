using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class LightPuzzle : PuzzleBase
{
    public Transform puzzleGrid;

    private const int Size = 6;

    private char[,] board = new char[Size, Size];

    private TMP_Text[,] labels = new TMP_Text[Size, Size];
    private Image[,] cells = new Image[Size, Size];
    private Image[,,] beams = new Image[Size, Size, 4];

    private TMP_Text statusText;

    private bool solved = false;
    private bool initialized = false;
    private bool isOpen = false;

    private System.Action<bool> onFinished;

    private string[] level =
    {
        "#.\\./.",
        "....C\\",
        "S.\\#..",
        ".#/..#",
        ".T..\\.",
        "..#\\.."
    };

    // Yukarý, sað, aþaðý, sol
    private int[] rowDirection = { -1, 0, 1, 0 };
    private int[] colDirection = { 0, 1, 0, -1 };

    public override void OpenPuzzle(System.Action<bool> callback)
    {
        if (isOpen)
            return;

        isOpen = true;
        onFinished = callback;
        solved = false;

        gameObject.SetActive(true);

        if (!initialized)
        {
            CreateText("Kadim Iþýk Labirenti", 265, 32);

            statusText = CreateText(
                "Kristali ve hedefi aydýnlat.",
                -265, 22
            );

            CreateBoard();

            initialized = true;
        }

        // Bulmacayý baþlangýç durumuna döndür
        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                board[r, c] = level[r][c];
                UpdateCell(r, c);
            }
        }

        statusText.text = "Kristali ve hedefi aydýnlat.";

        TraceLight();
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

    TMP_Text CreateText(string content, float y, int size)
    {
        GameObject obj = new GameObject(
            "PuzzleText", typeof(RectTransform)
        );

        obj.transform.SetParent(transform, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(720, 45);
        rect.anchoredPosition = new Vector2(0, y);

        TextMeshProUGUI text =
            obj.AddComponent<TextMeshProUGUI>();

        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color32(235, 210, 160, 255);
        text.raycastTarget = false;

        return text;
    }

    void CreateBoard()
    {
        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                board[r, c] = level[r][c];

                GameObject cell = new GameObject(
                    "Cell_" + r + "_" + c,
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(Button)
                );

                cell.transform.SetParent(puzzleGrid, false);

                cells[r, c] = cell.GetComponent<Image>();

                for (int d = 0; d < 4; d++)
                {
                    CreateBeam(cell.transform, r, c, d);
                }

                GameObject label = new GameObject(
                    "Label", typeof(RectTransform)
                );

                label.transform.SetParent(cell.transform, false);

                RectTransform rect =
                    label.GetComponent<RectTransform>();

                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                TMP_Text text =
                    label.AddComponent<TextMeshProUGUI>();

                text.fontSize = 28;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;

                labels[r, c] = text;

                Button button = cell.GetComponent<Button>();

                button.transition = Selectable.Transition.None;

                int row = r;
                int col = c;

                button.onClick.AddListener(
                    () => RotateMirror(row, col)
                );

                UpdateCell(r, c);
            }
        }
    }

    void CreateBeam(Transform parent, int r, int c, int d)
    {
        GameObject obj = new GameObject(
            "Beam", typeof(RectTransform), typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        bool vertical = d == 0 || d == 2;

        rect.sizeDelta = vertical
            ? new Vector2(5, 38)
            : new Vector2(38, 5);

        rect.anchoredPosition = new Vector2(
            colDirection[d] * 19,
            -rowDirection[d] * 19
        );

        Image image = obj.GetComponent<Image>();

        image.color = new Color32(255, 210, 100, 255);
        image.raycastTarget = false;

        beams[r, c, d] = image;

        obj.SetActive(false);
    }

    void UpdateCell(int r, int c)
    {
        char tile = board[r, c];

        cells[r, c].color =
            new Color32(44, 58, 48, 255);

        labels[r, c].color = Color.white;
        labels[r, c].text = "";

        switch (tile)
        {
            case '#':
                cells[r, c].color =
                    new Color32(90, 85, 77, 255);
                break;

            case 'S':
                labels[r, c].text = ">";
                labels[r, c].color = Color.yellow;
                break;

            case 'C':
                labels[r, c].text = "K";
                break;

            case 'T':
                labels[r, c].text = "H";
                break;

            case '/':
            case '\\':
                labels[r, c].text = tile.ToString();
                labels[r, c].color = Color.cyan;
                break;
        }
    }

    void RotateMirror(int r, int c)
    {
        if (!isOpen || solved)
            return;

        if (board[r, c] == '/')
            board[r, c] = '\\';

        else if (board[r, c] == '\\')
            board[r, c] = '/';

        else
            return;

        UpdateCell(r, c);

        TraceLight();
    }

    void TraceLight()
    {
        // Önce eski ýþýnlarý temizle
        foreach (Image beam in beams)
            beam.gameObject.SetActive(false);

        UpdateCell(1, 4);
        UpdateCell(4, 1);

        bool crystalLit = false;

        bool[,,] visited =
            new bool[Size, Size, 4];

        // Iþýk kaynaðýnýn baþlangýç konumu
        int r = 2;
        int c = 0;
        int direction = 1;

        beams[r, c, direction]
            .gameObject.SetActive(true);

        while (true)
        {
            r += rowDirection[direction];
            c += colDirection[direction];

            // Haritanýn dýþýna çýkma kontrolü
            if (r < 0 || r >= Size ||
                c < 0 || c >= Size)
                break;

            // Engel kontrolü
            if (board[r, c] == '#')
                break;

            // Sonsuz döngü kontrolü
            if (visited[r, c, direction])
                break;

            visited[r, c, direction] = true;

            int incoming = (direction + 2) % 4;

            beams[r, c, incoming]
                .gameObject.SetActive(true);

            char tile = board[r, c];

            if (tile == 'C')
            {
                crystalLit = true;
                cells[r, c].color = Color.yellow;
            }

            if (tile == 'T')
            {
                cells[r, c].color = Color.yellow;

                if (crystalLit)
                {
                    solved = true;

                    statusText.text =
                        "Kadim mühür açýldý!";

                    Debug.Log(
                        "Isik bulmacasi tamamlandi!"
                    );

                    Invoke(nameof(FinishPuzzle), 2f);
                }

                break;
            }

            // Aynalara göre ýþýðýn yönünü deðiþtir
            if (tile == '/')
                direction = direction ^ 1;

            else if (tile == '\\')
                direction = 3 - direction;

            beams[r, c, direction]
                .gameObject.SetActive(true);
        }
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

        System.Action<bool> callback = onFinished;
        onFinished = null;

        gameObject.SetActive(false);

        callback?.Invoke(success);
    }
}