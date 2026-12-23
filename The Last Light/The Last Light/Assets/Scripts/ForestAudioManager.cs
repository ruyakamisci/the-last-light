using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestAudioManager : MonoBehaviour
{
    private AudioSource ambienceSource;
    private AudioSource musicSource;

    private VoiceClient voiceClient;

    private float ambienceVolume = 0.30f;
    private float musicVolume = 0.20f;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= CreateAudioManager;
        SceneManager.sceneLoaded += CreateAudioManager;
    }

    static void CreateAudioManager(
        Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "ForestGame")
            return;

        GameObject manager =
            new GameObject("ForestAudioManager");

        SceneManager.MoveGameObjectToScene(
            manager, scene
        );

        manager.AddComponent<ForestAudioManager>();
    }

    float currentMusic, currentAmbience;

    void Start()
    {
        currentMusic = musicVolume;
        currentAmbience = ambienceVolume;
        voiceClient =
            FindFirstObjectByType<VoiceClient>();

        ambienceSource = CreateSource(
            "Audio/ForestAmbience",
            ambienceVolume * ForestSound.Ambience
        );

        musicSource = CreateSource(
            "Audio/ForestMusic",
            musicVolume * ForestSound.Music
        );
    }

    AudioSource CreateSource(
        string resourcePath,
        float volume)
    {
        AudioClip clip =
            Resources.Load<AudioClip>(resourcePath);

        if (clip == null)
        {
            Debug.LogWarning(
                "Ses dosyasi bulunamadi: " + resourcePath
            );

            return null;
        }

        AudioSource source =
            gameObject.AddComponent<AudioSource>();

        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;

        source.Play();

        return source;
    }

    void Update()
    {
        bool isSpeaking =
            voiceClient != null &&
            voiceClient.IsSpeaking;

        float targetMusic =
            isSpeaking ? 0.05f :
            ForestStory.IsNarrating ? 0.10f : musicVolume;

        float targetAmbience =
            isSpeaking ? 0.15f : ambienceVolume;

        if (musicSource != null)
        {
            currentMusic = Mathf.MoveTowards(
                currentMusic,
                targetMusic,
                Time.unscaledDeltaTime * 0.5f
            );
            musicSource.volume = currentMusic * ForestSound.Music;
        }

        if (ambienceSource != null)
        {
            currentAmbience = Mathf.MoveTowards(
                currentAmbience,
                targetAmbience,
                Time.unscaledDeltaTime * 0.5f
            );
            ambienceSource.volume = currentAmbience * ForestSound.Ambience;
        }
    }
}