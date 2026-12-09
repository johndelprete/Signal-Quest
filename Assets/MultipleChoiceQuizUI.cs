using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Layout repair for the existing lesson UI. Keeps the original sprites,
// fonts, colors, sprite-swap button states, question bank and scoring.
// Paste into the EXISTING Assets/MultipleChoiceQuizUI.cs asset.
public class MultipleChoiceQuizUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject questionPanel;
    public GameObject feedbackPanel;
    [Header("Question Panel")]
    public TMP_Text questionText;
    public Button[] answerButtons;
    public Button submitButton;
    [Header("Feedback Panel")]
    public TMP_Text feedbackQuestionText;
    public TMP_Text resultText;
    public TMP_Text explanationText;
    [Header("Next Question")]
    public SignalMultipleChoiceGenerator questionGenerator;
    public TMP_Text finalScoreText;

    private MultipleChoiceQuestion currentQuestion;
    private int selectedChoiceIndex = -1;
    private bool answerSubmitted;
    private Sprite[] normalChoiceSprites;
    private GameObject backdrop;
    private TMP_Text feedbackHint;
    private int feedbackPage = 1;
    private int feedbackPageCount = 1;
    private bool showingSummary;

    void Start()
    {
        ApplyLayout();
        questionPanel.SetActive(false);
        feedbackPanel.SetActive(false);
        backdrop.SetActive(false);
        SettingsState.quizUIOpen = false;
    }

    public void ShowQuestion(MultipleChoiceQuestion question)
    {
        SettingsState.quizUIOpen = true;
        currentQuestion = question;
        selectedChoiceIndex = -1;
        answerSubmitted = false;
        showingSummary = false;
        feedbackQuestionText.gameObject.SetActive(true);
        backdrop.SetActive(true);
        feedbackPanel.SetActive(false);
        questionPanel.SetActive(true);
        SetQuestionText(questionText, question.questionText);
        submitButton.interactable = false;
        finalScoreText.gameObject.SetActive(false);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int buttonIndex = i;
            Button button = answerButtons[i];
            button.gameObject.SetActive(i < question.choices.Count);
            Image icon = button.targetGraphic as Image;
            if (icon != null && normalChoiceSprites[i] != null)
            {
                icon.sprite = normalChoiceSprites[i];
                icon.overrideSprite = null;
            }
            if (i >= question.choices.Count) continue;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = question.choices[i];
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectAnswer(buttonIndex));

            // The label is clickable too, while the handmade icon stays intact.
            Button labelButton = label.GetComponent<Button>();
            labelButton.onClick.RemoveAllListeners();
            labelButton.onClick.AddListener(() => SelectAnswer(buttonIndex));
        }
    }

    void SelectAnswer(int index)
    {
        if (answerSubmitted || !questionPanel.activeInHierarchy) return;
        selectedChoiceIndex = index;
        submitButton.interactable = true;

        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];
            Image icon = button.targetGraphic as Image;
            if (icon == null) continue;
            Sprite filled = button.spriteState.selectedSprite;
            if (filled == null) filled = button.spriteState.pressedSprite;
            icon.sprite = i == index && filled != null ? filled : normalChoiceSprites[i];
            icon.overrideSprite = null;
        }
    }

    public void SubmitAnswer()
    {
        if (answerSubmitted || selectedChoiceIndex < 0 || currentQuestion == null) return;
        answerSubmitted = true;
        bool correct = selectedChoiceIndex == currentQuestion.correctChoiceIndex;
        questionGenerator.RecordAnswer(correct);
        ShowFeedback(correct);
    }

    void ShowFeedback(bool correct)
    {
        questionPanel.SetActive(false);
        feedbackPanel.SetActive(true);
        // Use the existing white box for the explanation instead of repeating
        // the question and squeezing feedback into a strip below it.
        resultText.gameObject.SetActive(true);
        resultText.text = correct ? "Correct!" : "Let's review";
        explanationText.gameObject.SetActive(false);
        string explanation = currentQuestion.explanation ?? "";
        if (string.IsNullOrWhiteSpace(explanation))
            explanation = "Correct answer: " + currentQuestion.choices[currentQuestion.correctChoiceIndex];
        // Let the label wrap naturally inside its box, while keeping paragraphs.
        feedbackQuestionText.text = Regex.Replace(explanation.Replace("\r", ""),
            @"(?<!\n)\n(?!\n)", " ").Trim();
        // Remove generic encouragement that can contradict a correct result.
        feedbackQuestionText.text = Regex.Replace(feedbackQuestionText.text,
            @"^(?:Great attempt[.!]|Almost there[.!]|So close[.!]|Nice effort[.!]|Good try[.!])\s*",
            "", RegexOptions.IgnoreCase);
        FitLabelToBox(feedbackQuestionText, 16f, 11f);
        feedbackPage = 1;
        feedbackQuestionText.pageToDisplay = feedbackPage;
        Canvas.ForceUpdateCanvases();
        feedbackQuestionText.ForceMeshUpdate();
        feedbackPageCount = Mathf.Max(1, feedbackQuestionText.textInfo.pageCount);

        finalScoreText.gameObject.SetActive(false);
        if (questionGenerator.IsLastQuestion)
        {
            if (questionGenerator.HasPassed)
            {
                finalScoreText.text = "Quiz complete - you passed!\nScore: "
                    + questionGenerator.correctAnswers + " / " + questionGenerator.maxQuestions;
                Player player = FindFirstObjectByType<Player>();
                if (player != null)
                {
                    player.MarkLessonPassed(questionGenerator.ActiveLesson);
                    SaveSystem.SavePlayer(player);
                }
            }
            else
            {
                finalScoreText.text = "Quiz complete.\nScore: "
                    + questionGenerator.correctAnswers + " / " + questionGenerator.maxQuestions
                    + "\nYou need at least " + questionGenerator.passingScore + " correct answers to pass.";
            }
        }
        UpdateFeedbackNavigation();
    }

    void SetQuestionText(TMP_Text label, string text)
    {
        label.text = Regex.Replace((text ?? "").Replace("\r", ""), @"\n[ \t]*\n+", "\n").Trim();
        label.alignment = TextAlignmentOptions.Center;
        FitLabelToBox(label, 18f, 11f);
    }

    public void NextQuestion()
    {
        if (!answerSubmitted || !feedbackPanel.activeInHierarchy) return;
        if (showingSummary)
        {
            CloseQuestion();
            return;
        }
        if (feedbackPage < feedbackPageCount)
        {
            feedbackPage++;
            feedbackQuestionText.pageToDisplay = feedbackPage;
            UpdateFeedbackNavigation();
            return;
        }
        if (questionGenerator.IsLastQuestion)
        {
            ShowSummary();
            return;
        }
        if (!questionGenerator.OpenNextQuestion()) CloseQuestion();
    }

    void ShowSummary()
    {
        showingSummary = true;
        feedbackQuestionText.gameObject.SetActive(false);
        resultText.gameObject.SetActive(false);
        finalScoreText.gameObject.SetActive(true);
        FitLabelToBox(finalScoreText, 20f, 12f);
        feedbackHint.text = "Return to map";
    }

    void UpdateFeedbackNavigation()
    {
        bool lastPage = feedbackPage >= feedbackPageCount;
        feedbackHint.text = !lastPage
            ? "Explanation " + feedbackPage + " / " + feedbackPageCount
            : questionGenerator.IsLastQuestion ? "View score" : "Next question";
        finalScoreText.gameObject.SetActive(false);
    }

    public void CloseQuestion()
    {
        SettingsState.quizUIOpen = false;
        questionPanel.SetActive(false);
        feedbackPanel.SetActive(false);
        backdrop.SetActive(false);
    }

    void ApplyLayout()
    {
        Canvas canvas = questionPanel.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280f, 720f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            BuildBackdrop(canvas.transform);
        }
        else BuildBackdrop(questionPanel.transform.parent);

        // Enlarge the square frame a little, keeping equal X/Y magnification.
        // Never stretch square artwork to fill the widescreen Canvas.
        FitPanel(questionPanel);
        FitPanel(feedbackPanel);
        KeepOriginalShape(questionPanel.GetComponent<Image>());
        KeepOriginalShape(feedbackPanel.GetComponent<Image>());
        FormatQuestion(questionText, questionPanel.transform, false);
        FormatQuestion(feedbackQuestionText, feedbackPanel.transform, true);

        normalChoiceSprites = new Sprite[answerButtons.Length];
        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];
            Place(button.GetComponent<RectTransform>(), questionPanel.transform,
                128f, 420f + i * 42f, 28f, 24f);
            Image icon = button.targetGraphic as Image;
            if (icon != null)
            {
                normalChoiceSprites[i] = icon.sprite;
                KeepOriginalShape(icon);
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            Place(label.rectTransform, button.transform, 44f, -8f, 408f, 40f);
            FormatText(label, 16f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 16f;
            label.raycastTarget = true;
            Button labelButton = label.GetComponent<Button>();
            if (labelButton == null) labelButton = label.gameObject.AddComponent<Button>();
            labelButton.transition = Selectable.Transition.None;
            labelButton.targetGraphic = label;
        }

        FormatArrow(submitButton, questionPanel.transform);
        foreach (Button button in feedbackPanel.GetComponentsInChildren<Button>(true))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == this
                    && button.onClick.GetPersistentMethodName(i) == nameof(NextQuestion))
                    FormatArrow(button, feedbackPanel.transform);
            }
        }

        Place(resultText.rectTransform, feedbackPanel.transform, 112f, 112f, 480f, 40f);
        FormatText(resultText, 22f);
        resultText.alignment = TextAlignmentOptions.Center;
        Place(finalScoreText.rectTransform, feedbackQuestionText.transform.parent, 0f, 0f, 360f, 180f);
        FormatText(finalScoreText, 20f);
        finalScoreText.color = feedbackQuestionText.color;
        finalScoreText.alignment = TextAlignmentOptions.Center;
        finalScoreText.overflowMode = TextOverflowModes.Truncate;

        explanationText.gameObject.SetActive(false);
        RectTransform hintRect = NewRect("FeedbackPageHint", feedbackPanel.transform);
        Place(hintRect, feedbackPanel.transform, 112f, 500f, 480f, 32f);
        feedbackHint = hintRect.gameObject.AddComponent<TextMeshProUGUI>();
        feedbackHint.font = resultText.font;
        feedbackHint.color = resultText.color;
        FormatText(feedbackHint, 18f);
        feedbackHint.alignment = TextAlignmentOptions.Center;
        Debug.Log("Signal Quest layout v5: text fits the white area, larger navigation text, and score inside the box.", this);
    }

    static void FitPanel(GameObject panel)
    {
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(704f, 704f);
    }

    void FormatQuestion(TMP_Text label, Transform panel, bool isFeedback)
    {
        RectTransform box = label.transform.parent as RectTransform;
        // The original 32x20 box is now 480x300: exactly 15x in both axes.
        Place(box, panel, 112f, isFeedback ? 176f : 96f, 480f, 300f);
        KeepOriginalShape(box.GetComponent<Image>());
        // Measured against the white pixels in the original 32x20 image:
        // the rectangle x=4..27, y=4..15 is entirely white. At 15x this is
        // a 360x180 safe area with 60-unit insets, away from stepped corners.
        RectTransform safeArea = NewRect("WhiteBoxTextArea", box);
        Place(safeArea, box, 60f, 60f, 360f, 180f);
        safeArea.gameObject.AddComponent<RectMask2D>();
        Place(label.rectTransform, safeArea, 0f, 0f, 360f, 180f);
        FormatText(label, isFeedback ? 16f : 18f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = false;
        label.overflowMode = isFeedback ? TextOverflowModes.Page : TextOverflowModes.Truncate;
        label.pageToDisplay = 1;
    }

    // Use the actual TMP font metrics, rather than guessing from string length.
    // Feedback still has pages if an unusually long explanation exceeds the
    // safe area even at the minimum readable size.
    static void FitLabelToBox(TMP_Text label, float maximumSize, float minimumSize)
    {
        label.enableAutoSizing = false;
        float width = label.rectTransform.rect.width;
        float height = label.rectTransform.rect.height;
        for (float size = maximumSize; size >= minimumSize; size -= 1f)
        {
            label.fontSize = size;
            Vector2 needed = label.GetPreferredValues(label.text, width, Mathf.Infinity);
            if (needed.y <= height - 2f) return;
        }
        label.fontSize = minimumSize;
    }

    // Original artwork, with uniform magnification only.
    static void KeepOriginalShape(Image image)
    {
        if (image == null) return;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.pixelsPerUnitMultiplier = 1f;
    }

    static void FormatArrow(Button button, Transform panel)
    {
        Place(button.GetComponent<RectTransform>(), panel, 584f, 612f, 60f, 54f);
        Image image = button.targetGraphic as Image;
        KeepOriginalShape(image);
    }

    static void FormatText(TMP_Text label, float size)
    {
        label.rectTransform.localScale = Vector3.one;
        // Keep the assigned pixel font and use its OWN atlas material.
        if (label.font != null) label.fontSharedMaterial = label.font.material;
        label.fontSize = size;
        label.enableAutoSizing = false;
        label.margin = Vector4.zero;
        label.characterSpacing = 0f;
        label.wordSpacing = 0f;
        label.lineSpacing = 0f;
        label.paragraphSpacing = 0f;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
    }

    void BuildBackdrop(Transform parent)
    {
        RectTransform rect = NewRect("LessonBackdrop", parent);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.025f, 0.035f, 0.055f, 0.94f);
        image.raycastTarget = true;
        backdrop = rect.gameObject;
    }

    static RectTransform NewRect(string objectName, Transform parent)
    {
        RectTransform rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static void Place(RectTransform rect, Transform parent, float x, float y, float width, float height)
    {
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    void OnDisable()
    {
        if (backdrop != null) backdrop.SetActive(false);
    }

}
