using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static ForestUI;

// Ana menü ile NPC girişi arasındaki üç sayfalık resimli kitap.
// Resimler: Resources/UI/Story/Page1, Page2, Page3. Eksik sayfa yalnızca metniyle gösterilir.
// Anlatım: Resources/Audio/Story/Page1, Page2, Page3. Kayıtlıdır, oyun sırasında API çağrılmaz.
internal sealed class ForestStory
{
    // Metin resmin içindeyse ilgili satırı "" yapın.
    static readonly string[] Captions =
    {
        "Yüzyıllar boyunca orman, Kadim Ağaç'ın kalbindeki fenerin ışığıyla yaşadı.",
        "Karanlık yaklaşınca Ormanın Ruhu feneri söndürdü, ışığı beş öze ayırıp mühürledi.",
        "Mühürleri tek başına açamaz. Şimdi ormanın eşiğinde bir yolcu bekliyor."
    };

    static AudioSource narrator;

    internal static bool IsNarrating => narrator && narrator.isPlaying;

    readonly GameObject root;
    readonly RectTransform frame;
    readonly RawImage picture;
    readonly TMP_Text caption, number, nextLabel;
    readonly GameObject previous, ornament;
    readonly CanvasGroup fade;
    readonly Action finished;
    readonly Vector2 area = new Vector2(1200, 690);
    Texture2D current;
    int page;

    internal bool IsOpen => root.activeSelf;

    internal ForestStory(RectTransform canvas, Action finished)
    {
        this.finished = finished;
        var paper = Scroll(canvas, 1440, 1030);
        root = paper.parent.gameObject;
        root.name = "Hikâye kitabı";
        root.GetComponent<Image>().color = new Color32(17, 22, 16, 235);

        var content = Box(paper, "Sayfa", 0, 0);
        fade = content.gameObject.AddComponent<CanvasGroup>();
        frame = Panel(content, Gold, 0, 0, 0, 114).rectTransform;
        picture = Box(frame, "Resim", 0, 0).gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;

        ornament = Box(content, "Süsleme", 0, 0, 0, 190).gameObject;
        Panel(ornament.transform, Pine, 520, 2);
        Panel(ornament.transform, Pine, 30, 30).transform.localRotation = Quaternion.Euler(0, 0, 45);
        Panel(ornament.transform, Gold, 16, 16).transform.localRotation = Quaternion.Euler(0, 0, 45);

        caption = Text(content, "", 31, Ink, 0, -285, 1240, 90);
        caption.fontStyle = FontStyles.Italic;
        number = Text(paper, "", 22, Ink, 0, -345, 200, 34);

        previous = Action(paper, "Geri", -405, Back, 250).transform.parent.gameObject;
        Move(previous, -410);
        Move(Action(paper, "Atla", -405, Finish, 250).transform.parent.gameObject, 0);
        var next = Action(paper, "İleri", -405, Next, 300);
        Move(next.transform.parent.gameObject, 410);
        nextLabel = next.GetComponentInChildren<TMP_Text>();
        narrator = root.AddComponent<AudioSource>();
        narrator.playOnAwake = false;
        narrator.spatialBlend = 0;
        root.SetActive(false);
    }

    static void Move(GameObject button, float x) =>
        ((RectTransform)button.transform).anchoredPosition = new Vector2(x, -405);

    internal void Open()
    {
        root.SetActive(true);
        Show(0);
    }

    internal void Next()
    {
        if (page + 1 < Captions.Length) Show(page + 1);
        else Finish();
    }

    internal void Back()
    {
        if (page > 0) Show(page - 1);
    }

    internal void Finish()
    {
        if (!IsOpen) return;
        narrator.Stop(); // NPC girişi başlamadan önce.
        root.SetActive(false);
        Release();
        finished();
    }

    // Menüde oyun zamanı durduğu için geçiş gerçek zamanla ilerler.
    internal void Tick()
    {
        fade.alpha = Mathf.MoveTowards(fade.alpha, 1, Time.unscaledDeltaTime * 2.5f);
        narrator.volume = ForestSound.Voice;
    }

    void Show(int index)
    {
        Release();
        page = index;
        current = Resources.Load<Texture2D>("UI/Story/Page" + (index + 1));
        bool drawn = current;
        frame.gameObject.SetActive(drawn);
        ornament.SetActive(!drawn);
        if (drawn)
        {
            float scale = Mathf.Min(area.x / current.width, area.y / current.height);
            var size = new Vector2(current.width, current.height) * scale;
            picture.texture = current;
            picture.rectTransform.sizeDelta = size;
            frame.sizeDelta = size + Vector2.one * 8;
        }
        caption.text = Captions[index];
        caption.fontSize = drawn ? 31 : 42;
        caption.rectTransform.anchoredPosition = new Vector2(0, drawn ? -285 : 30);
        number.text = $"{index + 1} / {Captions.Length}";
        previous.SetActive(index > 0);
        nextLabel.text = index + 1 < Captions.Length ? "İleri" : "Ormana Gir";
        fade.alpha = 0;
        Narrate(index);
    }

    static void Narrate(int index)
    {
        narrator.Stop();
        narrator.clip = Resources.Load<AudioClip>("Audio/Story/Page" + (index + 1));
        narrator.volume = ForestSound.Voice;
        if (narrator.clip) narrator.Play();
    }

    void Release()
    {
        picture.texture = null;
        if (current) Resources.UnloadAsset(current);
        current = null;
    }
}
