using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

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

    private MultipleChoiceQuestion currentQuestion;
    private int selectedChoiceIndex = -1;

    public TMP_Text finalScoreText;

    void Start()
    {
        questionPanel.SetActive(false);
        feedbackPanel.SetActive(false);
        SettingsState.quizUIOpen = false;
    }

    public void ShowQuestion(MultipleChoiceQuestion question)
    {
        SettingsState.quizUIOpen = true;
        currentQuestion = question;
        selectedChoiceIndex = -1;

        feedbackPanel.SetActive(false);
        questionPanel.SetActive(true);

        SetQuestionText(questionText, question.questionText);        submitButton.interactable = false;
        finalScoreText.gameObject.SetActive(false);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int buttonIndex = i;

            answerButtons[i].gameObject.SetActive(i < question.choices.Count);

            if (i < question.choices.Count)
            {
                TMP_Text buttonText =
                    answerButtons[i].GetComponentInChildren<TMP_Text>();

                buttonText.text = question.choices[i];

                answerButtons[i].onClick.RemoveAllListeners();
                answerButtons[i].onClick.AddListener(
                    () => SelectAnswer(buttonIndex)
                );
            }
        }
    }

    void SelectAnswer(int index)
    {
        selectedChoiceIndex = index;
        submitButton.interactable = true;
    }

    public void SubmitAnswer()
    {
        if (selectedChoiceIndex == -1)
            return;

        bool correct =
            selectedChoiceIndex == currentQuestion.correctChoiceIndex;

        questionGenerator.RecordAnswer(correct);

        ShowFeedback(correct);
    }

    void ShowFeedback(bool correct)
    {
        questionPanel.SetActive(false);
        feedbackPanel.SetActive(true);

        feedbackQuestionText.text = currentQuestion.questionText;

        if (correct)
        {
            resultText.gameObject.SetActive(true);
            resultText.text = "Correct!";

            explanationText.gameObject.SetActive(false);
        }
        else
        {
            resultText.gameObject.SetActive(false);

            explanationText.gameObject.SetActive(true);
            explanationText.text = currentQuestion.explanation;

        }

        if (questionGenerator.IsLastQuestion)
{
    finalScoreText.gameObject.SetActive(true);

    if (questionGenerator.HasPassed)
    {
    finalScoreText.text =
        "Quiz complete — you passed!\nScore: " +
        questionGenerator.correctAnswers +
        " / " +
        questionGenerator.maxQuestions;

    Player player = FindFirstObjectByType<Player>();

    if (player != null)
    {
        player.MarkLessonPassed(questionGenerator.ActiveLesson);
        SaveSystem.SavePlayer(player);
    }
    }
    else
    {
        finalScoreText.text =
            "Quiz complete.\nScore: " +
            questionGenerator.correctAnswers +
            " / " +
            questionGenerator.maxQuestions +
            "\nYou need at least " +
            questionGenerator.passingScore +
            " correct answers to pass.";
    }
}
else
{
    finalScoreText.gameObject.SetActive(false);
}
    }

void SetQuestionText(TMP_Text label, string text)
{
    label.text = text.Replace("\n", " ").Replace("\r", "");

    Canvas.ForceUpdateCanvases();
    label.ForceMeshUpdate();

    if (label.textInfo.lineCount <= 1)
{
    // Horizontally centered, vertically centered.
    label.alignment = TextAlignmentOptions.Center;
}
else
{
    // Horizontally centered, vertically at the top.
    label.alignment = TextAlignmentOptions.Top;
}
}
    public void NextQuestion()
{
    bool openedNextQuestion =
        questionGenerator.OpenNextQuestion();

    if (!openedNextQuestion)
    {
        CloseQuestion();
    }
}

    public void CloseQuestion()
{
    SettingsState.quizUIOpen = false;

    questionPanel.SetActive(false);
    feedbackPanel.SetActive(false);
}
}