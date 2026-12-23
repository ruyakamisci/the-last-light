using UnityEngine;

// Yalnızca görsel: aktarılan her öz gövdedeki damarları ve ağacın ışığını biraz güçlendirir.
[DisallowMultipleComponent]
public sealed class AncientTreeGlow : MonoBehaviour
{
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    [SerializeField] ForestHeart heart;
    [SerializeField] Renderer veins;
    [SerializeField] Light canopy;
    [SerializeField] ParticleSystem motes;
    [ColorUsage(false, true)] [SerializeField] Color gold = new Color(1f, .74f, .36f);

    Material veinMaterial;
    float shown = -1f;

    public void Configure(ForestHeart source, Renderer veinRenderer, Light light,
        ParticleSystem particles)
    {
        heart = source;
        veins = veinRenderer;
        canopy = light;
        motes = particles;
    }

    void Start()
    {
        if (!heart || !veins || !canopy || !motes)
        {
            Debug.LogWarning("Kadim Ağaç ışıltı bağlantıları eksik.", this);
            enabled = false;
            return;
        }
        veinMaterial = veins.material;
    }

    void Update()
    {
        float target = Mathf.Clamp01(heart.depositedEssence / (float)Mathf.Max(1, heart.requiredEssence));
        if (shown == target) return;
        shown = shown < 0 ? target : Mathf.MoveTowards(shown, target, Time.deltaTime * .16f);

        veinMaterial.SetColor(Emission, gold * Mathf.Lerp(.5f, 1.8f, shown));
        canopy.intensity = Mathf.Lerp(4f, 12f, shown);
        var emission = motes.emission;
        emission.rateOverTime = Mathf.Lerp(5f, 14f, shown);
    }

    void OnDestroy()
    {
        if (veinMaterial) Destroy(veinMaterial);
    }
}
