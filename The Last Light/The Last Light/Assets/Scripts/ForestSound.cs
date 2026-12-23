using UnityEngine;
using UnityEngine.UI;
using static ForestUI;

internal static class ForestSound
{
    enum Channel { Master, Music, Ambience, Wolf, Voice }
    static readonly string[] labels = { "Genel ses", "Müzik", "Ambiyans", "Kurt sesleri", "NPC konuşması" };
    static readonly float[] levels = new float[5];

    internal static float Music => levels[(int)Channel.Music];
    internal static float Ambience => levels[(int)Channel.Ambience];
    internal static float Wolf => levels[(int)Channel.Wolf];
    internal static float Voice => levels[(int)Channel.Voice];

    static string Key(int index) => "Forest.Volume." + (Channel)index;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        for (int i = 0; i < levels.Length; i++)
            levels[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(Key(i), 1f));
    }

    internal static GameObject Settings(Transform canvas, UnityEngine.Events.UnityAction back)
    {
        AudioListener.volume = levels[(int)Channel.Master];
        var paper = Scroll(canvas, 960, 810);
        Text(paper, "Ses Ayarları", 44, Ink, 0, 262).fontStyle = TMPro.FontStyles.Bold;
        for (int i = 0; i < levels.Length; i++)
            AddSlider(paper, i, 155 - 78*i);
        Action(paper, "Geri", -265, back, 300);
        paper.parent.gameObject.SetActive(false);
        return paper.parent.gameObject;
    }

    static void AddSlider(RectTransform paper, int i, float y)
    {
        Text(paper, labels[i], 26, Ink, -230, y, 230).alignment = TMPro.TextAlignmentOptions.Left;
        var value = Text(paper, "", 24, Ink, 307, y, 90);
        var track = Panel(paper, Color.clear, 350, 54, 75, y);
        track.raycastTarget = true;
        Panel(track.transform, Ink, 350, 12);
        var fill = Panel(track.transform, new Color32(120, 134, 107, 255), 0, -42);
        var handle = Panel(track.transform, Pine, 20, 0);
        Panel(handle.transform, Gold, 12, 29);
        var slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.SetValueWithoutNotify(levels[i]);
        value.text = Mathf.RoundToInt(levels[i] * 100) + "%";
        slider.onValueChanged.AddListener(v =>
        {
            levels[i] = v;
            PlayerPrefs.SetFloat(Key(i), v);
            if (i == (int)Channel.Master) AudioListener.volume = v;
            value.text = Mathf.RoundToInt(v * 100) + "%";
        });
    }
}
