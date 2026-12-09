using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Install/update Assets/Scripts/Unit1SignalOrb.cs; attach to the orb scene object.
// Uses the same quiz generators as LessonNPC and BossNPC.
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class Unit1SignalOrb : MonoBehaviour
{
    [Header("Interaction")]
    [Min(0.1f)] public float interactionDistance = 1.1f;
    [Tooltip("Fits the solid collider when Play starts. Turn off to edit the box yourself.")]
    public bool fitColliderToSprite = true;

    [Header("Orb interaction sound")]
    [Tooltip("Drag Assets/Audio/firewoosh here. Plays once when E opens the orb.")]
    public AudioClip fireWoosh;
    [Range(0f, 1f)] public float fireWooshVolume = 0.65f;

    [Header("Automatically found - optional manual assignments")]
    public SignalMultipleChoiceGenerator questionGenerator;
    public Unit1BossController bossController;

    private static readonly Color DeepBlue = new Color32(14, 43, 54, 255);
    private static readonly Color DarkTeal = new Color32(40, 90, 89, 255);
    private static readonly Color Teal = new Color32(49, 194, 190, 255);
    private static readonly Color Cyan = new Color32(102, 229, 226, 255);
    private static readonly Color Light = new Color32(163, 255, 253, 255);

    private BoxCollider2D solidCollider;
    private KnightPlayerMovementPlayerMovement playerMovement;
    private Rigidbody2D playerBody;
    private GameObject menuRoot;
    private GameObject prompt;
    private TMP_Text status;
    private TMP_FontAsset bodyFont;
    private TMP_FontAsset headingFont;
    private bool menuOpen;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private AudioSource interactionAudio;

    private void Reset()
    {
        FitSolidCollider();
        KnightPlayerMovementPlayerMovement player = FindAnyObjectByType<KnightPlayerMovementPlayerMovement>();
        SpriteRenderer actor = player != null ? player.GetComponent<SpriteRenderer>() : null;
        SpriteRenderer orb = GetComponent<SpriteRenderer>();
        if (actor != null && orb != null)
        {
            orb.sortingLayerID = actor.sortingLayerID;
            orb.sortingOrder = actor.sortingOrder;
        }
    }

    private void Awake()
    {
        solidCollider = GetComponent<BoxCollider2D>();
        solidCollider.isTrigger = false;
        solidCollider.enabled = true;
        if (fitColliderToSprite) FitSolidCollider();
    }

    private void Start()
    {
        ResolveReferences();
        BuildMenu();
    }

    private void Update()
    {
        if (menuRoot == null) return;
        if (playerMovement == null) ResolveReferences();
        bool canInteract = !menuOpen && !SettingsState.quizUIOpen && !SettingsState.isOpen
            && Time.timeScale > 0f && playerMovement != null && playerMovement.enabled
            && solidCollider.enabled && PlayerIsNear();
        prompt.SetActive(canInteract);
        if (canInteract && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            OpenMenu();
    }

    private bool PlayerIsNear()
    {
        if (playerMovement == null) return false;
        Vector2 position = playerBody != null ? playerBody.position : (Vector2)playerMovement.transform.position;
        Vector2 edge = solidCollider.ClosestPoint(position);
        return (position - edge).sqrMagnitude <= interactionDistance * interactionDistance;
    }

    private void ResolveReferences()
    {
        if (playerMovement == null)
        {
            playerMovement = FindAnyObjectByType<KnightPlayerMovementPlayerMovement>();
            if (playerMovement != null) playerBody = playerMovement.GetComponent<Rigidbody2D>();
        }
        if (questionGenerator == null) questionGenerator = FindAnyObjectByType<SignalMultipleChoiceGenerator>();
        if (bossController == null) bossController = FindAnyObjectByType<Unit1BossController>();
    }

    [ContextMenu("Fit Solid Collider To Sprite")]
    private void FitSolidCollider()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (box == null) return;
        box.isTrigger = false;
        box.autoTiling = false;
        if (renderer == null || renderer.sprite == null) return;
        Bounds bounds = renderer.sprite.bounds;
        box.offset = bounds.center;
        box.size = new Vector2(Mathf.Max(0.05f, bounds.size.x * 0.9f),
            Mathf.Max(0.05f, bounds.size.y * 0.9f));
    }

    private void OpenMenu()
    {
        if (menuOpen || SettingsState.quizUIOpen || SettingsState.isOpen || Time.timeScale <= 0f) return;
        ResolveReferences();
        EnsureEventSystem();
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        menuOpen = true;
        // The existing movement script checks this in Update AND FixedUpdate.
        SettingsState.quizUIOpen = true;
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
        }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        status.text = "Choose any lesson, or take the boss challenge.";
        prompt.SetActive(false);
        menuRoot.SetActive(true);
        ClearSelection();
        PlayInteractionSound();
    }

    private void PlayInteractionSound()
    {
        if (fireWoosh == null)
        {
            Debug.LogWarning("Unit1SignalOrb: drag firewoosh from Assets/Audio into the Fire Woosh field on the orb.", this);
            return;
        }
        if (interactionAudio == null)
        {
            GameObject child = new GameObject("OrbInteractionSound");
            child.transform.SetParent(transform, false);
            interactionAudio = child.AddComponent<AudioSource>();
            interactionAudio.playOnAwake = false;
            interactionAudio.loop = false;
            interactionAudio.spatialBlend = 0f;
            interactionAudio.ignoreListenerPause = true;
        }

        AudioMixerGroup effects = null;
        AudioSource footsteps = playerMovement != null ? playerMovement.GetComponent<AudioSource>() : null;
        if (footsteps != null && footsteps.outputAudioMixerGroup != null
            && footsteps.outputAudioMixerGroup.name == "SFX")
            effects = footsteps.outputAudioMixerGroup;
        if (effects == null)
        {
            foreach (AudioMixer mixer in Resources.FindObjectsOfTypeAll<AudioMixer>())
            {
                foreach (AudioMixerGroup group in mixer.FindMatchingGroups("SFX"))
                    if (group.name == "SFX") { effects = group; break; }
                if (effects != null) break;
            }
        }
        interactionAudio.outputAudioMixerGroup = effects;
        // The existing mixer applies Master/Sound Effects. Avoid doubling it.
        interactionAudio.volume = effects != null ? 1f
            : Mathf.Clamp01(PlayerPrefs.GetFloat("SavedSFXVolume", 1f));
        interactionAudio.PlayOneShot(fireWoosh, Mathf.Clamp01(fireWooshVolume));
    }

    private void HideMenu(bool openingQuiz)
    {
        if (!menuOpen) return;
        menuOpen = false;
        menuRoot.SetActive(false);
        // Release before StartBoss: it rejects calls while another quiz is open.
        SettingsState.quizUIOpen = false;
        if (openingQuiz)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousCursorLock;
        }
        ClearSelection();
    }

    private void OpenLesson(int number)
    {
        if (!menuOpen || SettingsState.isOpen || Time.timeScale <= 0f) return;
        ResolveReferences();
        if (questionGenerator == null || !questionGenerator.isActiveAndEnabled
            || questionGenerator.quizUI == null || !questionGenerator.quizUI.isActiveAndEnabled)
        {
            status.text = "Assign MCManager to Question Generator on the orb.";
            Debug.LogWarning("Unit1SignalOrb: assign the same Question Generator used by Lesson_1.", this);
            return;
        }
        HideMenu(true);
        switch (number)
        {
            case 1: questionGenerator.StartLesson1Quiz(); break;
            case 2: questionGenerator.StartLesson2Quiz(); break;
            case 3: questionGenerator.StartLesson3Quiz(); break;
            case 4: questionGenerator.StartLesson4Quiz(); break;
            case 5: questionGenerator.StartLesson5Quiz(); break;
        }
    }

    private void OpenBoss()
    {
        if (!menuOpen || SettingsState.isOpen || Time.timeScale <= 0f) return;
        ResolveReferences();
        if (bossController == null || !bossController.isActiveAndEnabled)
        {
            status.text = "Assign Unit1BossManager to Boss Controller on the orb.";
            Debug.LogWarning("Unit1SignalOrb: assign the same Boss Controller used by Boss.", this);
            return;
        }
        HideMenu(true);
        bossController.StartBoss();
    }

    private void BuildMenu()
    {
        bodyFont = TMP_Settings.defaultFontAsset;
        headingFont = bodyFont;
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (font.name == "PublicPixel SDF") { headingFont = font; break; }

        RectTransform root = MakeRect("SignalOrbCanvas", transform);
        Canvas canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.gameObject.AddComponent<GraphicRaycaster>();

        RectTransform hint = MakeRect("NearbyPrompt", root);
        hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0f);
        hint.pivot = new Vector2(0.5f, 0f);
        hint.anchoredPosition = new Vector2(0f, 28f);
        hint.sizeDelta = new Vector2(460f, 46f);
        Image hintBackground = hint.gameObject.AddComponent<Image>();
        hintBackground.color = new Color(0.04f, 0.13f, 0.16f, 0.95f);
        hintBackground.raycastTarget = false;
        Label(hint, 10f, 4f, 440f, 38f, "E - Open Signal Orb", 23f, Light, false);
        prompt = hint.gameObject;
        prompt.SetActive(false);

        RectTransform menu = MakeRect("OrbMenu", root);
        Stretch(menu);
        menuRoot = menu.gameObject;
        Image backdrop = menu.gameObject.AddComponent<Image>();
        backdrop.color = new Color(0.01f, 0.05f, 0.08f, 0.9f);
        backdrop.raycastTarget = true;

        RectTransform panel = MakeRect("BlueOrbPanel", menu);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(660f, 652f);
        Box(panel, 10f, 10f, 660f, 652f, new Color(0f, 0f, 0f, 0.5f));
        Box(panel, 0f, 0f, 660f, 652f, DarkTeal);
        Box(panel, 4f, 4f, 652f, 644f, Cyan);
        Box(panel, 8f, 8f, 644f, 636f, DeepBlue);
        Box(panel, 18f, 18f, 624f, 616f, DarkTeal);
        Box(panel, 22f, 22f, 616f, 608f, DeepBlue);

        RectTransform iconRect = MakeRect("YourOrbSprite", panel);
        Place(iconRect, 44f, 40f, 64f, 72f);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = GetComponent<SpriteRenderer>().sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Label(panel, 124f, 40f, 492f, 48f, "UNIT 1", 34f, Light, true);
        Label(panel, 124f, 88f, 492f, 34f, "Signal Fundamentals", 25f, Cyan, false);
        Box(panel, 36f, 136f, 588f, 3f, Teal);

        string[] lessons = {
            "1.1   What Is a Signal?",
            "1.2   Common Signals",
            "1.3   Signal Transformations",
            "1.4   Building Complex Signals",
            "1.5   Periodicity"
        };
        for (int i = 0; i < lessons.Length; i++)
        {
            int lesson = i + 1;
            Button button = MenuButton(panel, 36f, 158f + i * 58f, 588f, 48f,
                lessons[i], false);
            button.onClick.AddListener(() => OpenLesson(lesson));
        }
        Button boss = MenuButton(panel, 36f, 448f, 588f, 48f, "UNIT 1 BOSS", true);
        boss.onClick.AddListener(OpenBoss);
        status = Label(panel, 44f, 508f, 572f, 48f, "", 19f, Cyan, false);
        Button close = MenuButton(panel, 180f, 574f, 300f, 44f, "Back to map", false);
        close.onClick.AddListener(() => HideMenu(false));
        menuRoot.SetActive(false);
    }

    private Button MenuButton(Transform parent, float x, float y, float width,
        float height, string text, bool emphasis)
    {
        RectTransform rect = MakeRect(text, parent);
        Place(rect, x, y, width, height);
        Image background = rect.gameObject.AddComponent<Image>();
        background.color = Color.white;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = emphasis ? Teal : DarkTeal;
        colors.highlightedColor = emphasis ? Light : new Color32(53, 120, 117, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = emphasis ? Cyan : new Color32(33, 74, 73, 255);
        colors.fadeDuration = 0.06f;
        button.colors = colors;
        Box(rect, 0f, 0f, width, 2f, Cyan);
        Box(rect, 0f, height - 2f, width, 2f, Teal);
        Label(rect, 14f, 3f, width - 28f, height - 6f, text, 24f,
            emphasis ? DeepBlue : Light, false);
        return button;
    }

    private TMP_Text Label(Transform parent, float x, float y, float width, float height,
        string text, float size, Color color, bool heading)
    {
        RectTransform rect = MakeRect("Label", parent);
        Place(rect, x, y, width, height);
        TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = heading ? headingFont : bodyFont;
        if (font != null) { label.font = font; label.fontSharedMaterial = font.material; }
        label.text = text;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Min(16f, size);
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static void Box(Transform parent, float x, float y, float width, float height, Color color)
    {
        RectTransform rect = MakeRect("Frame", parent);
        Place(rect, x, y, width, height);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static RectTransform MakeRect(string objectName, Transform parent)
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

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current == null)
            new GameObject("OrbEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private void OnDisable()
    {
        if (menuOpen) HideMenu(false);
        if (prompt != null) prompt.SetActive(false);
    }
}
