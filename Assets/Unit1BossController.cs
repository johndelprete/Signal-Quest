using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Paste into the existing Assets/Unit1BossController.cs asset.
// Preserves the original ten questions, accepted answers and randomization.
public class Unit1BossController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject multipleChoicePanel;
    public GameObject shortAnswerPanel;
    public GameObject feedbackPanel;
    [Header("Multiple Choice")]
    public TMP_Text multipleChoiceQuestionText;
    public Button[] answerButtons;
    public TMP_Text[] answerLabels;
    public Button multipleChoiceSubmitButton;
    [Header("Short Answer")]
    public TMP_Text shortAnswerQuestionText;
    public TMP_InputField shortAnswerInput;
    public Button shortAnswerSubmitButton;
    [Header("Feedback")]
    public TMP_Text feedbackQuestionText;
    public TMP_Text resultText;
    public TMP_Text explanationText;
    public TMP_Text scoreText;
    public Button nextButton;
    [Header("Boss Results")]
    public int passingScore = 7;

    private List<BossQuestion> bossQuestions = new List<BossQuestion>();
    private int currentQuestionIndex;
    private int selectedChoiceIndex = -1;
    private int correctAnswers;
    private bool bossIsComplete;
    private bool bossOpen;
    private bool answerSubmitted;
    private int feedbackPage = 1;
    private int feedbackPageCount = 1;
    private Sprite[] normalChoiceSprites;
    private GameObject backdrop;
    private TMP_Text multipleChoiceProgress;
    private TMP_Text shortAnswerProgress;
    private TMP_Text feedbackHint;

    void Start()
    {
        if (!ReferencesAreReady())
        {
            Debug.LogError("Unit1BossController: a required boss UI reference is missing in the Inspector.", this);
            enabled = false;
            return;
        }
        ApplyLayout();
        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(false);
        backdrop.SetActive(false);
        shortAnswerInput.onValueChanged.AddListener(OnAnswerChanged);
        shortAnswerInput.onSubmit.AddListener(OnAnswerSubmitted);
    }

    bool ReferencesAreReady()
    {
        if (multipleChoicePanel == null || shortAnswerPanel == null || feedbackPanel == null
            || multipleChoiceQuestionText == null || shortAnswerQuestionText == null
            || multipleChoiceSubmitButton == null || shortAnswerSubmitButton == null
            || shortAnswerInput == null || shortAnswerInput.textComponent == null
            || shortAnswerInput.textViewport == null || feedbackQuestionText == null
            || resultText == null || explanationText == null || scoreText == null || nextButton == null
            || answerButtons == null || answerLabels == null || answerButtons.Length == 0
            || answerButtons.Length != answerLabels.Length) return false;
        for (int i = 0; i < answerButtons.Length; i++)
            if (answerButtons[i] == null || answerLabels[i] == null) return false;
        return true;
    }

    public void StartBoss()
    {
        if (!enabled || bossOpen || SettingsState.quizUIOpen) return;
        SettingsState.quizUIOpen = true;
        bossOpen = true;
        bossIsComplete = false;
        BuildBossQuestions();
        currentQuestionIndex = 0;
        correctAnswers = 0;
        scoreText.gameObject.SetActive(false);
        backdrop.SetActive(true);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        ShowCurrentQuestion();
    }

    void ShowCurrentQuestion()
    {
        answerSubmitted = false;
        selectedChoiceIndex = -1;
        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(false);
        scoreText.gameObject.SetActive(false);
        feedbackQuestionText.gameObject.SetActive(true);
        BossQuestion question = bossQuestions[currentQuestionIndex];
        string progress = "BOSS  " + (currentQuestionIndex + 1) + " / " + bossQuestions.Count;
        multipleChoiceProgress.text = progress;
        shortAnswerProgress.text = progress;
        if (question.type == BossQuestionType.MultipleChoice) ShowMultipleChoiceQuestion(question);
        else ShowShortAnswerQuestion(question);
    }

    void ShowMultipleChoiceQuestion(BossQuestion question)
    {
        multipleChoicePanel.SetActive(true);
        SetQuestionText(multipleChoiceQuestionText, question.questionText);
        multipleChoiceSubmitButton.interactable = false;
        for (int i = 0; i < answerButtons.Length; i++)
        {
            int buttonIndex = i;
            Button button = answerButtons[i];
            bool hasChoice = i < question.choices.Count;
            button.gameObject.SetActive(hasChoice);
            Image icon = button.targetGraphic as Image;
            if (icon != null && normalChoiceSprites[i] != null)
            {
                icon.sprite = normalChoiceSprites[i];
                icon.overrideSprite = null;
            }
            if (!hasChoice) continue;
            answerLabels[i].text = question.choices[i];
            FitLabelToBox(answerLabels[i], 16f, 11f);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectMultipleChoiceAnswer(buttonIndex));
            Button labelButton = answerLabels[i].GetComponent<Button>();
            labelButton.onClick.RemoveAllListeners();
            labelButton.onClick.AddListener(() => SelectMultipleChoiceAnswer(buttonIndex));
        }
    }

    void SelectMultipleChoiceAnswer(int index)
    {
        if (answerSubmitted || !multipleChoicePanel.activeInHierarchy) return;
        selectedChoiceIndex = index;
        multipleChoiceSubmitButton.interactable = true;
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

    public void SubmitMultipleChoice()
    {
        if (!bossOpen || answerSubmitted || selectedChoiceIndex < 0 || !multipleChoicePanel.activeInHierarchy) return;
        BossQuestion question = bossQuestions[currentQuestionIndex];
        ShowFeedback(selectedChoiceIndex == question.correctChoiceIndex);
    }

    void ShowShortAnswerQuestion(BossQuestion question)
    {
        shortAnswerPanel.SetActive(true);
        SetQuestionText(shortAnswerQuestionText, question.questionText);
        shortAnswerInput.SetTextWithoutNotify("");
        shortAnswerSubmitButton.interactable = false;
        Canvas.ForceUpdateCanvases();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(shortAnswerInput.gameObject);
        shortAnswerInput.ActivateInputField();
    }

    void OnAnswerChanged(string value)
    {
        if (shortAnswerPanel.activeInHierarchy && !answerSubmitted)
            shortAnswerSubmitButton.interactable = !string.IsNullOrWhiteSpace(value);
    }

    void OnAnswerSubmitted(string value)
    {
        SubmitShortAnswer();
    }

    public void SubmitShortAnswer()
    {
        if (!bossOpen || answerSubmitted || !shortAnswerPanel.activeInHierarchy
            || string.IsNullOrWhiteSpace(shortAnswerInput.text)) return;
        BossQuestion question = bossQuestions[currentQuestionIndex];
        ShowFeedback(IsCorrectShortAnswer(question, shortAnswerInput.text));
    }

    void ShowFeedback(bool correct)
    {
        if (answerSubmitted) return;
        answerSubmitted = true;
        if (correct) correctAnswers++;
        multipleChoiceSubmitButton.interactable = false;
        shortAnswerSubmitButton.interactable = false;
        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(true);
        scoreText.gameObject.SetActive(false);
        explanationText.gameObject.SetActive(false);
        feedbackQuestionText.gameObject.SetActive(true);
        resultText.gameObject.SetActive(true);
        resultText.text = correct ? "Correct!" : "Let's review";
        BossQuestion question = bossQuestions[currentQuestionIndex];
        string explanation = question.explanation ?? "";
        if (string.IsNullOrWhiteSpace(explanation))
            explanation = question.type == BossQuestionType.MultipleChoice
                ? "Correct answer: " + question.choices[question.correctChoiceIndex]
                : "Accepted answer: " + question.acceptedAnswers[0];
        explanation = Regex.Replace(explanation.Replace("\r", ""), @"(?<!\n)\n(?!\n)", " ").Trim();
        explanation = Regex.Replace(explanation,
            @"^(?:Great attempt[.!]|Almost there[.!]|So close[.!]|Nice effort[.!]|Good try[.!]|Not quite[.!]|Let's try again[.!]|You're almost there[.!])\s*",
            "", RegexOptions.IgnoreCase);
        feedbackQuestionText.text = explanation;
        FitLabelToBox(feedbackQuestionText, 16f, 11f);
        feedbackPage = 1;
        feedbackQuestionText.pageToDisplay = 1;
        Canvas.ForceUpdateCanvases();
        feedbackQuestionText.ForceMeshUpdate();
        feedbackPageCount = Mathf.Max(1, feedbackQuestionText.textInfo.pageCount);
        nextButton.gameObject.SetActive(true);
        nextButton.interactable = true;
        UpdateFeedbackHint();
        StartCoroutine(ClearButtonSelection());
    }

    public void NextQuestion()
    {
        if (!bossOpen || !feedbackPanel.activeInHierarchy) return;
        if (bossIsComplete)
        {
            ExitBoss();
            return;
        }
        if (!answerSubmitted) return;
        if (feedbackPage < feedbackPageCount)
        {
            feedbackPage++;
            feedbackQuestionText.pageToDisplay = feedbackPage;
            UpdateFeedbackHint();
            return;
        }
        currentQuestionIndex++;
        if (currentQuestionIndex < bossQuestions.Count) ShowCurrentQuestion();
        else ShowBossComplete();
    }

    void UpdateFeedbackHint()
    {
        feedbackHint.text = feedbackPage < feedbackPageCount
            ? "Explanation " + feedbackPage + " / " + feedbackPageCount
            : currentQuestionIndex == bossQuestions.Count - 1 ? "View score" : "Next question";
    }

    void ShowBossComplete()
    {
        bossIsComplete = true;
        feedbackPanel.SetActive(true);
        feedbackQuestionText.gameObject.SetActive(false);
        resultText.gameObject.SetActive(false);
        explanationText.gameObject.SetActive(false);
        bool passed = correctAnswers >= passingScore;
        scoreText.text = (passed ? "Boss complete - you passed!" : "Boss not passed. You can retry.")
            + "\n\nFinal score: " + correctAnswers + " / " + bossQuestions.Count
            + "\nPassing score: " + passingScore + " / " + bossQuestions.Count;
        scoreText.gameObject.SetActive(true);
        FitLabelToBox(scoreText, 20f, 12f);
        feedbackHint.text = "Return to map";
        nextButton.gameObject.SetActive(true);
        nextButton.interactable = true;
        if (passed)
        {
            Player player = FindFirstObjectByType<Player>();
            if (player != null)
            {
                player.MarkUnit1BossPassed();
                SaveSystem.SavePlayer(player);
            }
        }
        StartCoroutine(ClearButtonSelection());
    }

    public void ContinueBoss()
    {
        NextQuestion();
    }

    public void ExitBoss()
    {
        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(false);
        if (backdrop != null) backdrop.SetActive(false);
        bossOpen = false;
        SettingsState.quizUIOpen = false;
    }

    void SetQuestionText(TMP_Text label, string text)
    {
        label.text = Regex.Replace((text ?? "").Replace("\r", ""), @"\n[ \t]*\n+", "\n").Trim();
        label.alignment = TextAlignmentOptions.Center;
        FitLabelToBox(label, 18f, 11f);
    }

    void ApplyLayout()
    {
        Canvas canvas = multipleChoicePanel.GetComponentInParent<Canvas>();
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
        else BuildBackdrop(multipleChoicePanel.transform.parent);
        FitPanel(multipleChoicePanel);
        FitPanel(shortAnswerPanel);
        FitPanel(feedbackPanel);
        KeepOriginalShape(multipleChoicePanel.GetComponent<Image>());
        KeepOriginalShape(shortAnswerPanel.GetComponent<Image>());
        KeepOriginalShape(feedbackPanel.GetComponent<Image>());
        FormatQuestion(multipleChoiceQuestionText, multipleChoicePanel.transform, false);
        FormatQuestion(shortAnswerQuestionText, shortAnswerPanel.transform, false);
        FormatQuestion(feedbackQuestionText, feedbackPanel.transform, true);
        normalChoiceSprites = new Sprite[answerButtons.Length];
        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];
            Place(button.GetComponent<RectTransform>(), multipleChoicePanel.transform, 128f, 420f + i * 42f, 28f, 24f);
            Image image = button.targetGraphic as Image;
            if (image != null)
            {
                normalChoiceSprites[i] = image.sprite;
                KeepOriginalShape(image);
            }
            TMP_Text label = answerLabels[i];
            Place(label.rectTransform, button.transform, 44f, -8f, 408f, 40f);
            FormatText(label, 16f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = true;
            Button labelButton = label.GetComponent<Button>();
            if (labelButton == null) labelButton = label.gameObject.AddComponent<Button>();
            labelButton.transition = Selectable.Transition.None;
            labelButton.targetGraphic = label;
        }
        FormatArrow(multipleChoiceSubmitButton, multipleChoicePanel.transform);
        FormatArrow(shortAnswerSubmitButton, shortAnswerPanel.transform);
        FormatArrow(nextButton, feedbackPanel.transform);
        Place(resultText.rectTransform, feedbackPanel.transform, 112f, 112f, 480f, 40f);
        FormatText(resultText, 22f);
        resultText.alignment = TextAlignmentOptions.Center;
        Place(scoreText.rectTransform, feedbackQuestionText.transform.parent, 0f, 0f, 360f, 180f);
        FormatText(scoreText, 20f);
        scoreText.color = feedbackQuestionText.color;
        scoreText.alignment = TextAlignmentOptions.Center;
        scoreText.overflowMode = TextOverflowModes.Truncate;
        explanationText.gameObject.SetActive(false);
        feedbackHint = MakeCaption("BossFeedbackHint", feedbackPanel.transform, 112f, 500f, 480f, 32f, 18f);
        multipleChoiceProgress = MakeCaption("BossProgress", multipleChoicePanel.transform, 128f, 66f, 448f, 24f, 14f);
        shortAnswerProgress = MakeCaption("BossProgress", shortAnswerPanel.transform, 128f, 66f, 448f, 24f, 14f);
        TMP_Text inputHint = MakeCaption("AnswerPrompt", shortAnswerPanel.transform, 128f, 420f, 448f, 28f, 18f);
        inputHint.text = "Your answer:";
        FormatAnswerInput();
        Debug.Log("Signal Quest boss layout v1: original art, fitted text, short answers, backdrop and score in the white box.", this);
    }

    void FormatAnswerInput()
    {
        Place(shortAnswerInput.GetComponent<RectTransform>(), shortAnswerPanel.transform, 128f, 464f, 448f, 56f);
        shortAnswerInput.lineType = TMP_InputField.LineType.SingleLine;
        // Keep the field's global font settings consistent with its pixel label,
        // including when the initially inactive panel is enabled for the first time.
        shortAnswerInput.SetGlobalFontAsset(shortAnswerInput.textComponent.font);
        shortAnswerInput.pointSize = 18f;
        StretchRect(shortAnswerInput.textViewport, shortAnswerInput.transform, 16f, 10f);
        TMP_Text value = shortAnswerInput.textComponent;
        StretchRect(value.rectTransform, shortAnswerInput.textViewport, 0f, 0f);
        FormatText(value, 18f);
        value.fontStyle = FontStyles.Normal;
        value.alignment = TextAlignmentOptions.MidlineLeft;
        value.textWrappingMode = TextWrappingModes.NoWrap;
        TMP_Text placeholder = shortAnswerInput.placeholder as TMP_Text;
        if (placeholder != null)
        {
            StretchRect(placeholder.rectTransform, shortAnswerInput.textViewport, 0f, 0f);
            FormatText(placeholder, 18f);
            placeholder.fontStyle = FontStyles.Normal;
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.text = "Enter answer...";
        }
    }

    TMP_Text MakeCaption(string objectName, Transform parent, float x, float y, float width, float height, float size)
    {
        RectTransform rect = NewRect(objectName, parent);
        Place(rect, parent, x, y, width, height);
        TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = resultText.font;
        label.color = resultText.color;
        FormatText(label, size);
        label.alignment = TextAlignmentOptions.Center;
        return label;
    }

    static void StretchRect(RectTransform rect, Transform parent, float horizontalPadding, float verticalPadding)
    {
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
        rect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
    }

    void OnDisable()
    {
        if (backdrop != null) backdrop.SetActive(false);
        if (bossOpen) SettingsState.quizUIOpen = false;
        bossOpen = false;
    }



    void BuildBossQuestions()
    {
        bossQuestions.Clear();

        List<BossQuestion> multipleChoiceQuestions =
            new List<BossQuestion>
        {
        CreateTransformedSamplingBossQuestion(),
        CreateAmplitudeAndPeriodBossQuestion(),
        CreatePulseAmplitudeShiftBossQuestion(),
        CreateSumPeriodBossQuestion(),
        CreatePulseSumTransformationBossQuestion()
        };

        List<BossQuestion> shortAnswerQuestions =
            new List<BossQuestion>
        {
        CreateShortAnswerTransformedValueQuestion(),
        CreateShortAnswerPeriodTransformationQuestion(),
        CreateShortAnswerUnitStepTransformQuestion(),
        CreateShortAnswerUnitStepParameterQuestion(),
        CreateShortAnswerSumPeriodQuestion()
        };

        // Randomize answer positions for every MC question.
        foreach (BossQuestion question in multipleChoiceQuestions)
        {
            ShuffleBossChoices(question);
        }

        // Randomize question order within each group.
        ShuffleBossQuestionList(multipleChoiceQuestions);
        ShuffleBossQuestionList(shortAnswerQuestions);

        // Keep all MC first, then all short answer.
        bossQuestions.AddRange(multipleChoiceQuestions);
        bossQuestions.AddRange(shortAnswerQuestions);
    }


    void ShuffleBossChoices(BossQuestion question)
    {
        string correctAnswer =
            question.choices[question.correctChoiceIndex];

        for (int i = 0; i < question.choices.Count; i++)
        {
            int randomIndex =
                Random.Range(i, question.choices.Count);

            string temporary = question.choices[i];
            question.choices[i] =
                question.choices[randomIndex];
            question.choices[randomIndex] = temporary;
        }

        question.correctChoiceIndex =
            question.choices.IndexOf(correctAnswer);
    }


    void ShuffleBossQuestionList(List<BossQuestion> questions)
    {
        for (int i = 0; i < questions.Count; i++)
        {
            int randomIndex =
                Random.Range(i, questions.Count);

            BossQuestion temporary = questions[i];
            questions[i] = questions[randomIndex];
            questions[randomIndex] = temporary;
        }
    }


    bool IsCorrectShortAnswer(
        BossQuestion question,
        string playerAnswer
    )
    {
        string cleanedAnswer =
            playerAnswer.Trim().ToLowerInvariant();

        foreach (string acceptedAnswer in question.acceptedAnswers)
        {
            if (cleanedAnswer ==
                acceptedAnswer.Trim().ToLowerInvariant())
            {
                return true;
            }
        }

        return false;
    }


    BossQuestion CreateTransformedSamplingBossQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.MultipleChoice;

        question.questionText =
            "Given the continuous-time signal:\n" +
            "x(t) = 2t + 1\n\n" +
            "The signal is transformed into:\n" +
            "y(t) = 3x(t - 2)\n\n" +
            "The transformed signal is sampled every 1 second, " +
            "starting at t = 0. What are the first four samples?";

        question.choices = new List<string>
        {
            "3, 9, 15, 21",
            "-9, -3, 3, 9",
            "-3, -1, 1, 3",
            "9, 15, 21, 27"
        };

        question.correctChoiceIndex = 1;

        question.explanation =
            "So close! Apply the time shift by replacing t\n" +
            "with (t-2), then multiply the entire expression by 3 to obtain\n" +
            "y(t) = 6t - 9. Evaluate the transformed signal at t = 0,1,2, and 3 to find" +
            "the first four samples." +
            "Correct Answer: -9, -3, 3, 9";

        return question;
    }

    BossQuestion CreateAmplitudeAndPeriodBossQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.MultipleChoice;

        question.questionText =
            "Given the signal:\n" +
            "x(t) = 4sin(2πt)\n\n" +
            "What are the amplitude and fundamental period of the " +
            "transformed signal:\n" +
            "y(t) = -2x(3t)?";

        question.choices = new List<string>
    {
        "Amplitude = 8, Period = 3 seconds",
        "Amplitude = 4, Period = 1/3 second",
        "Amplitude = 8, Period = 1/3 second",
        "Amplitude = 12, Period = 2 seconds"
    };

        question.correctChoiceIndex = 2;

        //new
        question.explanation =
            "Not quite! Remember that amplitude scaling affects the heigh of the signal " +
            "while time scaling affects its period. Multiplying by -2 results in an amplitude of 8," +
            "and replacing t with 3t reduces the fundamental period to 1/3 seconds." +
            "Correct Answer: Amplitude = 8, Period = 1/3 second";


        return question;
    }

    BossQuestion CreatePulseAmplitudeShiftBossQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.MultipleChoice;

        question.questionText =
            "A rectangular pulse is represented by:\n" +
            "x(t) = 3[u(t - 2) - u(t - 6)]\n\n" +
            "Which expression represents the signal after doubling " +
            "its amplitude and shifting it left by 3 seconds?";

        question.choices = new List<string>
    {
        "y(t) = 6[u(t + 1) - u(t - 3)]",
        "y(t) = 6[u(t - 5) - u(t - 9)]",
        "y(t) = 3[u(t + 1) - u(t - 3)]",
        "y(t) = 6[u(t - 2) - u(t - 6)]"
    };

        question.correctChoiceIndex = 0;

        //new
        question.explanation =
            "Not quite. In order to solve, double the amplitude\n" +
            "by multiplying the signal by 2. Shift left by 3 seconds\n" +
            "by replacing t with (t+3). Remember, a positive shift\n" +
            "inside the function moves the signal left.\n" +
            "Correct Answer: y(t) = 6[u(t + 1) - u(t - 3)]";



        return question;
    }

    BossQuestion CreateSumPeriodBossQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.MultipleChoice;

        question.questionText =
            "Two sinusoidal signals are defined as:\n" +
            "x(t) = 3sin(πt)\n" +
            "v(t) = 2cos((2πt) / 3)\n\n" +
            "What is the fundamental period of their sum?";

        question.choices = new List<string>
    {
        "5 seconds",
        "6 seconds",
        "3 seconds",
        "2 seconds"
    };

        question.correctChoiceIndex = 1;

        //new
        question.explanation =
            "Good try! For this question, use T = 2π/ω to find\n" +
            "each signal's fundamental period. The individual periods are 2 and 3 seconds.\n" +
            "Find their least common multiple to determine when both signal\n" +
            "repeat together.\n" +
            "Correct Answer: 6 seconds";

        return question;
    }

    BossQuestion CreatePulseSumTransformationBossQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.MultipleChoice;

        question.questionText =
            "Two rectangular pulses are added together.\n\n" +
            "Pulse A has an amplitude of 4 and extends from t = 0 to t = 6.\n" +
            "Pulse B has an amplitude of -2 and extends from t = 2 to t = 8.\n\n" +
            "Their sum is defined as x(t). What is the value of y(2) if:\n" +
            "y(t) = 3x(2t)?";

        question.choices = new List<string>
    {
        "6",
        "12",
        "18",
        "-6"
    };

        question.correctChoiceIndex = 0;

        //new
        question.explanation =
            "Let's try again. Substitute t = 2 into y(t) = 3x(2t)\n" +
            "to obtain y(2) = 3x(4). Both pulses overlap at t = 4, so add\n" +
            "their amplitudes: 4 + (-2) = 2. Then multiply by 3.\n" +
            "Correct Answer: 6";



        return question;
    }

    BossQuestion CreateShortAnswerTransformedValueQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.ShortAnswer;

        question.questionText =
            "Given: x(t) = 2t² + 3 and y(t) = -2x(t - 1),\n" +
            "Calculate y(3).";

        question.acceptedAnswers = new List<string>
    {
        "-22",
        "-22.0"
    };

        //new
        question.explanation =
            "Not quite. Substitute t = 3 into y(t) to obtain y(3) = -2x(2).\n" +
            "Evaluate x(2) = 2(2^2) + 3 = 11, then multiply by -2.\n" +
            "Remember to apply the time shift before scaling the ampltiude.\n" +
            "Correct Answer: -22";



        return question;
    }

    BossQuestion CreateShortAnswerPeriodTransformationQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.ShortAnswer;

        question.questionText =
            "A signal has a fundamental period of 18 seconds.\n\n" +
            "It undergoes the transformation:\n" +
            "y(t) = 5x(3t - 6)\n\n" +
            "What is the new fundamental period in seconds?";

        question.acceptedAnswers = new List<string>
    {
        "6",
        "6.0",
        "6 seconds"
    };

        //new
        question.explanation =
            "You're almost there! Time scaling changes the fundamental period,\n" +
            "while amplitude scaling and time shifting do not.\n" +
            "Since t is multiplied by 3, the signal is compressed by a factor of 3.\n" +
            "Divide the original period by 3: 18/3 = 6.\n" +
            "Correct Answer: 6 seconds";



        return question;
    }

    BossQuestion CreateShortAnswerUnitStepTransformQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.ShortAnswer;

        question.questionText =
            "Given the signal:\n" +
            "x(t) = 5u(t + 2) - 3u(t - 1) + 4u(t - 4)\n\n" +
            "and the transformation:\n" +
            "y(t) = 2x(t - 3)\n\n" +
            "Calculate y(6).";

        question.acceptedAnswers = new List<string>
    {
        "4",
        "4.0"
    };

        //new
        question.explanation =
            "Good try! Subtitute t = 6 to obtain y(6) = 2x(3).\n" +
            "Remember, u(t) = 1 for positive inputs and 0 for negative inputs.\n" +
            "Evaluate x(3) = 5(1) - 3(1) + 4(0) = 2,\n" +
            "then multiply by 2. \n" +
            "Correct Answer: 4";



        return question;
    }
    BossQuestion CreateShortAnswerUnitStepParameterQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.ShortAnswer;

        question.questionText =
            "Given the signal:\n" +
            "x(t) = 9u(t - 1) - 4u(t - 3) - Au(t - 6)\n\n" +
            "Determine the value of A that makes the signal equal " +
            "to zero for all t > 6.";

        question.acceptedAnswers = new List<string>
    {
        "5",
        "5.0",
        "A = 5",
        "A = 5.0"
    };

        //new
        question.explanation =
            "Let's try again. For t > 6, all three unit step functions equal 1.\n" +
            "Simplify the expression to 9 - 4 - A = 0, then solve for A.\n" +
            "Remember, the final step must cancel the remaining amplitude to bring\n" +
            "the signal back to zero.\n" +
            "Correct Answer: A = 5";



        return question;
    }

    BossQuestion CreateShortAnswerSumPeriodQuestion()
    {
        BossQuestion question = new BossQuestion();

        question.type = BossQuestionType.ShortAnswer;

        question.questionText =
            "Given the signal:\n" +
            "x(t) = sin(πt / 2) + cos(πt / 3)\n\n" +
            "Calculate its fundamental period in seconds.";

        question.acceptedAnswers = new List<string>
    {
        "12",
        "12.0",
        "12 seconds"
    };

        //new
        question.explanation =
            "Good try! Use T = 2π/ω to calculate each sinusoidal's\n" +
            "fundamental period. The sine wave has a period of 4 seconds," +
            "and the cosine wave has a period of 6 seconds.\n" +
            "Find their least common multiple to determine when both signals\n" +
            "repeat together.\n" +
            "Correct Answer: 12 seconds";

        return question;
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
        RectTransform rect = NewRect("BossBackdrop", parent);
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


    IEnumerator ClearButtonSelection()
    {
        yield return null;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }


}
