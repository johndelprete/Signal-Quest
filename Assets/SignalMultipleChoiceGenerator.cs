using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SignalMultipleChoiceGenerator : MonoBehaviour
{
    public MultipleChoiceQuizUI quizUI;

    public int maxQuestions = 5;
    private int questionsAsked = 0;
    public int passingScore = 3;

    public int correctAnswers = 0;

    public bool IsLastQuestion => questionsAsked >= maxQuestions;
    public bool HasPassed => correctAnswers >= passingScore;

    private int activeLesson = 1;
    private int lastLesson2QuestionType = -1;

    private List<int> lesson1QuestionOrder = new List<int>();

    private const int Lesson1QuestionTypeCount = 6;

    private List<int> lesson2QuestionOrder = new List<int>();

    private const int Lesson2QuestionCount = 5;

    private List<int> lesson3QuestionOrder = new List<int>();

    private const int Lesson3QuestionCount = 5; 

    private List<int> lesson4QuestionOrder = new List<int>();

    private const int Lesson4QuestionCount = 5;

    private List<int> lesson5QuestionOrder = new List<int>();

    private const int Lesson5QuestionCount = 6;
    public int ActiveLesson => activeLesson;

    private Dictionary<int, int> originalSignal =
        new Dictionary<int, int>()
        {
            { -3, 0 }, 
            { -2, 0 },
            { -1, 0 },
            { 0, 0 },
            { 1, 1 },
            { 2, 2 },
            { 3, 0 },
            { 4, 0 },
            { 5, 0 }
        };

    public bool OpenLesson1Question()
{
    if (questionsAsked >= maxQuestions ||
        lesson1QuestionOrder.Count == 0)
    {
        return false;
    }

    int questionType = lesson1QuestionOrder[0];
    lesson1QuestionOrder.RemoveAt(0);

    questionsAsked++;

    if (questionType == 1)
    {
        quizUI.ShowQuestion(CreateQuantizationQuestion());
        return true;
    }

    if (questionType == 2)
    {
        quizUI.ShowQuestion(CreateSampledExpressionQuestion());
        return true;
    }

    if (questionType == 3)
    {
        quizUI.ShowQuestion(CreateSampleValueQuestion());
        return true;
    }

    if (questionType == 4)
    {
        quizUI.ShowQuestion(CreateDigitalSamplesQuestion());
        return true;
    }

    if (questionType == 5)
    {
        quizUI.ShowQuestion(CreateSamplingFrequencyQuestion());
        return true;
    }

    // Question type 6: your original dynamic transformation question.
    int[] possibleQuestionIndices = { -3, -2, -1, 0, 1, 2, 3 };

    int askedN = possibleQuestionIndices[
        Random.Range(0, possibleQuestionIndices.Length)
    ];

    bool useReverseAndShift = Random.value > 0.5f;

    int sourceIndex;
    string transformationText;

    if (useReverseAndShift)
    {
        sourceIndex = -askedN + 4;
        transformationText = "y(t) = x(-t + 4)";
    }
    else
    {
        sourceIndex = askedN - 2;
        transformationText = "y(t) = x(t - 2)";
    }

    int correctValue = GetSignalValue(sourceIndex);

    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the original signal:\n" +
        "x(t) = u(t) + u(t - 1) - 2u(t - 2)\n\n" +
        "What is y(" + askedN + ") if " +
        transformationText + "?";

    question.choices = CreateChoices(correctValue);

    question.correctChoiceIndex =
        question.choices.IndexOf(correctValue.ToString());

    question.explanation =
        "First transform the original signal as needed. " +
        "Substitute t = " + askedN +
        " into the transformation. This gives x(" +
        sourceIndex + ") = " + correctValue + ".";

    quizUI.ShowQuestion(question);

    return true;
}

    public bool OpenLesson2Question()
{
    if (questionsAsked >= maxQuestions ||
        lesson2QuestionOrder.Count == 0)
    {
        return false;
    }

    int questionType = lesson2QuestionOrder[0];
    lesson2QuestionOrder.RemoveAt(0);

    questionsAsked++;

    if (questionType == 0)
    {
        quizUI.ShowQuestion(CreateSineAmplitudeQuestion());
    }
    else if (questionType == 1)
    {
        quizUI.ShowQuestion(CreateUnitStepValueQuestion());
    }
    else if (questionType == 2)
    {
        quizUI.ShowQuestion(CreateSinusoidRangeQuestion());
    }
    else if (questionType == 3)
    {
        quizUI.ShowQuestion(CreateSinusoidFrequencyQuestion());
    }
    else if (questionType == 4)
    {
        quizUI.ShowQuestion(CreateOscillationCountQuestion());
    }

    return true;
}

    MultipleChoiceQuestion CreateSineAmplitudeQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "What is the maximum value of:\n" +
        "x(t) = 4sin(3t)?";

    question.choices = new List<string>
    {
        "3",
        "7",
        "12",
        "4"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "So close! The magnitude of the sine function ranges from -1 to 1.\n" +
        "The coefficient of 4 determines the ampltiude, so the max value is\n" +
        "4 x 1 = 4. Remember, the coefficient inside the sine function affects frequency, not ampltiude.\n" +
        "Correct Answer: 4";

    question.studyTip =
        "Review amplitude, frequency, and phase shift in sinusoidal signals.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateTimeReversalShiftQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A rectangular pulse extends from t = 1 to t = 4.\n\n" +
        "What is its new interval after applying:\n" +
        "y(t) = x(3 - t)?";

    question.choices = new List<string>
    {
        "t = -4 to t = -1",
        "t = 4 to t = 7",
        "t = -2 to t = 1",
        "t = -1 to t = 2"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Not quite. The transformation y(t) = x(3-t)\n" +
        "combines time reversal and a shift to the right by 3 seconds.\n" +
        "First, reverse the original interval from\n" +
        "[1,4] to [-4,-1]. Then add 3 to both endpoints.\n" +
        "Correct Answer: t = -1 to t = 2.";

    question.studyTip =
        "For x(a - t), set the inside expression equal to the original " +
        "time interval and solve the inequalities carefully.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateUnitStepValuesQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the signal:\n" +
        "x(t) = 2u(t) + 4u(t - 2) - 3u(t - 5)\n\n" +
        "What are the values of x(1), x(3), and x(6), respectively?";

    question.choices = new List<string>
    {
        "2, 4, 3",
        "0, 6, 3",
        "2, 6, 9",
        "2, 6, 3"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "So close! Remember, a unit step equals 1 when its argument\n" +
        "is positive and 0 when negative. Substitute each time value\n" +
        "and add or subtract the contributions of all active step units.\n" +
        "2(1) + 4(0) - 3(0) = 2. 2(1) + 4(1) - 3(0) = 6. 2(1) + 4(1) - 3(1) = 3.\n" +
        "Correct Answer: 2, 6, 3";

    question.studyTip =
        "For sums of shifted unit steps, evaluate each unit-step term " +
        "at the requested time before adding the amplitudes.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateSignalSubtractionQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the two signals:\n" +
        "x(t) = 3t + 2\n" +
        "v(t) = 2t - 1\n\n" +
        "If y(t) = x(t) - v(t), what is y(4)?";

    question.choices = new List<string>
    {
        "5",
        "7",
        "9",
        "21"
    };

    question.correctChoiceIndex = 1;

    //new
    question.explanation =
        "Nice try! Evaluate both signals at t=4\n" +
        "before subtracting. The first signal equals\n" +
        "3(4) + 2 = 14, and the second equals 2(4) - 1 = 7.\n" +
        "Subtract the second signal from the first: y(4) = 14 - 7.\n" +
        "Correct Answer: 7";

    question.studyTip =
        "For signal addition or subtraction, evaluate both signals " +
        "at the same time value before combining them.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateNegativeRectangularPulseQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Which expression represents a rectangular pulse with \n" +
        "an amplitude of -4 that begins at t = 2 and ends at t = 6?";

    question.choices = new List<string>
    {
        "x(t) = 4[u(t - 2) - u(t - 6)]",
        "x(t) = 4[u(t - 2) + u(t - 6)]",
        "x(t) = 4[u(t - 2) + u(t + 6)]",
        "x(t) = -4[u(t - 2) - u(t - 6)]"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Good try! A rectangular pulse is created by subtracting two unit" +
        "step functions. Use u(t-2) to turn the signal on at t=2 and \n" +
        "subtract u(t-6) to turn it off at t=6. Multiply by \n" +
        "-4 to achieve the desired negative amplitude.\n" +
        "Correct Answer: x(t) = -4[u(t-2) - u(t-6)]";

    question.studyTip =
        "A[u(t - a) - u(t - b)] creates a pulse with amplitude A " +
        "from t = a to t = b.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateUnitStepEvaluationQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the signal:\n" +
        "x(t) = 7u(t - 1) - 3u(t - 3) - 4u(t - 6)\n\n" +
        "What is the value of x(4)?";

    question.choices = new List<string>
    {
        "4",
        "7",
        "0",
        "10"
    };

    question.correctChoiceIndex = 0;

    //new
    question.explanation =
        "Good try! Remember, a unit step function equals 1 when\n" +
        "its input is positive and 0 when its input is negative.\n" +
        "Substitute t = 4 to obtain\n" +
        "x(4) = 7(1) - 3(1) - 4(0) = 4.\n\n" +
        "Only the first two step functions are active.\n" +
        "Correct Answer: 4";

    question.studyTip =
        "For each shifted unit step u(t - a), it equals 0 before t = a " +
        "and 1 at and after t = a.";

    ShuffleChoices(question);

    return question;
}
    //yes
    MultipleChoiceQuestion CreatePeriodicValueQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A signal has a fundamental period of 5 seconds.\n\n" +
        "If x(2) = 7, what is the value of x(17)?";

    question.choices = new List<string>
    {
        "2",
        "5",
        "7",
        "17"
    };

    question.correctChoiceIndex = 2;

    //new
    question.explanation =
        "Nice try! A periodic signal repeats its values\n" +
        "after every fundamental period. Since 17 - 2 = 15 seconds,\n" +
        "exactly three periods of 5 seconds have passed.\n" +
        "Therefore, x(17) has the same value as x(2).\n" +
        "Correct Answer: 7";

    question.studyTip =
        "For periodic signals, times separated by an integer multiple " +
        "of the period have the same signal value.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateTimeScaledPeriodQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A signal x(t) has a fundamental period of 12 seconds.\n\n" +
        "What is the fundamental period of the transformed signal:\n" +
        "y(t) = 3x(4t)?";

    question.choices = new List<string>
    {
        "48 seconds",
        "3 seconds",
        "4 seconds",
        "36 seconds"
    };

    question.correctChoiceIndex = 1;

    //new
    question.explanation =
        "Good effort! The coefficient of 3 changes the amplitude, not the period.\n" +
        "The factor of 4 inside the function compresses the signal in time\n" +
        "by a factor of 4. Divide the original fundamental period by 4: 12/4 = 3\n" +
        "Correct Answer: 3 seconds.";

    question.studyTip =
        "For x(at), time is scaled by a and the period becomes T / |a|. " +
        "Amplitude multipliers do not change the period.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateShortestPeriodQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Which of the following signals has the shortest " +
        "fundamental period?";

    question.choices = new List<string>
    {
        "x(t) = 2sin(2πt)",
        "x(t) = 4sin(4πt)",
        "x(t) = 3sin(10πt)",
        "x(t) = 6sin(6πt)"
    };

    question.correctChoiceIndex = 2;

    //new
    question.explanation =
        "Good try! Remember, the fundamental period is calculated\n" +
        "using T = 2π/ω. The signal with the highest angular\n" +
        "frequency has the shortest period. Amplitude\n" +
        "does not affect the period.\n" +
        "Correct Answer: x(t) = 3sin(10πt)";

    question.studyTip =
        "For sinusoidal signals, higher frequency means a shorter period. " +
        "Use T = 1/f.";

    ShuffleChoices(question);

    return question;
}

MultipleChoiceQuestion CreatePhaseShiftPeriodQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Consider the following two signals:\n" +
        "x(t) = sin(6πt)\n" +
        "v(t) = sin(6πt + π/2)\n\n" +
        "How do their fundamental periods compare?";

    question.choices = new List<string>
    {
        "The second signal has twice the period of the first",
        "The second signal has half the period of the first",
        "The second signal is aperiodic",
        "Both signals have the same fundamental period"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Let's try again. A phase shift changes the\n" +
        "position of a sinusoidal signal but does.\n\n" +
        "not affect its fundamental period. Use T = 2π/ω.\n" +
        "Since both signals have the same angular frequency of\n" +
        "6π, the both have a fundamental period of 1/3 seconds." +
        "Correct Answer: Both signals have the same fundamental period.";

    question.studyTip =
        "For A sin(ωt + φ), amplitude A and phase φ do not affect period. " +
        "The period depends only on angular frequency ω.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreatePeriodToAngularFrequencyQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A sinusoidal signal is defined as:\n" +
        "x(t) = 3cos(kt)\n\n" +
        "If its fundamental period is 2 seconds and k is positive, " +
        "what is the value of k?";

    question.choices = new List<string>
    {
        "2π",
        "π",
        "4π",
        "π/2"
    };

    question.correctChoiceIndex = 1;

    //new
    question.explanation =
        "Not quite. Use the fundamental period formula:\n" +
        "T = 2π / k. Rearrange to solve for k, giving\n" +
        "k = 2π/2.\n" +
        "Remember, amplitude does not affect the fundamental period.\n" +
        "Correct Answer: k = π";

    question.studyTip =
        "For sin(ωt) or cos(ωt), the period is T = 2π / |ω|.";

    ShuffleChoices(question);

    return question;
}

    public bool OpenLesson3Question()
{
    if (questionsAsked >= maxQuestions ||
        lesson3QuestionOrder.Count == 0)
    {
        return false;
    }

    int questionType = lesson3QuestionOrder[0];
    lesson3QuestionOrder.RemoveAt(0);

    questionsAsked++;

    if (questionType == 0)
{
    quizUI.ShowQuestion(CreatePulseTimeScalingQuestion());
}
else if (questionType == 1)
{
    quizUI.ShowQuestion(CreatePeakLocationQuestion());
}
else if (questionType == 2)
{
    quizUI.ShowQuestion(CreateTransformedSignalValueQuestion());
}
else if (questionType == 3)
{
    quizUI.ShowQuestion(CreateCombinedTimeTransformQuestion());
}
else if (questionType == 4)
{
    quizUI.ShowQuestion(CreateTimeReversalShiftQuestion());
}

    return true;
}

    public bool OpenLesson4Question()
{
    if (questionsAsked >= maxQuestions ||
        lesson4QuestionOrder.Count == 0)
    {
        return false;
    }

    int questionType = lesson4QuestionOrder[0];
    lesson4QuestionOrder.RemoveAt(0);

    questionsAsked++;

    if (questionType == 0)
{
    quizUI.ShowQuestion(CreateUnitStepValuesQuestion());
}
else if (questionType == 1)
{
    quizUI.ShowQuestion(CreateOverlappingPulsesQuestion());
}
else if (questionType == 2)
{
    quizUI.ShowQuestion(CreateSignalSubtractionQuestion());
}
else if (questionType == 3) {
    quizUI.ShowQuestion(CreateNegativeRectangularPulseQuestion());
}
else if (questionType == 4) {
    quizUI.ShowQuestion(CreateUnitStepEvaluationQuestion());
}

    return true;
}

    public bool OpenLesson5Question()
{
    if (questionsAsked >= maxQuestions ||
        lesson5QuestionOrder.Count == 0)
    {
        return false;
    }

    int questionType = lesson5QuestionOrder[0];
    lesson5QuestionOrder.RemoveAt(0);

    questionsAsked++;

    if (questionType == 0)
{
    quizUI.ShowQuestion(CreatePeriodicValueQuestion());
}
else if (questionType == 1)
{
    quizUI.ShowQuestion(CreateAperiodicSignalQuestion());
}
else if (questionType == 2)
{
    quizUI.ShowQuestion(CreateTimeScaledPeriodQuestion());
}
else if (questionType == 3)
{
    quizUI.ShowQuestion(CreateShortestPeriodQuestion());
}
else if (questionType == 4)
{
    quizUI.ShowQuestion(CreatePhaseShiftPeriodQuestion());
}
else if (questionType == 5)
{
    quizUI.ShowQuestion(CreatePeriodToAngularFrequencyQuestion());
}

    return true;
}

    public void StartLesson3Quiz()
{
    activeLesson = 3;

    questionsAsked = 0;
    correctAnswers = 0;

    lesson3QuestionOrder.Clear();

    for (int i = 0; i < Lesson3QuestionCount; i++)
    {
        lesson3QuestionOrder.Add(i);
    }

    ShuffleIndices(lesson3QuestionOrder);

    OpenNextQuestion();
}

    public void StartLesson4Quiz()
{
    activeLesson = 4;

    questionsAsked = 0;
    correctAnswers = 0;

    lesson4QuestionOrder.Clear();

    for (int i = 0; i < Lesson4QuestionCount; i++)
    {
        lesson4QuestionOrder.Add(i);
    }

    ShuffleIndices(lesson4QuestionOrder);

    OpenNextQuestion();
}

    public void StartLesson5Quiz()
{
    activeLesson = 5;

    questionsAsked = 0;
    correctAnswers = 0;

    lesson5QuestionOrder.Clear();

    for (int i = 0; i < Lesson5QuestionCount; i++)
    {
        lesson5QuestionOrder.Add(i);
    }

    ShuffleIndices(lesson5QuestionOrder);

    OpenNextQuestion();
}

    void ShuffleIndices(List<int> indices)
{
    for (int i = 0; i < indices.Count; i++)
    {
        int randomIndex = Random.Range(i, indices.Count);

        int temporary = indices[i];
        indices[i] = indices[randomIndex];
        indices[randomIndex] = temporary;
    }
}

    
    MultipleChoiceQuestion CreateSamplingQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A continuous-time signal is sampled once every 0.5 seconds. " +
        "What type of signal results from sampling alone?";

    question.choices = new List<string>
    {
        "A discrete-time signal",
        "A digital signal",
        "Another continuous-time signal",
        "An analog signal with doubled frequency"
    };

    question.correctChoiceIndex = 0;

    //new
    question.explanation =
        "Not exactly. Remember, sampling makes a signal discrete in time \n" +
        "but does not change its amplitude values. Quantization is also required \n" +
        "to produce a digital signal." +
        "Correct Answer: A discrete-time signal";

    question.studyTip =
        "Review the difference between sampling, quantization, discrete-time signals, and digital signals.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateQuantizationQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Which operation converts continuous-valued samples " +
        "into discrete amplitude levels?";

    question.choices = new List<string>
    {
        "Time shifting",
        "Sampling",
        "Quantization",
        "Time reversal"
    };

    question.correctChoiceIndex = 2;

    //new
    question.explanation =
        "Great attempt. Remember, sampling makes a signal discrete in time,\n" +
        "while quantization makes it discrete in amplitude.\n" +
        "Quantization maps continuous-valued samples to a set\n" +
        "of pre-defined amplitude levels.\n" + 
        "Correct Answer: Quantization";

    question.studyTip =
        "Review the difference between sampling and quantization.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateSampledExpressionQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A continuous-time signal is defined as:\n" +
        "x(t) = 4t + 2\n\n" +
        "The signal is sampled every 0.5 seconds, starting at t = 0. " +
        "What is the resulting discrete-time expression?";

    question.choices = new List<string>
    {
        "x[n] = 4n + 2",
        "x[n] = 8n + 2",
        "x[n] = 2n + 2",
        "x[n] = 4n + 1"
    };

    question.correctChoiceIndex = 2;

    //new
    question.explanation =
        "Nice try! To convert a continuous-time signal into a discrete-time singal,\n" +
        "replace t with nTs, where Ts is the sampling interval.\n" +
        "Since Ts = 0.5 seconds, subtitute t = 0.5n to obtain  \n" +
        "x[n] = 4(0.5n) + 2." + 
        "Correct Answer: x[n] = 2n + 2";

    question.studyTip =
        "Review how to convert a continuous-time expression x(t) " +
        "into a discrete-time sequence x[n] using t = nTs.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateDigitalSamplesQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A continuous-time signal is defined as:\n" +
        "x(t) = 5t - 2\n\n" +
        "The signal is sampled every 0.5 seconds, starting at t = 0, " +
        "and each sample is rounded to the nearest integer. " +
        "What are the first four samples of the resulting digital signal?";

    question.choices = new List<string>
    {
        "-2, 0, 3, 5",
        "-2, 3, 8, 13",
        "-2, 1, 3, 6",
        "0, 1, 3, 6"
    };

    question.correctChoiceIndex = 2;

    //new
    question.explanation =
        "Nice effort! Remember to substitute t = 0, 0.5, 1, and 1.5\n" +
        "into x(t) = 5t - 2, then round each resulting value to the nearest integer.\n" +
        "Correct Answer: -2, 1, 3, 6.";

    question.studyTip =
        "Review sampling with t = nTs, then quantization/rounding " +
        "of each sample amplitude.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateSampleValueQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A continuous-time signal is defined as:\n" +
        "x(t) = 6t - 2\n\n" +
        "It is sampled every 0.5 seconds, starting at t = 0. " +
        "What is the value of x[3]?";

    question.choices = new List<string>
    {
        "7",
        "16",
        "9",
        "4"
    };

    question.correctChoiceIndex = 0;

    //new
    question.explanation =
        "So close! Remember, the sample index is not the actual time.\n" +
        "Use t = nTs to find t = 3(0.5) = 1.5 seconds, then \n" +
        "substitute into x(t) = 6t - 2.\n" + 
        "Correct Answer: 7";

    question.studyTip =
        "Review how the sampling period Ts maps a sample index n " +
        "to continuous time using t = nTs.";

    ShuffleChoices(question);

    return question;
}

MultipleChoiceQuestion CreateSamplingFrequencyQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A continuous-time audio signal is sampled 200 times per second. " +
        "The sampling frequency is then doubled. " +
        "What happens to the resulting signal?";

    question.choices = new List<string>
    {
        "The time between consecutive samples doubles",
        "The amplitude of each sample doubles",
        "The signal becomes continuous-time again",
        "The time between consecutive samples is cut in half"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Almost there! Remember, sampling frequency and sampling period are \n" +
        "inversely related (Ts = 1/fs). Doubling the sampling frequency from \n" +
        "200 Hz to 400 Hz means twice as many samples are collected per second, \n" +
        "reducing the time between consecutive samples by half." +
        "Correct Answer: The time between consecutive samples is cut in half";

    question.studyTip =
        "Review the relationship between sampling frequency and sampling period: Ts = 1 / fs.";

    ShuffleChoices(question);

    return question;
}

MultipleChoiceQuestion CreateUnitStepValueQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given:\n" +
        "x(t) = 3u(t - 2)\n\n" +
        "What is x(4)?";

    question.choices = new List<string>
    {
        "3",
        "1",
        "0",
        "6"
    };

    question.correctChoiceIndex = 0;

    //new
    question.explanation =
        "Good effort! Remember, a unit-step function equals 0 when\n" +
        "its argument is negative and 1 when its argument is positive.\n" +
        "At t = 4, u(4-2) = u(2) = 1.\n" +
        "Multiplying by the ampltiude gives x(4) = 3 x 1 = 3." +
        "Correct Answer: 3";

    question.studyTip =
        "Review the unit step function: u(t - a) equals 0 before t = a " +
        "and 1 at and after t = a.";

    ShuffleChoices(question);

    return question;
}

MultipleChoiceQuestion CreateSinusoidRangeQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the sinusoidal signal:\n" +
        "x(t) = 3cos(4πt) + 2\n\n" +
        "What are the maximum and minimum values of the signal?";

    question.choices = new List<string>
    {
        "Maximum = 3, Minimum = 3",
        "Maximum = 5, Minimum = -1",
        "Maximum = 5, Minimum = 1",
        "Maximum = 3, Minimum = -1"
    };

    question.correctChoiceIndex = 1;

    //new
    question.explanation =
        "Great effort! Remember, the amplitude of cosine ranges from -1 to 1.\n" +
        "Multiply these limits by the amplitude of 3, then add the vertical offset of 2\n" +
        "to both values.\n" +
        "Correct Answer: Maximum = 5, Minimum = -1";

    question.studyTip =
        "Review sinusoidal amplitude and vertical shift. " +
        "For A cos(ωt) + D, the range is D - |A| to D + |A|.";

    ShuffleChoices(question);

    return question;
}

MultipleChoiceQuestion CreateSinusoidFrequencyQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the signal:\n" +
        "x(t) = 4sin(6πt)\n\n" +
        "What is the frequency of the signal?";

    question.choices = new List<string>
    {
        "6 Hz",
        "4 Hz",
        "12 Hz",
        "3 Hz"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Good effort! Use the frequency formula f = ω/(2π), where ω is the coefficient\n" +
        "of t inside the sinusoidal function. Since ω = 6π, divide by \n" +
        "2π to obtain f = 3 Hz. Remember, the amplitude of 4 does not affect the frequency.\n" +
        "Correct Answer: 3 Hz.";

    question.studyTip =
        "Review the relationship between angular frequency and frequency: " +
        "ω = 2πf.";

    ShuffleChoices(question);

    return question;
}

MultipleChoiceQuestion CreateOscillationCountQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Which of the following sinusoidal signals completes " +
        "the greatest number of oscillations within one second?";

    question.choices = new List<string>
    {
        "x(t) = 8sin(2πt)",
        "x(t) = 2sin(10πt)",
        "x(t) = 5sin(4πt)",
        "x(t) = 10sin(6πt)"
    };

    question.correctChoiceIndex = 1;

    //new
    question.explanation =
        "Great Try! Remember, the number of oscia]llations per second is determined\n" +
        "by frequency, not amplitude. Using f = ω/(2π), the signal with\n" +
        "the largest angular frequency completes the most oscillations.\n" +
        "Here, 10π/(2π) = 5 oscillations per second.\n" +
        "Correct Answer: x(t) = 2sin(10πt)";

    question.studyTip =
        "Review how angular frequency ω relates to frequency f: ω = 2πf. " +
        "Amplitude does not affect the number of oscillations.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreatePulseTimeScalingQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A rectangular pulse extends from t = 2 to t = 5.\n\n" +
        "What is its new interval after applying the transformation:\n" +
        "y(t) = x(t / 2)?";

    question.choices = new List<string>
    {
        "t = 1 to t = 2.5",
        "t = 4 to t = 10",
        "t = 2 to t = 10",
        "t = 4 to t = 7"
    };

    question.correctChoiceIndex = 1;

    //new
    question.explanation =
        "Good try! The transformation y(t) = x(t/2)\n" +
        "expands the signal in time by a factor of 2.\n" +
        "Multiply both original endpoints by 2: 2 x 2 = 4 and 5 x 2 = 10.\n" +
        "Remember, dividing time inside the function stretches the signal.\n" +
        "Correct Answer: t = 4 to t = 10";

    question.studyTip =
        "Review time scaling. In x(t / a), a value greater than 1 " +
        "expands the signal horizontally.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreatePeakLocationQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "A signal x(t) has a peak at t = 6.\n\n" +
        "Where will the peak occur in the transformed signal:\n" +
        "y(t) = x(2t - 4)?";

    question.choices = new List<string>
    {
        "t = 5",
        "t = 3",
        "t = 10",
        "t = 2"
    };

    question.correctChoiceIndex = 0;

    //new
    question.explanation =
        "Let's try again! To find the new peak location, set the\n" +
        "transformed time expression equal to the original peak time.\n" +
        "Solve 2t - 4 = 6, giving 2t = 10. Solving gives t = 5.\n" +
        "Correct Answer: t = 5";

    question.studyTip =
        "For transformations like x(at + b), set the inside expression " +
        "equal to the original time location, then solve for t.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateTransformedSignalValueQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the original signal:\n" +
        "x(t) = 2t² + 1\n\n" +
        "and the transformation:\n" +
        "y(t) = 3x(t - 2)\n\n" +
        "What is the value of y(4)?";

    question.choices = new List<string>
    {
        "9",
        "18",
        "33",
        "27"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Nice try! Substitute t = 4 into the transformed signal\n" +
        "to obtain y(4) = 3x(2). Evaluate\n" +
        "x(2) = 2(2²) + 1 = 9, then multiply by 3.\n" +
        "Remember to apply the time shift before scaling the amplitude.\n" +
        "Correct Answer: 27";

    question.studyTip =
        "For y(t) = Ax(t - b), evaluate the shifted input first, " +
        "then apply the outside amplitude multiplier A.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateCombinedTimeTransformQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Which expression represents a signal that is first " +
        "compressed in time by a factor of 3 and then shifted " +
        "right by 2 seconds?";

    question.choices = new List<string>
    {
        "y(t) = x(3t - 2)",
        "y(t) = x(t/3 - 2)",
        "y(t) = x(3t - 6)",
        "y(t) = x(3t + 6)"
    };

    question.correctChoiceIndex = 2;

    //new
    question.explanation =
        "Good try! First, compress the signal by a factor\n" +
        "of 3 to obtain x(3t). Then shift it right by\n" +
        "2 seconds by replacing t with (t-2). This\n" +
        "gives x(3(t-2)). Remember, the order of transformation matters.\n" +
        "Correct Answer: y(t) = x(3t-6)";

    question.studyTip =
        "Review the order of time transformations. " +
        "Apply the first transformation, then substitute for the shift.";

    ShuffleChoices(question);

    return question;
}

    MultipleChoiceQuestion CreateOverlappingPulsesQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Given the signal:\n" +
        "x(t) = 3[u(t) - u(t - 4)] + " +
        "2[u(t - 2) - u(t - 6)]\n\n" +
        "What is the maximum amplitude of the resulting signal?";

    question.choices = new List<string>
    {
        "5",
        "3",
        "6",
        "2"
    };

    question.correctChoiceIndex = 0;

    //new
    question.explanation =
        "Great try! Identify where both rectangular pulses overlap.\n" +
        "The first pulse has an amplitude of 3 from t = 0 to 4, and\n" +
        "the second has an amplitude of 2 from t = 2 to 6.\n" +
        "Between t = 2 and t = 4, their amplitudes add together: 3 + 2 = 5.\n" +
        "Correct Answer: 5.";

    question.studyTip =
        "Review how shifted unit-step differences create rectangular pulses. " +
        "Add the amplitudes wherever pulses overlap.";

    ShuffleChoices(question);

    return question;
}
    //yes
    MultipleChoiceQuestion CreateAperiodicSignalQuestion()
{
    MultipleChoiceQuestion question =
        new MultipleChoiceQuestion();

    question.questionText =
        "Which of the following signals is aperiodic?";

    question.choices = new List<string>
    {
        "x(t) = 3cos(2t)",
        "x(t) = 5sin(4t)",
        "x(t) = 2cos(6t) + 3",
        "x(t) = e^(-2t)"
    };

    question.correctChoiceIndex = 3;

    //new
    question.explanation =
        "Close! Remember, an aperiodic signal does not repeat itself over time. \n" +
        "Sine and cosine signals are periodic, even with ampltiude scaling\n" +
        "or vertical shifts. An exponentially decaying signal does not repeat, \n" +
        "making it aperiodic" +
        "Correct Answer: x(t) = e^(-2t)";

    question.studyTip =
        "Review the difference between periodic sinusoids and nonrepeating " +
        "signals such as decaying exponentials.";

    ShuffleChoices(question);

    return question;
}

    void ShuffleChoices(MultipleChoiceQuestion question)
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
    

    int GetSignalValue(int n)
    {
        if (originalSignal.ContainsKey(n))
            return originalSignal[n];

        return 0;
    }

    List<string> CreateChoices(int correctValue)
{
    List<string> choices = new List<string>
    {
        correctValue.ToString(),
        (correctValue + 1).ToString(),
        (correctValue - 1).ToString(),
        (correctValue + 2).ToString()
    };

    for (int i = 0; i < choices.Count; i++)
    {
        int randomIndex = Random.Range(i, choices.Count);

        string temporary = choices[i];
        choices[i] = choices[randomIndex];
        choices[randomIndex] = temporary;
    }

    return choices;
}


    public void RecordAnswer(bool correct)
    {
        if (correct)
            correctAnswers++;
    }

    public void StartLesson1Quiz()
{
    activeLesson = 1;

    questionsAsked = 0;
    correctAnswers = 0;

    lesson1QuestionOrder.Clear();

    for (int i = 1; i <= Lesson1QuestionTypeCount; i++)
    {
        lesson1QuestionOrder.Add(i);
    }

    ShuffleIndices(lesson1QuestionOrder);

    OpenNextQuestion();
}

public void StartLesson2Quiz()
{
    activeLesson = 2;

    questionsAsked = 0;
    correctAnswers = 0;

    lesson2QuestionOrder.Clear();

    for (int i = 0; i < Lesson2QuestionCount; i++)
    {
        lesson2QuestionOrder.Add(i);
    }

    ShuffleIndices(lesson2QuestionOrder);

    OpenNextQuestion();
}

public bool OpenNextQuestion()
{
    if (activeLesson == 5)
        return OpenLesson5Question();

    if (activeLesson == 4)
        return OpenLesson4Question();

    if (activeLesson == 3)
        return OpenLesson3Question();

    if (activeLesson == 2)
        return OpenLesson2Question();

    return OpenLesson1Question();
}
}