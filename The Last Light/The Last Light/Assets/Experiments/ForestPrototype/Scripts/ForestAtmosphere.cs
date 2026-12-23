using UnityEngine;

// Orman, eldeki ve ağaca aktarılmış özlerin toplamıyla kademe kademe aydınlanır.
// Gece değerleri sahneden okunur: gece -> sisli şafak -> altın sabah.
public class ForestAtmosphere : MonoBehaviour
{
    [System.Serializable]
    public struct Mood
    {
        public Color sun, ambient, fog;
        public float sunIntensity, fogDensity;

        public static Mood Lerp(Mood a, Mood b, float t) => new Mood
        {
            sun = Color.Lerp(a.sun, b.sun, t),
            ambient = Color.Lerp(a.ambient, b.ambient, t),
            fog = Color.Lerp(a.fog, b.fog, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t)
        };
    }

    public Light directionalLight;
    public ForestHeart forestHeart;
    public Camera playerCamera;

    [Header("Üçüncü özde ulaşılan sisli şafak")]
    public Mood dawn = new Mood
    {
        sun = new Color32(226, 214, 184, 255), sunIntensity = 1f,
        ambient = new Color32(80, 88, 74, 255),
        fog = new Color32(104, 112, 90, 255), fogDensity = .015f
    };

    [Header("Beşinci özde ulaşılan altın sabah")]
    public Mood golden = new Mood
    {
        sun = new Color32(255, 214, 150, 255), sunIntensity = 1.65f,
        ambient = new Color32(124, 110, 82, 255),
        fog = new Color32(214, 180, 122, 255), fogDensity = .0075f
    };

    [Tooltip("Yeni bir özden sonra ışığın yerine oturma süresi (saniye).")]
    public float settleTime = 2.2f;

    const float DawnAt = .6f;
    Mood night;
    float progress, velocity;

    void Start()
    {
        if (directionalLight == null || forestHeart == null ||
            playerCamera == null || forestHeart.playerEnergy == null)
        {
            Debug.LogWarning("ForestAtmosphere: Referanslar eksik.");
            enabled = false;
            return;
        }
        night = new Mood
        {
            sun = directionalLight.color, sunIntensity = directionalLight.intensity,
            ambient = RenderSettings.ambientLight,
            fog = RenderSettings.fogColor, fogDensity = RenderSettings.fogDensity
        };
    }

    void Update()
    {
        int total = forestHeart.playerEnergy.energy + forestHeart.depositedEssence;
        float target = Mathf.Clamp01(total / (float)Mathf.Max(1, forestHeart.requiredEssence));
        if (progress == target) return;

        progress = Mathf.SmoothDamp(progress, target, ref velocity, settleTime);
        if (Mathf.Abs(progress - target) < .0005f)
        {
            progress = target;
            velocity = 0;
        }

        Mood mood = progress < DawnAt
            ? Mood.Lerp(night, dawn, progress / DawnAt)
            : Mood.Lerp(dawn, golden, (progress - DawnAt) / (1 - DawnAt));
        directionalLight.color = mood.sun;
        directionalLight.intensity = mood.sunIntensity;
        RenderSettings.ambientLight = mood.ambient;
        RenderSettings.fogColor = mood.fog; // Gökyüzü ufku da bu rengi izler.
        RenderSettings.fogDensity = mood.fogDensity;
        playerCamera.backgroundColor = mood.fog;
    }
}
