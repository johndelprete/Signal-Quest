using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using UnityEngine.EventSystems;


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

    private List<BossQuestion> bossQuestions =
        new List<BossQuestion>();

    private int currentQuestionIndex;
    private int selectedChoiceIndex = -1;
    private int correctAnswers;

    [Header("Boss Results")]
    public int passingScore = 7;
    private bool bossIsComplete;

    
    

    void Start()
    {
        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(false);

    }

    public void StartBoss()
    {
        SettingsState.quizUIOpen = true;
        bossIsComplete = false;
        BuildBossQuestions();
        scoreText.gameObject.SetActive(false);
        currentQuestionIndex = 0;
        correctAnswers = 0;

        ShowCurrentQuestion();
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

    void ShowCurrentQuestion()
    {
        BossQuestion question =
            bossQuestions[currentQuestionIndex];

        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(false);

        if (question.type == BossQuestionType.MultipleChoice)
        {
            ShowMultipleChoiceQuestion(question);
        }
        else
        {
            ShowShortAnswerQuestion(question);
        }
    }

    void ShowMultipleChoiceQuestion(BossQuestion question)
    {
        selectedChoiceIndex = -1;

        multipleChoicePanel.SetActive(true);
        SetQuestionText(
    multipleChoiceQuestionText,
    question.questionText
    );
        multipleChoiceQuestionText.alignment = TextAlignmentOptions.Center;
        multipleChoiceSubmitButton.interactable = false;

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int buttonIndex = i;

            bool hasChoice = i < question.choices.Count;

            answerButtons[i].gameObject.SetActive(hasChoice);

            if (hasChoice)
            {
                answerLabels[i].text = question.choices[i];

                answerButtons[i].onClick.RemoveAllListeners();
                answerButtons[i].onClick.AddListener(
                    () => SelectMultipleChoiceAnswer(buttonIndex)
                );
            }
        }
    }

    void SelectMultipleChoiceAnswer(int index)
    {
        selectedChoiceIndex = index;
        multipleChoiceSubmitButton.interactable = true;
    }

    public void SubmitMultipleChoice()
    {
        if (selectedChoiceIndex == -1)
            return;

        BossQuestion question =
            bossQuestions[currentQuestionIndex];

        bool correct =
            selectedChoiceIndex == question.correctChoiceIndex;

        ShowFeedback(correct);
    }

    void ShowShortAnswerQuestion(BossQuestion question)
    {
        shortAnswerPanel.SetActive(true);
        SetQuestionText(
    shortAnswerQuestionText,
    question.questionText
);

        shortAnswerInput.text = "";
        shortAnswerSubmitButton.interactable = true;
    }

    public void SubmitShortAnswer()
    {
        BossQuestion question =
            bossQuestions[currentQuestionIndex];

        bool correct =
            IsCorrectShortAnswer(
                question,
                shortAnswerInput.text
            );

        ShowFeedback(correct);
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

    void ShowFeedback(bool correct)
    {
        BossQuestion question =
            bossQuestions[currentQuestionIndex];

        multipleChoicePanel.SetActive(false);
        shortAnswerPanel.SetActive(false);
        feedbackPanel.SetActive(true);

        feedbackQuestionText.text = question.questionText;

        feedbackQuestionText.alignment =
    multipleChoiceQuestionText.alignment;

        if (correct)
        {
            correctAnswers++;

            resultText.gameObject.SetActive(true);
            resultText.text = "Correct!";

            explanationText.gameObject.SetActive(false);
        }
        else
        {
            resultText.gameObject.SetActive(false);

            explanationText.gameObject.SetActive(true);
            explanationText.text = question.explanation;

        }

        explanationText.text = question.explanation;

        scoreText.gameObject.SetActive(false);

        nextButton.gameObject.SetActive(true);
        StartCoroutine(ClearButtonSelection());
    }

    public void NextQuestion()
{
    // The same arrow exits once the final score is on screen.
    if (bossIsComplete)
    {
        ExitBoss();
        return;
    }

    currentQuestionIndex++;

    if (currentQuestionIndex < bossQuestions.Count)
    {
        ShowCurrentQuestion();
    }
    else
    {
        ShowBossComplete();
    }
}

    void ShowBossComplete()
{
    bossIsComplete = true;
    feedbackPanel.SetActive(true);

    bool passed = correctAnswers >= passingScore;

    resultText.gameObject.SetActive(true);

    if (passed)
    {
        resultText.text = "Boss complete — you passed!";

        Player player = FindFirstObjectByType<Player>();

        if (player != null)
        {
            player.MarkUnit1BossPassed();
            SaveSystem.SavePlayer(player);
        }
    }
    else
    {
        resultText.text = "Boss incomplete — not passed.";
    }

    explanationText.gameObject.SetActive(true);
    explanationText.text = "";

    scoreText.gameObject.SetActive(true);
    scoreText.text =
        "Final score: " +
        correctAnswers +
        " / " +
        bossQuestions.Count +
        "\nPassing score: " +
        passingScore +
        " / " + 
        bossQuestions.Count;
    
    nextButton.gameObject.SetActive(true);
    nextButton.interactable = true;

    StartCoroutine(ClearButtonSelection());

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

void SetQuestionText(TMP_Text label, string text)
{
    label.text =
        text.Replace("\n", " ").Replace("\r", "");

    Canvas.ForceUpdateCanvases();
    label.ForceMeshUpdate();

    if (label.textInfo.lineCount <= 1)
    {
        // Left aligned, vertically centered.
        label.alignment = TextAlignmentOptions.Left;
    }
    else
    {
        // Left aligned, vertically at the top.
        label.alignment = TextAlignmentOptions.TopLeft;
    }
}

public void ContinueBoss()
{
    if (bossIsComplete)
    {
        ExitBoss();
        return;
    }

    feedbackPanel.SetActive(false);
    NextQuestion();
}

public void ExitBoss()
{
    multipleChoicePanel.SetActive(false);
    shortAnswerPanel.SetActive(false);
    feedbackPanel.SetActive(false);

    SettingsState.quizUIOpen = false;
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