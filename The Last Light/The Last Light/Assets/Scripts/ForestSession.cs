using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Read modal hotkeys before dialogue/puzzle Update can release the player on ESC.
[DefaultExecutionOrder(-500)]
public sealed class ForestSession : MonoBehaviour
{
    enum ScreenMode { Explore, Map, Pause, Title }
    DialogueManager dialogue;
    GameObject title, confirm;
    Canvas hud;
    GameObject pause, settings;
    bool previousAudioPause;
    ScreenMode mode;
    PlayerController player;
    ForestMap mini, full;
    ForestStory story;
    Texture2D generatedMap;
    float previousScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    static void Install(Scene scene, LoadSceneMode loadMode)
    {
        if (scene.name != "ForestGame") return;
        var root = new GameObject("ForestSession");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<ForestSession>();
    }

    void Awake()
    {
        player = FindFirstObjectByType<PlayerController>();
        dialogue = FindFirstObjectByType<DialogueManager>();
        var heart = FindFirstObjectByType<ForestHeart>();
        var terrain = Terrain.activeTerrain;
        var orbs = FindObjectsByType<LightOrb>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var canvas = ForestUI.Canvas(transform);
        if (!player || !terrain || !heart || !dialogue)
        {
            Debug.LogError("ForestGame harita referansları eksik.");
            enabled = false;
            return;
        }
        var safety = player.gameObject.AddComponent<ForestSafety>();
        var background = ForestMap.Background(terrain.terrainData, out bool generated);
        if (generated) generatedMap = background;
        mini = new ForestMap(canvas, player, terrain, heart, orbs, false, background);
        full = new ForestMap(canvas, player, terrain, heart, orbs, true, background);

        var paper = ForestUI.Scroll(canvas, 790, 780);
        pause = paper.parent.gameObject;
        ForestUI.Text(paper, "Yolculuğa Ara", 48, ForestUI.Ink, 0, 238).fontStyle = TMPro.FontStyles.Bold;
        ForestUI.Panel(paper, ForestUI.Ink, 340, 2, 0, 184);
        ForestUI.Action(paper, "Devam Et", 108, Resume);
        ForestUI.Text(paper, "WASD   Hareket       M   Harita", 23, ForestUI.Ink, 0, -226);
        ForestUI.Text(paper, "T   Konuş       E   Ağaca aktar", 23, ForestUI.Ink, 0, -261);
        ForestUI.Action(paper, "Ses Ayarları", 18, ShowSettings);
        ForestUI.Action(paper, "Konumu Sıfırla", -66, () =>
        {
            safety.ResetPosition();
            Resume();
        });
        ForestUI.Action(paper, "Ana Menü", -150, () =>
        {
            pause.SetActive(false);
            confirm.SetActive(true);
        });
        pause.SetActive(false);
        var warning = ForestUI.Scroll(canvas, 800, 550);
        confirm = warning.parent.gameObject;
        ForestUI.Text(warning, "Bu oyundaki ilerlemen silinecek.", 29, ForestUI.Ink, 0, 110);
        ForestUI.Action(warning, "Vazgeç", 5, Back);
        ForestUI.Action(warning, "Ana Menüye Dön", -92, () =>
        {
            SceneManager.LoadScene(gameObject.scene.name);
        });
        confirm.SetActive(false);
        settings = ForestSound.Settings(canvas, Back);
        CreateTitle(canvas);
        story = new ForestStory(canvas, Begin);
    }

    void CreateTitle(RectTransform canvas)
    {
        // sceneLoaded fires before Start. Delay the introduction (including TTS) until Play.
        dialogue.enabled = false;
        hud = dialogue.dialoguePanel.GetComponentInParent<Canvas>();
        hud.enabled = false;
        Open(ScreenMode.Title);
        var page = ForestUI.Scroll(canvas, 890, 924);
        title = page.parent.gameObject;
        title.GetComponent<UnityEngine.UI.Image>().color = new Color32(17, 22, 16, 120);
        ForestUI.Text(page, "THE", 30, ForestUI.Pine, 0, 290).characterSpacing = 18;
        var nameplate = ForestUI.Text(page, "LAST LIGHT", 78, ForestUI.Ink, 0, 210, 720, 116);
        nameplate.fontStyle = TMPro.FontStyles.Bold;
        nameplate.characterSpacing = 4;
        ForestUI.Panel(page, ForestUI.Pine, 390, 2, 0, 132);
        ForestUI.Panel(page, ForestUI.Pine, 19, 19, 0, 132).transform.localRotation =
            Quaternion.Euler(0, 0, 45);
        ForestUI.Text(page, "Beş ışık özü. Bir kadim ağaç.", 29, ForestUI.Ink, 0, 77)
            .fontStyle = TMPro.FontStyles.Italic;
        ForestUI.Action(page, "Yolculuğa Başla", -33, OpenStory);
        ForestUI.Action(page, "Ses Ayarları", -132, ShowSettings);
        ForestUI.Action(page, "Çıkış", -231, Quit);
    }

    void OpenStory()
    {
        title.SetActive(false);
        story.Open();
    }

    // Kitap bitince veya atlanınca mevcut başlangıç akışı aynen çalışır.
    void Begin()
    {
        Time.timeScale = previousScale;
        mode = ScreenMode.Explore;
        hud.enabled = true;
        dialogue.enabled = true;
        // DialogueManager.CloseDialogue owns the first movement unlock.
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ShowSettings()
    {
        title.SetActive(false);
        pause.SetActive(false);
        settings.SetActive(true);
    }

    void Back()
    {
        PlayerPrefs.Save();
        settings.SetActive(false);
        confirm.SetActive(false);
        if (mode == ScreenMode.Title) title.SetActive(true);
        else pause.SetActive(true);
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (story != null && story.IsOpen) story.Tick();
        if (keyboard == null) return;
        if (story != null && story.IsOpen)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) story.Finish();
            else if (keyboard.rightArrowKey.wasPressedThisFrame) story.Next();
            else if (keyboard.leftArrowKey.wasPressedThisFrame) story.Back();
            return;
        }
        bool escape = keyboard.escapeKey.wasPressedThisFrame;
        bool map = keyboard.mKey.wasPressedThisFrame;
        if (mode == ScreenMode.Map)
        {
            if (map || escape) Resume();
            return;
        }
        if (mode == ScreenMode.Pause || mode == ScreenMode.Title)
        {
            if (escape && (settings.activeSelf || confirm.activeSelf)) Back();
            else if (escape && mode == ScreenMode.Pause) Resume();
            return;
        }
        if (!player.isActiveAndEnabled || Time.timeScale <= 0) return;
        if (escape) Open(ScreenMode.Pause);
        else if (map) Open(ScreenMode.Map);
    }

    void Open(ScreenMode next)
    {
        previousScale = Time.timeScale;
        mode = next;
        previousAudioPause = AudioListener.pause;
        if (next == ScreenMode.Pause)
        {
            AudioListener.pause = true;
            pause.SetActive(true);
        }
        player.enabled = false;
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Resume()
    {
        mode = ScreenMode.Explore;
        if (pause) pause.SetActive(false);
        Time.timeScale = previousScale;
        AudioListener.pause = previousAudioPause;
        if (player) player.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        mini.Show(mode == ScreenMode.Explore && player.isActiveAndEnabled);
        full.Show(mode == ScreenMode.Map);
    }

    void OnDisable()
    {
        if (mode == ScreenMode.Explore) return;
        Time.timeScale = previousScale;
        AudioListener.pause = previousAudioPause;
    }

    void OnDestroy()
    {
        if (generatedMap) Destroy(generatedMap);
    }
}
