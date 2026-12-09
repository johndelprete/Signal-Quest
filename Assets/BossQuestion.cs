using System.Collections.Generic;

public enum BossQuestionType
{
    MultipleChoice,
    ShortAnswer
}

public class BossQuestion
{
    public BossQuestionType type;

    public string questionText;
    public string explanation;
    public string studyTip;

    // Used only by multiple-choice questions.
    public List<string> choices;
    public int correctChoiceIndex;

    // Used only by short-answer questions.
    public List<string> acceptedAnswers;

    bool IsCorrectShortAnswer(BossQuestion question, string playerAnswer)
{
    string cleanedAnswer =
        playerAnswer.Trim().ToLower();

    foreach (string acceptedAnswer in question.acceptedAnswers)
    {
        if (cleanedAnswer ==
            acceptedAnswer.Trim().ToLower())
        {
            return true;
        }
    }

    return false;
}
}

