using UnityEngine;

public class ForestAtmosphere : MonoBehaviour
{
    public Light directionalLight;
    public ForestHeart forestHeart;
    public Camera playerCamera;

    [Header("Aydinlanma Ayarlari")]
    public float maxLightIntensity = 2f;
    public float finalFogDensity = 0.005f;
    public float transitionSpeed = 0.12f;

    private float startIntensity;
    private float startFogDensity;
    private float progress;

    private Color startAmbient;
    private Color startFogColor;
    private Color startSkyColor;

    void Start()
    {
        if (directionalLight == null ||
            forestHeart == null ||
            playerCamera == null ||
            forestHeart.playerEnergy == null)
        {
            Debug.LogWarning("ForestAtmosphere: Referanslar eksik.");
            enabled = false;
            return;
        }

        startIntensity = directionalLight.intensity;
        startFogDensity = RenderSettings.fogDensity;
        startAmbient = RenderSettings.ambientLight;
        startFogColor = RenderSettings.fogColor;
        startSkyColor = playerCamera.backgroundColor;
    }

    void Update()
    {
        float collected = forestHeart.playerEnergy.energy;
        float deposited = forestHeart.depositedEssence;

        float target = Mathf.Clamp01(
            (deposited + collected * 0.65f) /
            Mathf.Max(1, forestHeart.requiredEssence)
        );

        progress = Mathf.MoveTowards(
            progress, target, transitionSpeed * Time.deltaTime
        );

        directionalLight.intensity = Mathf.Lerp(
            startIntensity, maxLightIntensity, progress
        );

        RenderSettings.fogDensity = Mathf.Lerp(
            startFogDensity, finalFogDensity, progress
        );

        RenderSettings.ambientLight = Color.Lerp(
            startAmbient,
            new Color32(99, 109, 125, 255),
            progress
        );

        Color brightSky = new Color32(155, 178, 199, 255);

        RenderSettings.fogColor = Color.Lerp(
            startFogColor, brightSky, progress
        );

        playerCamera.backgroundColor = Color.Lerp(
            startSkyColor, brightSky, progress
        );
    }
}