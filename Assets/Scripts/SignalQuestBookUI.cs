using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Install/update only Assets/Scripts/SignalQuestBookUI.cs.
// Do not replace a different script or put this file in Assets/Editor.
// Auto-starts in Play mode; no scene component or Inspector wiring required.
// Matches the MainMenu / Game scene names in your uploaded project.
public sealed class SignalQuestBookUI : MonoBehaviour
{
    private const string TitleScene = "MainMenu";
    private const string MapScene = "Game";
    private const float SlideSeconds = 0.38f;
    private const string AudioResourceFolder = "SignalQuestAudio/";
    private static SignalQuestBookUI instance;

    [System.Serializable]
    private sealed class SoundBalance
    {
        [Range(0f, 1f)] public float titleMusic = 0.25f;
        [Range(0f, 1f)] public float grassMusic = 0.25f;
        [Range(0f, 1f)] public float neonMusic = 0.25f;
        [Range(0f, 1f)] public float bookThud = 0.7f;
        [Range(0f, 1f)] public float woosh = 0.7f;
        [Range(0f, 1f)] public float pageFlip = 0.5f;
    }

    [Header("Audio balance - adjust during Play mode")]
    [Tooltip("Use this component's menu > Save Audio Balance As Defaults before stopping Play.")]
    [SerializeField] private SoundBalance soundBalance = new SoundBalance();

    private static readonly Color CoverColor = new Color32(86, 45, 30, 255);
    private static readonly Color DarkLeather = new Color32(47, 27, 24, 255);
    private static readonly Color Gold = new Color32(221, 182, 98, 255);
    private static readonly Color Paper = new Color32(248, 237, 209, 255);
    private static readonly Color PaperEdge = new Color32(212, 190, 148, 255);
    private static readonly Color Ink = new Color32(52, 35, 27, 255);

    private Canvas canvas;
    private RectTransform canvasRect;
    private Image shade;
    private RectTransform cover;
    private RectTransform spread;
    private GameObject introLeft;
    private GameObject introRight;
    private GameObject settingsLeft;
    private GameObject pauseRight;
    private TMP_Text pauseTitle;
    private TMP_Text pauseDescription;
    private TMP_Text resumeLabel;
    private TMP_Text quitLabel;
    private Slider masterSlider;
    private Slider musicSlider;
    private Slider effectsSlider;
    private TMP_Text masterLabel;
    private TMP_Text musicLabel;
    private TMP_Text effectsLabel;
    private Toggle fullscreenToggle;
    private TMP_FontAsset headingFont;
    private TMP_FontAsset bodyFont;
    private AudioMixer mixer;
    private AudioSource songSource;
    private AudioSource bookSource;
    private AudioClip titleSong;
    private AudioClip grassSong;
    private AudioClip neonSong;
    private AudioClip bookThud;
    private AudioClip bookWoosh;
    private AudioClip bookPageFlip;
    private Rigidbody2D audioPlayerBody;
    private Transform audioPlayer;
    private BoxCollider2D grassMusicArea;
    private BoxCollider2D neonMusicArea;
    private int musicRealm = -1;
    private bool mapMusicActive;
    private float masterVolume = 1f;
    private float musicVolume = 1f;
    private float effectsVolume = 1f;
    private bool busy;
    private bool pauseVisible;
    private bool ownsPause;
    private bool startingMap;
    private bool savedQuizOpen;
    private float previousTimeScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        new GameObject("SignalQuestBookSystem").AddComponent<SignalQuestBookUI>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        bodyFont = TMP_Settings.defaultFontAsset;
        headingFont = bodyFont;
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (font.name == "PublicPixel SDF") { headingFont = font; break; }
        LoadBookAudio();
        LoadVolumePreferences();
        BuildUI();
        SceneManager.sceneLoaded += SceneLoaded;
        EnterScene(SceneManager.GetActiveScene());
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == TitleScene || scene.name == MapScene) EnterScene(scene);
    }

    private IEnumerator Start()
    {
        // AudioMixer settings and fullscreen changes are applied after Awake.
        if (PlayerPrefs.HasKey("SQ_Book_Fullscreen"))
            Screen.fullScreen = PlayerPrefs.GetInt("SQ_Book_Fullscreen") != 0;
        yield return null;
        LoadPreferences();
        ApplyAudio();
    }

    private void EnterScene(Scene scene)
    {
        EnsureEventSystem();
        if (scene.name == TitleScene)
        {
            // The original menu remains saved. Hide its canvases only in Play.
            foreach (Canvas old in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (old != canvas && old.gameObject.scene == scene) old.gameObject.SetActive(false);
            Time.timeScale = 1f;
            SettingsState.isOpen = false;
            SettingsState.quizUIOpen = false;
            ownsPause = false;
            pauseVisible = false;
            busy = false;
            ShowCover();
        }
        else if (scene.name == MapScene)
        {
            // Prevent the old Esc handler opening a second pause menu.
            foreach (MenuManager old in FindObjectsByType<MenuManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (old.gameObject.scene != scene) continue;
                if (old.SettingsMenu != null) old.SettingsMenu.SetActive(false);
                old.enabled = false;
            }
            if (!startingMap)
            {
                canvas.gameObject.SetActive(false);
                SettingsState.isOpen = false;
                ownsPause = false;
                pauseVisible = false;
                busy = false;
            }
        }
        LoadPreferences();
        ApplyAudio();
        ConfigureSceneMusic(scene);
    }

    private void Update()
    {
        ApplySoundLevels();
        if (mapMusicActive) UpdateRealmMusic();
        if (busy || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == MapScene)
        {
            if (pauseVisible) CloseBook();
            else OpenPause();
        }
        else if (scene == TitleScene && spread.gameObject.activeSelf)
        {
            if (pauseVisible) CloseBook();
            else { PlayBookSound(bookPageFlip); ShowCover(); }
        }
    }

    private void ShowCover()
    {
        canvas.gameObject.SetActive(true);
        cover.gameObject.SetActive(true);
        spread.gameObject.SetActive(false);
        spread.anchoredPosition = Vector2.zero;
        SetShade(1f);
        pauseVisible = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        ClearSelection();
        PlayBookSound(bookThud);
    }

    private void ShowIntro()
    {
        if (busy) return;
        PlayBookSound(bookPageFlip);
        cover.gameObject.SetActive(false);
        spread.gameObject.SetActive(true);
        spread.anchoredPosition = Vector2.zero;
        introLeft.SetActive(true);
        introRight.SetActive(true);
        settingsLeft.SetActive(false);
        pauseRight.SetActive(false);
        pauseVisible = false;
        ClearSelection();
    }

    private void BeginQuest(bool loadSaved)
    {
        if (!busy) StartCoroutine(EnterMap(loadSaved));
    }

    private IEnumerator EnterMap(bool loadSaved)
    {
        busy = true;
        startingMap = true;
        SettingsState.isOpen = true;
        SettingsState.quizUIOpen = true;
        Time.timeScale = 1f;
        LoadManager.loadSavedGame = loadSaved;
        cover.gameObject.SetActive(false);
        spread.gameObject.SetActive(true);
        spread.anchoredPosition = Vector2.zero;
        introLeft.SetActive(true);
        introRight.SetActive(true);
        settingsLeft.SetActive(false);
        pauseRight.SetActive(false);
        AsyncOperation load = null;
        try { load = SceneManager.LoadSceneAsync(MapScene); }
        catch (System.Exception exception) { Debug.LogException(exception, this); }
        if (load == null)
        {
            startingMap = false;
            busy = false;
            SettingsState.isOpen = false;
            SettingsState.quizUIOpen = false;
            yield break;
        }
        yield return load;
        // Let Player.Start and its save-load routine position the knight/camera.
        yield return null;
        yield return null;
        SettingsState.isOpen = true;
        SettingsState.quizUIOpen = true;
        ApplyAudio();
        yield return Slide(Vector2.zero, new Vector2(0f, HiddenY()), 1f, 0f);
        canvas.gameObject.SetActive(false);
        SettingsState.isOpen = false;
        SettingsState.quizUIOpen = false;
        startingMap = false;
        busy = false;
    }

    private void OpenPause()
    {
        // Do not open the book midway through the existing teleport transition.
        KnightPlayerMovementPlayerMovement player = FindAnyObjectByType<KnightPlayerMovementPlayerMovement>();
        if (player != null && !player.enabled) return;
        previousTimeScale = Time.timeScale;
        savedQuizOpen = SettingsState.quizUIOpen;
        ownsPause = true;
        Time.timeScale = 0f;
        SettingsState.isOpen = true;
        SettingsState.quizUIOpen = true;
        PrepareSettings(true);
    }

    private void OpenTitleSettings()
    {
        if (busy) return;
        ownsPause = false;
        PrepareSettings(false);
    }

    private void PrepareSettings(bool inGame)
    {
        canvas.gameObject.SetActive(true);
        cover.gameObject.SetActive(false);
        spread.gameObject.SetActive(true);
        introLeft.SetActive(false);
        introRight.SetActive(false);
        settingsLeft.SetActive(true);
        pauseRight.SetActive(true);
        pauseTitle.text = inGame ? "QUEST PAUSED" : "YOUR ADVENTURE";
        pauseDescription.text = inGame
            ? "Take a breath.\nYour quest will be here when you return."
            : "Tune your settings,\nthen begin your Signal Quest.";
        resumeLabel.text = inGame ? "Return to game" : "Back to cover";
        quitLabel.text = inGame ? "Quit to title" : "Quit game";
        pauseVisible = true;
        LoadPreferences();
        ApplyAudio();
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        ClearSelection();
        StartCoroutine(OpenBookAnimation());
    }

    private IEnumerator OpenBookAnimation()
    {
        busy = true;
        yield return Slide(new Vector2(0f, HiddenY()), Vector2.zero, 0f, 0.84f);
        busy = false;
    }

    private void CloseBook()
    {
        if (!busy) StartCoroutine(CloseBookAnimation());
    }

    private IEnumerator CloseBookAnimation()
    {
        busy = true;
        PlayerPrefs.Save();
        yield return Slide(Vector2.zero, new Vector2(0f, HiddenY()), 0.84f, 0f);
        pauseVisible = false;
        if (ownsPause)
        {
            Time.timeScale = previousTimeScale;
            SettingsState.isOpen = false;
            SettingsState.quizUIOpen = savedQuizOpen;
            ownsPause = false;
            canvas.gameObject.SetActive(false);
        }
        else ShowCover();
        busy = false;
    }

    private void QuitFromBook()
    {
        if (busy) return;
        if (SceneManager.GetActiveScene().name != MapScene) { QuitGame(); return; }
        PlayBookSound(bookPageFlip);
        PlayerPrefs.Save();
        Time.timeScale = 1f;
        SettingsState.isOpen = false;
        SettingsState.quizUIOpen = false;
        ownsPause = false;
        pauseVisible = false;
        SceneManager.LoadScene(TitleScene);
    }

    private void QuitGame()
    {
        PlayerPrefs.Save();
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator Slide(Vector2 from, Vector2 to, float shadeFrom, float shadeTo)
    {
        PlayBookSound(bookWoosh);
        PlayBookSound(bookPageFlip);
        float elapsed = 0f;
        spread.anchoredPosition = from;
        while (elapsed < SlideSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / SlideSeconds));
            spread.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            SetShade(Mathf.Lerp(shadeFrom, shadeTo, t));
            yield return null;
        }
        spread.anchoredPosition = to;
        SetShade(shadeTo);
        if (to == Vector2.zero) PlayBookSound(bookThud);
    }

    private float HiddenY()
    {
        return canvasRect.rect.height * 0.5f + spread.rect.height * 0.5f + 40f;
    }

    private void SetShade(float alpha)
    {
        shade.color = new Color(0.035f, 0.045f, 0.06f, alpha);
    }

    private void BuildUI()
    {
        RectTransform ui = Rect("BookCanvas", transform);
        canvas = ui.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = ui.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        ui.gameObject.AddComponent<GraphicRaycaster>();
        canvasRect = ui;
        RectTransform shadeRect = Rect("Backdrop", ui);
        Stretch(shadeRect, 0f, 0f);
        shade = shadeRect.gameObject.AddComponent<Image>();
        shade.raycastTarget = true;
        BuildCover(ui);
        BuildSpread(ui);
        Debug.Log("Signal Quest book UI ready: cover, intro and Esc settings.", this);
    }

    private void BuildCover(Transform parent)
    {
        cover = Rect("BookCover", parent);
        Center(cover, 480f, 620f);
        Box("Shadow", cover, 12f, 12f, 480f, 620f, new Color(0f, 0f, 0f, 0.45f));
        Box("Leather", cover, 0f, 0f, 480f, 620f, DarkLeather);
        Box("CoverFace", cover, 8f, 8f, 464f, 604f, CoverColor);
        Box("Spine", cover, 16f, 8f, 24f, 604f, DarkLeather);
        Box("GoldBorder", cover, 50f, 30f, 398f, 560f, Gold);
        Box("InnerCover", cover, 54f, 34f, 390f, 552f, CoverColor);
        Waveform(cover);
        Label("Title", cover, 66f, 224f, 368f, 128f, "SIGNAL\nQUEST", 52f, Gold, true, TextAlignmentOptions.Center);
        Label("Subtitle", cover, 70f, 368f, 360f, 54f,
            "A Signals & Systems Adventure", 21f, Paper, false, TextAlignmentOptions.Center);
        Button play = Button("Play", cover, 104f, 448f, 288f, 60f, "Play", out _, true);
        play.onClick.AddListener(ShowIntro);
        Button settings = Button("CoverSettings", cover, 72f, 532f, 160f, 38f, "Settings", out _, false);
        CoverButtonOutline(settings, 160f, 38f);
        settings.onClick.AddListener(OpenTitleSettings);
        Button quit = Button("CoverQuit", cover, 252f, 532f, 160f, 38f, "Quit", out _, false);
        CoverButtonOutline(quit, 160f, 38f);
        quit.onClick.AddListener(QuitGame);
    }

    private static void CoverButtonOutline(Button button, float width, float height)
    {
        const float thickness = 2f;
        Transform parent = button.transform;
        Box("TopBorder", parent, 0f, 0f, width, thickness, Gold);
        Box("BottomBorder", parent, 0f, height - thickness, width, thickness, Gold);
        Box("LeftBorder", parent, 0f, thickness, thickness, height - thickness * 2f, Gold);
        Box("RightBorder", parent, width - thickness, thickness, thickness, height - thickness * 2f, Gold);
    }

    private void Waveform(Transform parent)
    {
        RectTransform wave = Rect("SignalEmblem", parent);
        Place(wave, 120f, 112f, 260f, 76f);
        for (int i = 0; i < 40; i++)
        {
            float x1 = i / 40f * 260f;
            float x2 = (i + 1) / 40f * 260f;
            float y1 = Mathf.Sin(i / 40f * Mathf.PI * 4f) * 23f;
            float y2 = Mathf.Sin((i + 1) / 40f * Mathf.PI * 4f) * 23f;
            Vector2 delta = new Vector2(x2 - x1, y2 - y1);
            RectTransform line = Rect("WaveSegment", wave);
            line.anchorMin = line.anchorMax = new Vector2(0f, 0.5f);
            line.pivot = new Vector2(0f, 0.5f);
            line.anchoredPosition = new Vector2(x1, y1);
            line.sizeDelta = new Vector2(delta.magnitude + 1f, 4f);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            Image image = line.gameObject.AddComponent<Image>();
            image.color = Gold;
            image.raycastTarget = false;
        }
    }

    private void BuildSpread(Transform parent)
    {
        spread = Rect("OpenBook", parent);
        Center(spread, 1120f, 620f);
        Box("Shadow", spread, 12f, 12f, 1120f, 620f, new Color(0f, 0f, 0f, 0.4f));
        Box("BookCover", spread, 0f, 0f, 1120f, 620f, DarkLeather);
        Box("PageEdges", spread, 12f, 12f, 1096f, 596f, PaperEdge);
        Box("LeftPage", spread, 20f, 20f, 534f, 576f, Paper);
        Box("RightPage", spread, 566f, 20f, 534f, 576f, Paper);
        Box("LeftFold", spread, 546f, 20f, 8f, 576f, new Color32(216, 196, 157, 255));
        Box("Spine", spread, 554f, 20f, 12f, 576f, new Color32(168, 137, 96, 255));
        Box("RightFold", spread, 566f, 20f, 8f, 576f, new Color32(227, 209, 176, 255));
        introLeft = View("HowToPlay", spread);
        introRight = View("YourQuest", spread);
        settingsLeft = View("SettingsPage", spread);
        pauseRight = View("PausePage", spread);
        Label("HowToPlayHeading", introLeft.transform, 66f, 66f, 438f, 54f,
            "HOW TO PLAY", 30f, Ink, true, TextAlignmentOptions.Center);
        Label("HowToPlayText", introLeft.transform, 76f, 142f, 422f, 392f,
            "<b>Move</b>\nW or Up arrow to move up\nS or Down arrow to move down\n"
            + "A or Left arrow to move left\nD or Right arrow to move right\n\n"
            + "<b>Interact</b>\nE to interact with a character.\n\n"
            + "<b>Practice</b>\nChoose an answer, then submit.\nTalk to a guide again to retry.\n\n<b>Pause</b>\nEsc opens your book.",
            24f, Ink, false, TextAlignmentOptions.TopLeft);
        Label("QuestHeading", introRight.transform, 616f, 66f, 438f, 54f,
            "YOUR QUEST", 30f, Ink, true, TextAlignmentOptions.Center);
        Label("QuestText", introRight.transform, 626f, 142f, 416f, 380f,
            "The king has sent you to investigate the signals of the Signal Realms.\n\n"
            + "Venture to each realm and complete their challenges.\n\n"
            + "Practice at your own pace, then face the final boss and prove what you have learned.\n\n"
            + "Your Signal Quest begins now.", 24f, Ink, false, TextAlignmentOptions.TopLeft);
        Button arrow = Arrow(introRight.transform, 1018f, 540f);
        arrow.onClick.AddListener(() => BeginQuest(false));
        BuildSettingsPage();
        BuildPausePage();
    }

    private void BuildSettingsPage()
    {
        Transform page = settingsLeft.transform;
        Label("SettingsHeading", page, 66f, 66f, 438f, 54f,
            "SETTINGS", 30f, Ink, true, TextAlignmentOptions.Center);
        masterLabel = Label("MasterLabel", page, 76f, 148f, 422f, 30f, "Master volume", 23f, Ink, false, TextAlignmentOptions.Left);
        masterSlider = Slider("MasterVolume", page, 76f, 190f, 422f);
        masterSlider.onValueChanged.AddListener(value => ChangeVolume(0, value));
        musicLabel = Label("MusicLabel", page, 76f, 250f, 422f, 30f, "Music volume", 23f, Ink, false, TextAlignmentOptions.Left);
        musicSlider = Slider("MusicVolume", page, 76f, 292f, 422f);
        musicSlider.onValueChanged.AddListener(value => ChangeVolume(1, value));
        effectsLabel = Label("EffectsLabel", page, 76f, 352f, 422f, 30f, "Sound effects", 23f, Ink, false, TextAlignmentOptions.Left);
        effectsSlider = Slider("EffectsVolume", page, 76f, 394f, 422f);
        effectsSlider.onValueChanged.AddListener(value => ChangeVolume(2, value));
        RectTransform toggleRect = Rect("Fullscreen", page);
        Place(toggleRect, 76f, 482f, 422f, 44f);
        Image hit = toggleRect.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        Image box = Box("Checkbox", toggleRect, 0f, 4f, 36f, 36f, Ink);
        Image mark = Box("Check", box.transform, 6f, 6f, 24f, 24f, Gold);
        fullscreenToggle = toggleRect.gameObject.AddComponent<Toggle>();
        fullscreenToggle.targetGraphic = box;
        fullscreenToggle.graphic = mark;
        Label("FullscreenLabel", toggleRect, 54f, 4f, 350f, 36f,
            "Fullscreen", 23f, Ink, false, TextAlignmentOptions.Left);
        fullscreenToggle.onValueChanged.AddListener(value =>
        {
            Screen.fullScreen = value;
            PlayerPrefs.SetInt("SQ_Book_Fullscreen", value ? 1 : 0);
            PlayerPrefs.Save();
        });
        Label("SavedHint", page, 76f, 550f, 422f, 24f,
            "Your settings are saved.", 18f, Ink, false, TextAlignmentOptions.Center);
    }

    private void BuildPausePage()
    {
        Transform page = pauseRight.transform;
        pauseTitle = Label("PauseHeading", page, 616f, 108f, 438f, 72f,
            "QUEST PAUSED", 30f, Ink, true, TextAlignmentOptions.Center);
        pauseDescription = Label("PauseDescription", page, 636f, 208f, 398f, 110f,
            "", 25f, Ink, false, TextAlignmentOptions.Center);
        Button resume = Button("Resume", page, 656f, 356f, 358f, 64f,
            "Return to game", out resumeLabel, true);
        resume.onClick.AddListener(CloseBook);
        Button quit = Button("QuitFromBook", page, 656f, 448f, 358f, 64f,
            "Quit to title", out quitLabel, true);
        quit.onClick.AddListener(QuitFromBook);
    }

    private void LoadPreferences()
    {
        LoadVolumePreferences();
        masterSlider.SetValueWithoutNotify(masterVolume);
        musicSlider.SetValueWithoutNotify(musicVolume);
        effectsSlider.SetValueWithoutNotify(effectsVolume);
        fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        UpdateVolumeLabels();
    }

    private void LoadVolumePreferences()
    {
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("SavedMasterVolume", 1f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("SavedBGMVolume", 1f));
        effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("SavedSFXVolume", 1f));
    }

    private void ChangeVolume(int channel, float value)
    {
        value = Mathf.Clamp01(value);
        if (channel == 0) { masterVolume = value; PlayerPrefs.SetFloat("SavedMasterVolume", value); }
        else if (channel == 1) { musicVolume = value; PlayerPrefs.SetFloat("SavedBGMVolume", value); }
        else { effectsVolume = value; PlayerPrefs.SetFloat("SavedSFXVolume", value); }
        UpdateVolumeLabels();
        ApplyAudio();
        PlayerPrefs.Save();
    }

    private void UpdateVolumeLabels()
    {
        masterLabel.text = "Master volume  " + Mathf.RoundToInt(masterVolume * 100f) + "%";
        musicLabel.text = "Music volume  " + Mathf.RoundToInt(musicVolume * 100f) + "%";
        effectsLabel.text = "Sound effects  " + Mathf.RoundToInt(effectsVolume * 100f) + "%";
    }

    private void ApplyAudio()
    {
        if (mixer == null)
        {
            foreach (AudioMixer candidate in Resources.FindObjectsOfTypeAll<AudioMixer>())
                if (candidate.GetFloat("MasterVolume", out _)) { mixer = candidate; break; }
        }
        if (mixer != null)
        {
            AudioListener.volume = 1f;
            mixer.SetFloat("MasterVolume", Decibels(masterVolume));
            if (mixer.GetFloat("BGMVolume", out _)) mixer.SetFloat("BGMVolume", Decibels(musicVolume));
            if (mixer.GetFloat("SFXVolume", out _)) mixer.SetFloat("SFXVolume", Decibels(effectsVolume));
        }
        else AudioListener.volume = masterVolume;
        RouteBookAudio();
    }

    private void LoadBookAudio()
    {
        TextAsset defaults = Resources.Load<TextAsset>("SignalQuestAudioBalance");
        if (defaults != null) JsonUtility.FromJsonOverwrite(defaults.text, soundBalance);
        songSource = NewAudioSource("BookMusic", true);
        bookSource = NewAudioSource("BookSounds", false);
        songSource.volume = Mathf.Clamp01(soundBalance.titleMusic);
        bookSource.volume = 1f;
        titleSong = LoadNamedAudio("title");
        grassSong = LoadNamedAudio("grass");
        neonSong = LoadNamedAudio("neon");
        bookThud = LoadNamedAudio("bookthud");
        bookWoosh = LoadNamedAudio("woosh");
        bookPageFlip = LoadNamedAudio("pageflip");
    }

    private AudioSource NewAudioSource(string objectName, bool loop)
    {
        GameObject child = new GameObject(objectName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        return source;
    }

    private static AudioClip LoadNamedAudio(string clipName)
    {
        AudioClip clip = Resources.Load<AudioClip>(AudioResourceFolder + clipName);
#if UNITY_EDITOR
        // Also works if Play was pressed before the automatic copy finished.
        if (clip == null && UnityEditor.AssetDatabase.IsValidFolder("Assets/Audio"))
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (!string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), clipName,
                    System.StringComparison.OrdinalIgnoreCase)) continue;
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                break;
            }
        }
#endif
        if (clip == null)
            Debug.LogWarning("Signal Quest audio: missing '" + clipName
                + "'. Check its name in Assets/Audio, then use Tools > Signal Quest > Prepare Book Audio.");
        return clip;
    }

    private void PlayBookSound(AudioClip clip)
    {
        if (clip == null || bookSource == null) return;
        float level = clip == bookThud ? soundBalance.bookThud
            : clip == bookWoosh ? soundBalance.woosh : soundBalance.pageFlip;
        bookSource.PlayOneShot(clip, Mathf.Clamp01(level));
    }

    private void PlaySong(AudioClip clip)
    {
        if (songSource == null) return;
        if (songSource.clip == clip && songSource.isPlaying) return;
        songSource.Stop();
        songSource.clip = clip;
        ApplySoundLevels();
        if (clip != null) songSource.Play();
    }

    private void ConfigureSceneMusic(Scene scene)
    {
        SilenceOldMusic(scene);
        mapMusicActive = scene.name == MapScene;
        musicRealm = -1;
        audioPlayer = null;
        audioPlayerBody = null;
        grassMusicArea = null;
        neonMusicArea = null;
        if (!mapMusicActive)
        {
            if (scene.name == TitleScene) PlaySong(titleSong);
            return;
        }

        KnightPlayerMovementPlayerMovement movement = FindAnyObjectByType<KnightPlayerMovementPlayerMovement>();
        if (movement != null)
        {
            audioPlayer = movement.transform;
            audioPlayerBody = movement.GetComponent<Rigidbody2D>();
        }
        foreach (BoxCollider2D area in FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (area.gameObject.scene != scene) continue;
            string areaName = area.name.ToLowerInvariant();
            if (!areaName.Contains("camera") && !areaName.Contains("bounds")) continue;
            if (areaName.Contains("grass")) grassMusicArea = area;
            else if (areaName.Contains("neon")) neonMusicArea = area;
        }
        if (grassMusicArea == null || neonMusicArea == null)
            Debug.LogWarning("Signal Quest music: keep the camera boxes named GrasslandCameraBounds and NeonCameraBounds.", this);
        UpdateRealmMusic();
    }

    private void UpdateRealmMusic()
    {
        if (audioPlayer == null) return;
        // Physics position changes immediately when FadeTeleport2D teleports.
        Vector2 position = audioPlayerBody != null ? audioPlayerBody.position : (Vector2)audioPlayer.position;
        int realm = musicRealm;
        if (InsideMusicArea(neonMusicArea, position)) realm = 1;
        else if (InsideMusicArea(grassMusicArea, position)) realm = 0;
        else if (realm < 0) realm = 0;
        if (realm == musicRealm) return;
        musicRealm = realm;
        PlaySong(realm == 1 ? neonSong : grassSong);
    }

    private static bool InsideMusicArea(BoxCollider2D area, Vector2 position)
    {
        if (area == null) return false;
        // Read the shape directly, so disabled camera-boundary colliders work.
        Vector2 local = area.transform.InverseTransformPoint(new Vector3(position.x, position.y, area.transform.position.z));
        Vector2 delta = local - area.offset;
        Vector2 half = area.size * 0.5f;
        return Mathf.Abs(delta.x) <= half.x && Mathf.Abs(delta.y) <= half.y;
    }

    private void SilenceOldMusic(Scene scene)
    {
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (source == songSource || source == bookSource || source.gameObject.scene != scene) continue;
            string clipName = source.clip != null ? source.clip.name.ToLowerInvariant() : "";
            // Keep the knight's existing footstep AudioSource and volume intact.
            if (clipName.Contains("footstep") || source.GetComponent<KnightPlayerMovementPlayerMovement>() != null) continue;
            string compact = clipName.Replace(" ", "").Replace("_", "").Replace("-", "");
            bool oldSong = compact.Contains("signalquest")
                || source.name.ToLowerInvariant().Contains("backgroundmusic")
                || (source.outputAudioMixerGroup != null && source.outputAudioMixerGroup.name == "BGM")
                || clipName == "title" || clipName == "grass" || clipName == "neon";
            if (!oldSong) continue;
            source.Stop();
            source.playOnAwake = false;
            source.enabled = false;
        }
    }

    private void RouteBookAudio()
    {
        if (songSource == null || bookSource == null) return;
        AudioMixerGroup bgm = null;
        AudioMixerGroup sfx = null;
        if (mixer != null)
        {
            foreach (AudioMixerGroup group in mixer.FindMatchingGroups(""))
            {
                if (group.name == "BGM") bgm = group;
                else if (group.name == "SFX") sfx = group;
            }
        }
        songSource.outputAudioMixerGroup = bgm;
        bookSource.outputAudioMixerGroup = sfx;
        ApplySoundLevels();
    }

    private void ApplySoundLevels()
    {
        if (songSource == null || bookSource == null) return;
        float songLevel = songSource.clip == neonSong ? soundBalance.neonMusic
            : songSource.clip == grassSong ? soundBalance.grassMusic : soundBalance.titleMusic;
        // Before Game loads its mixer, title/settings still obey the sliders.
        songSource.volume = Mathf.Clamp01(songLevel) * (songSource.outputAudioMixerGroup != null ? 1f : musicVolume);
        bookSource.volume = bookSource.outputAudioMixerGroup != null ? 1f : effectsVolume;
    }

#if UNITY_EDITOR
    [ContextMenu("Save Audio Balance As Defaults")]
    private void SaveAudioBalanceAsDefaults()
    {
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Resources");
        const string path = "Assets/Resources/SignalQuestAudioBalance.json";
        System.IO.File.WriteAllText(path, JsonUtility.ToJson(soundBalance, true));
        UnityEditor.AssetDatabase.ImportAsset(path);
        Debug.Log("Signal Quest: audio balance saved for future Play sessions and builds.", this);
    }

    [UnityEditor.InitializeOnLoadMethod]
    private static void QueueAudioPreparation()
    {
        UnityEditor.EditorApplication.delayCall += PrepareAudioAssets;
    }

    [UnityEditor.MenuItem("Tools/Signal Quest/Prepare Book Audio")]
    private static void PrepareAudioAssets()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
        {
            UnityEditor.EditorApplication.delayCall += PrepareAudioAssets;
            return;
        }
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Audio")) return;
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Resources"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Resources");
        const string destinationFolder = "Assets/Resources/SignalQuestAudio";
        if (!UnityEditor.AssetDatabase.IsValidFolder(destinationFolder))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Resources", "SignalQuestAudio");

        // Copies keep the originals, including footsteps, in Assets/Audio.
        string[] names = { "bookthud", "woosh", "pageflip", "grass", "neon", "title" };
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
        foreach (string clipName in names)
        {
            string source = null;
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (!string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), clipName,
                    System.StringComparison.OrdinalIgnoreCase)) continue;
                source = path;
                break;
            }
            if (source == null) continue;
            string destination = destinationFolder + "/" + clipName + System.IO.Path.GetExtension(source);
            if (!System.IO.File.Exists(destination))
            {
                if (!UnityEditor.AssetDatabase.CopyAsset(source, destination))
                    Debug.LogWarning("Signal Quest audio: could not prepare " + source);
            }
            else if (System.IO.File.GetLastWriteTimeUtc(source) != System.IO.File.GetLastWriteTimeUtc(destination)
                || new System.IO.FileInfo(source).Length != new System.IO.FileInfo(destination).Length)
            {
                System.IO.File.Copy(source, destination, true);
                UnityEditor.AssetDatabase.ImportAsset(destination, UnityEditor.ImportAssetOptions.ForceUpdate);
            }
        }
    }
#endif

    private static float Decibels(float value) { return Mathf.Log10(Mathf.Max(0.0001f, value)) * 20f; }

    private Slider Slider(string objectName, Transform parent, float x, float y, float width)
    {
        RectTransform rect = Rect(objectName, parent);
        Place(rect, x, y, width, 38f);
        Image hit = rect.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        Box("Track", rect, 0f, 13f, width, 12f, new Color32(190, 168, 128, 255));
        RectTransform fillArea = Rect("FillArea", rect);
        Place(fillArea, 0f, 13f, width, 12f);
        Image fill = Box("Fill", fillArea, 0f, 0f, width, 12f, CoverColor);
        Stretch(fill.rectTransform, 0f, 0f);
        RectTransform handleArea = Rect("HandleArea", rect);
        Place(handleArea, 11f, 0f, width - 22f, 38f);
        Image handle = Box("Handle", handleArea, 0f, 4f, 22f, 30f, Gold);
        handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        handle.rectTransform.anchoredPosition = Vector2.zero;
        Slider slider = rect.gameObject.AddComponent<Slider>();
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        return slider;
    }

    private Button Button(string objectName, Transform parent, float x, float y, float width,
        float height, string caption, out TMP_Text label, bool filled)
    {
        RectTransform rect = Rect(objectName, parent);
        Place(rect, x, y, width, height);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = filled ? Gold : new Color(0f, 0f, 0f, 0f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.94f, 0.78f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.8f, 0.68f, 0.45f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        label = Label("Label", rect, 8f, 3f, width - 16f, height - 6f,
            caption, height < 40f ? 17f : 22f, filled ? Ink : Gold, true, TextAlignmentOptions.Center);
        return button;
    }

    private Button Arrow(Transform parent, float x, float y)
    {
        Button button = Button("BeginQuestArrow", parent, x, y, 64f, 48f, "", out _, true);
        Transform rect = button.transform;
        Box("Stem", rect, 14f, 21f, 30f, 6f, Ink);
        RectTransform upper = Box("ArrowUpper", rect, 34f, 13f, 18f, 6f, Ink).rectTransform;
        upper.localRotation = Quaternion.Euler(0f, 0f, -45f);
        RectTransform lower = Box("ArrowLower", rect, 34f, 35f, 18f, 6f, Ink).rectTransform;
        lower.localRotation = Quaternion.Euler(0f, 0f, 45f);
        return button;
    }

    private TMP_Text Label(string objectName, Transform parent, float x, float y, float width,
        float height, string text, float size, Color color, bool heading, TextAlignmentOptions alignment)
    {
        RectTransform rect = Rect(objectName, parent);
        Place(rect, x, y, width, height);
        TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = heading ? headingFont : bodyFont;
        if (font != null) { label.font = font; label.fontSharedMaterial = font.material; }
        label.text = text;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Min(size, heading ? 14f : 18f);
        label.fontSizeMax = size;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        label.margin = Vector4.zero;
        label.raycastTarget = false;
        return label;
    }

    private static Image Box(string objectName, Transform parent, float x, float y, float width, float height, Color color)
    {
        RectTransform rect = Rect(objectName, parent);
        Place(rect, x, y, width, height);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static GameObject View(string objectName, Transform parent)
    {
        RectTransform rect = Rect(objectName, parent);
        Stretch(rect, 0f, 0f);
        return rect.gameObject;
    }

    private static RectTransform Rect(string objectName, Transform parent)
    {
        RectTransform rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Center(RectTransform rect, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect, float horizontalPadding, float verticalPadding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
        rect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
    }

    private static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current == null)
            new GameObject("BookEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= SceneLoaded;
        if (ownsPause)
        {
            Time.timeScale = previousTimeScale;
            SettingsState.isOpen = false;
            SettingsState.quizUIOpen = savedQuizOpen;
        }
        instance = null;
    }
}
