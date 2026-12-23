using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Orman, eldeki ve ağaca aktarılmış özlerin toplamıyla kademe kademe aydınlanır.
// Güneş, ortam ışığı, sis, gökyüzü ve Volume renkleri tek yerden, birlikte değişir.
public class ForestAtmosphere : MonoBehaviour
{
    [System.Serializable]
    public struct Mood
    {
        public string name;
        public Color sun;
        public float sunIntensity;
        public Color ambient, fog;
        public float fogDensity;
        public Color zenith, moon;
        [Header("Volume")]
        public float exposure, saturation;
        public Color filter, shadowTone, highlightTone;

        public static Mood Lerp(Mood a, Mood b, float t) => new Mood
        {
            name = b.name,
            sun = Color.Lerp(a.sun, b.sun, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            ambient = Color.Lerp(a.ambient, b.ambient, t),
            fog = Color.Lerp(a.fog, b.fog, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
            zenith = Color.Lerp(a.zenith, b.zenith, t),
            moon = Color.Lerp(a.moon, b.moon, t),
            exposure = Mathf.Lerp(a.exposure, b.exposure, t),
            saturation = Mathf.Lerp(a.saturation, b.saturation, t),
            filter = Color.Lerp(a.filter, b.filter, t),
            shadowTone = Color.Lerp(a.shadowTone, b.shadowTone, t),
            highlightTone = Color.Lerp(a.highlightTone, b.highlightTone, t)
        };
    }

    static readonly int Night = Shader.PropertyToID("_Night"), Day = Shader.PropertyToID("_Day"),
        Moon = Shader.PropertyToID("_Moon");

    public Light directionalLight;
    public ForestHeart forestHeart;
    public Camera playerCamera;

    [Tooltip("Sıra numarası toplam öz sayısıdır: 0 gece, son durum tamamlanmış orman.")]
    public Mood[] stages =
    {
        Stage("Karanlık gece", Rgb(142, 174, 218), .60f, Rgb(34, 47, 63), Rgb(14, 24, 35), .025f,
            Rgb(5, 11, 20), Rgb(150, 160, 178), .14f, -24, Rgb(208, 228, 252), Rgb(104, 118, 142), Rgb(122, 128, 138)),
        Stage("Dağılan karanlık", Rgb(152, 182, 222), .92f, Rgb(43, 58, 76), Rgb(28, 42, 56), .023f,
            Rgb(9, 16, 31), Rgb(184, 192, 202), .27f, -21, Rgb(215, 232, 252), Rgb(104, 119, 140), Rgb(124, 129, 136)),
        Stage("Ay ışığı", Rgb(176, 202, 240), 1.45f, Rgb(55, 70, 93), Rgb(48, 67, 86), .019f,
            Rgb(17, 29, 52), Rgb(232, 236, 236), .40f, -17, Rgb(226, 238, 253), Rgb(106, 120, 136), Rgb(128, 130, 132)),
        Stage("Sisli şafak", Rgb(238, 208, 190), 1.60f, Rgb(98, 98, 104), Rgb(138, 136, 136), .021f,
            Rgb(92, 104, 122), Rgb(236, 222, 206), .52f, -14, Rgb(250, 243, 240), Rgb(112, 120, 122), Rgb(142, 132, 118)),
        Stage("Gün doğumu", Rgb(255, 190, 128), 2.75f, Rgb(132, 108, 94), Rgb(232, 172, 126), .0115f,
            Rgb(132, 132, 140), Rgb(255, 226, 172), .72f, -6, Rgb(255, 241, 222), Rgb(112, 116, 112), Rgb(154, 136, 104)),
        Stage("Altın orman", Rgb(255, 212, 146), 3.20f, Rgb(162, 140, 112), Rgb(246, 212, 156), .0065f,
            Rgb(158, 178, 176), Rgb(255, 242, 206), .82f, 0, Rgb(255, 243, 230), Rgb(108, 118, 106), Rgb(156, 138, 98))
    };

    [Tooltip("Öz sayısı değişince ışığın yeni duruma geçme süresi (saniye).")]
    [Range(4, 6)] public float transitionSeconds = 5f;

    Mood current, from;
    int stage;
    float elapsed;
    bool changing;
    Material sky;
    ColorAdjustments grading;
    SplitToning toning;

    static Color Rgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    static Mood Stage(string name, Color sun, float sunIntensity, Color ambient, Color fog, float fogDensity,
        Color zenith, Color moon, float exposure, float saturation, Color filter, Color shadowTone,
        Color highlightTone) => new Mood
    {
        name = name, sun = sun, sunIntensity = sunIntensity, ambient = ambient, fog = fog,
        fogDensity = fogDensity, zenith = zenith, moon = moon, exposure = exposure, saturation = saturation,
        filter = filter, shadowTone = shadowTone, highlightTone = highlightTone
    };

    void Start()
    {
        if (directionalLight == null || forestHeart == null || playerCamera == null ||
            forestHeart.playerEnergy == null || stages == null || stages.Length == 0)
        {
            Debug.LogWarning("ForestAtmosphere: Referanslar eksik.");
            enabled = false;
            return;
        }
        // Proje dosyaları değişmesin diye gökyüzü ve Volume profilinin kopyalarıyla çalışır.
        if (RenderSettings.skybox && RenderSettings.skybox.HasProperty(Night))
            RenderSettings.skybox = sky = new Material(RenderSettings.skybox);
        FindGrading();
        stage = TargetStage();
        Apply(stages[stage]);
    }

    // Renkleri gerçekten belirleyen, en yüksek öncelikli genel Volume.
    void FindGrading()
    {
        Volume best = null;
        foreach (var volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (volume.isGlobal && volume.sharedProfile && volume.sharedProfile.Has<ColorAdjustments>() &&
                (!best || volume.priority > best.priority)) best = volume;
        if (!best) return;
        best.profile.TryGet(out grading);
        best.profile.TryGet(out toning);
    }

    // Aktarma toplamı değiştirmez; kurt öz çalınca toplam azalır.
    int TargetStage()
    {
        int total = forestHeart.playerEnergy.energy + forestHeart.depositedEssence;
        float share = Mathf.Clamp01(total / (float)Mathf.Max(1, forestHeart.requiredEssence));
        return Mathf.RoundToInt(share * (stages.Length - 1));
    }

    void Update()
    {
        int target = TargetStage();
        if (target != stage)
        {
            stage = target;
            from = current;
            elapsed = 0;
            changing = true;
        }
        if (!changing) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / transitionSeconds);
        Apply(Mood.Lerp(from, stages[stage], Mathf.SmoothStep(0, 1, t)));
        changing = t < 1;
    }

    void Apply(Mood mood)
    {
        current = mood;
        directionalLight.color = mood.sun;
        directionalLight.intensity = mood.sunIntensity;
        RenderSettings.ambientLight = mood.ambient;
        RenderSettings.fogColor = mood.fog; // Gökyüzü ufku da bu rengi izler.
        RenderSettings.fogDensity = mood.fogDensity;
        playerCamera.backgroundColor = mood.fog;
        if (sky)
        {
            sky.SetColor(Night, mood.zenith);
            sky.SetColor(Day, mood.zenith);
            sky.SetColor(Moon, mood.moon);
        }
        if (grading)
        {
            grading.postExposure.value = mood.exposure;
            grading.saturation.value = mood.saturation;
            grading.colorFilter.value = mood.filter;
        }
        if (toning)
        {
            toning.shadows.value = mood.shadowTone;
            toning.highlights.value = mood.highlightTone;
        }
    }

    void OnDestroy()
    {
        if (sky) Destroy(sky);
    }
}
