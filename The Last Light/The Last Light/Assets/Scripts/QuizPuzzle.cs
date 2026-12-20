using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;

public class QuizPuzzle : PuzzleBase
{
    public enum QuizType
    {
        ForestLore,
        Chemistry
    }

    public QuizType quizType = QuizType.ForestLore;

    public int questionCount = 3;
    public bool retryOnWrong = true;

    private class Question
    {
        public string text;
        public string correct;
        public string wrong1;
        public string wrong2;

        public Question(
            string text,
            string correct,
            string wrong1,
            string wrong2)
        {
            this.text = text;
            this.correct = correct;
            this.wrong1 = wrong1;
            this.wrong2 = wrong2;
        }
    }

    private Question[] forestQuestions =
    {
        new Question(
            "Iþýða biçim kazandýran element hangisidir?",
            "Toprak", "Hava", "Ateþ"),

        new Question(
            "Iþýðý karanlýðýn izlerinden arýndýran element hangisidir?",
            "Su", "Toprak", "Ateþ"),

        new Question(
            "Iþýða hareket kazandýran element hangisidir?",
            "Hava", "Su", "Toprak"),

        new Question(
            "Dengelenmiþ ýþýðý uyandýran element hangisidir?",
            "Ateþ", "Su", "Hava"),

        new Question(
            "Kadim fenerin gücü kaç ýþýk özüne bölünmüþtür?",
            "Beþ", "Üç", "Yedi"),

        new Question(
            "Kadim simyanýn doðru element sýrasý nedir?",
            "Toprak, Su, Hava, Ateþ",
            "Su, Ateþ, Hava, Toprak",
            "Ateþ, Toprak, Su, Hava")
    };

    private Question[] chemistryQuestions =
    {
        new Question(
            "Gümüþün kimyasal sembolü nedir?",
            "Ag", "Au", "Al"),

        new Question(
            "Altýnýn atom numarasý kaçtýr?",
            "79", "47", "29"),

        new Question(
            "Katýnýn doðrudan gaz hâline geçmesine ne denir?",
            "Süblimleþme", "Yoðuþma", "Erime"),

        new Question(
            "Bir atomun elektron kaybetmesine ne denir?",
            "Yükseltgenme", "Ýndirgenme", "Yoðuþma"),

        new Question(
            "Atom numarasý hangi parçacýðýn sayýsýný belirtir?",
            "Proton", "Nötron", "Foton"),

        new Question(
            "Simyacýlarýn metalleri altýna dönüþtürmekle iliþkilendirdiði efsanevi madde nedir?",
            "Felsefe taþý", "Ay taþý", "Kehribar"),

        new Question(
            "Ayný elementin farklý nötron sayýsýna sahip atomlarýna ne denir?",
            "Ýzotop", "Ýyon", "Molekül")
    };

    private List<Question> selectedQuestions;

    private Button[] answerButtons = new Button[3];
    private TMP_Text[] answerTexts = new TMP_Text[3];

    private TMP_Text titleText;
    private TMP_Text questionText;
    private TMP_Text statusText;

    private int currentQuestion;
    private int correctIndex;

    private bool initialized = false;
    private bool isOpen = false;
    private bool acceptingInput = false;
    private bool finished = false;

    private Action<bool> onFinished;

    private Color normalColor =
        new Color32(81, 66, 46, 255);

    public override void OpenPuzzle(Action<bool> callback)
    {
        if (isOpen)
            return;

        isOpen = true;
        finished = false;

        onFinished = callback;

        gameObject.SetActive(true);

        if (!initialized)
        {
            CreateInterface();
            initialized = true;
        }

        titleText.text = quizType == QuizType.ForestLore
            ? "Kadim Simya Sýnavý"
            : "Muhafýzýn Sýnavý";

        Question[] pool =
            quizType == QuizType.ForestLore
            ? forestQuestions
            : chemistryQuestions;

        selectedQuestions = new List<Question>(pool);

        Shuffle(selectedQuestions);

        int count = Mathf.Clamp(
            questionCount, 1, pool.Length
        );

        selectedQuestions.RemoveRange(
            count,
            selectedQuestions.Count - count
        );

        currentQuestion = 0;

        ShowQuestion();
    }

    void Update()
    {
        if (isOpen && !finished &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePuzzle(false);
        }
    }

    void Shuffle<T>(IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            T temp = items[i];
            items[i] = items[j];
            items[j] = temp;
        }
    }

    void CreateInterface()
    {
        titleText = CreateText(
            transform,
            "", 0, 220, 820, 50, 34
        );

        questionText = CreateText(
            transform,
            "", 0, 130, 820, 105, 26
        );

        for (int i = 0; i < 3; i++)
        {
            GameObject obj = new GameObject(
                "Answer_" + i,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button)
            );

            obj.transform.SetParent(transform, false);

            RectTransform rect =
                obj.GetComponent<RectTransform>();

            rect.sizeDelta = new Vector2(740, 65);

            rect.anchoredPosition =
                new Vector2(0, 25 - i * 80);

            Button button = obj.GetComponent<Button>();

            button.targetGraphic = obj.GetComponent<Image>();

            button.transition = Selectable.Transition.None;

            answerButtons[i] = button;

            answerTexts[i] = CreateText(
                obj.transform,
                "", 0, 0, 700, 60, 24
            );

            int index = i;

            button.onClick.AddListener(
                () => SelectAnswer(index)
            );
        }

        statusText = CreateText(
            transform,
            "", 0, -225, 820, 45, 22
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
            "QuizText",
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

    void ShowQuestion()
    {
        Question question =
            selectedQuestions[currentQuestion];

        questionText.text = question.text;

        string[] answers =
        {
            question.correct,
            question.wrong1,
            question.wrong2
        };

        Shuffle(answers);

        for (int i = 0; i < 3; i++)
        {
            answerTexts[i].text =
                (char)('A' + i) + ". " + answers[i];

            answerButtons[i].image.color = normalColor;

            if (answers[i] == question.correct)
                correctIndex = i;
        }

        statusText.text =
            "Soru: " + (currentQuestion + 1) +
            "/" + selectedQuestions.Count;

        acceptingInput = true;
    }

    void SelectAnswer(int index)
    {
        if (!acceptingInput || finished)
            return;

        acceptingInput = false;

        if (index == correctIndex)
        {
            answerButtons[index].image.color =
                new Color32(66, 140, 75, 255);

            statusText.text = "Doðru cevap!";

            if (currentQuestion == selectedQuestions.Count - 1)
                finished = true;

            StartCoroutine(NextQuestion());
        }
        else
        {
            answerButtons[index].image.color =
                new Color32(160, 65, 55, 255);

            statusText.text = "Yanlýþ cevap!";

            if (!retryOnWrong)
                finished = true;

            StartCoroutine(WrongAnswer());
        }
    }

    IEnumerator NextQuestion()
    {
        yield return new WaitForSeconds(1.5f);

        currentQuestion++;

        if (currentQuestion >= selectedQuestions.Count)
        {
            statusText.text = "Sýnav baþarýyla tamamlandý!";

            yield return new WaitForSeconds(1.5f);

            ClosePuzzle(true);
        }
        else
        {
            ShowQuestion();
        }
    }

    IEnumerator WrongAnswer()
    {
        if (retryOnWrong)
        {
            statusText.text =
                "Yanlýþ cevap! Yeni soru hazýrlanýyor...";
        }

        yield return new WaitForSeconds(1.5f);

        if (retryOnWrong)
        {
            Question[] pool =
                quizType == QuizType.ForestLore
                ? forestQuestions
                : chemistryQuestions;

            List<Question> alternatives =
                new List<Question>();

            foreach (Question question in pool)
            {
                if (!selectedQuestions.Contains(question))
                {
                    alternatives.Add(question);
                }
            }

            if (alternatives.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(
                    0, alternatives.Count
                );

                selectedQuestions[currentQuestion] =
                    alternatives[randomIndex];
            }

            ShowQuestion();
        }
        else
        {
            ClosePuzzle(false);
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