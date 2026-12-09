using UnityEngine;
using UnityEngine.InputSystem;

public class LessonNPC : MonoBehaviour
{
    public SignalMultipleChoiceGenerator questionGenerator;
    public int lessonNumber = 1;

    private bool playerIsNearby;

    void Update()
{
    if (playerIsNearby &&
        Keyboard.current != null &&
        Keyboard.current.eKey.wasPressedThisFrame)
    {
        Debug.Log("E pressed near " + gameObject.name);
    }

    if (playerIsNearby &&
        !SettingsState.quizUIOpen &&
        Keyboard.current != null &&
        Keyboard.current.eKey.wasPressedThisFrame)
    {
        OpenLesson();
    }
}

    void OpenLesson()
    {
        if (lessonNumber == 1)
            questionGenerator.StartLesson1Quiz();
        else if (lessonNumber == 2)
            questionGenerator.StartLesson2Quiz();
        else if (lessonNumber == 3)
            questionGenerator.StartLesson3Quiz();
        else if (lessonNumber == 4)
            questionGenerator.StartLesson4Quiz();
        else if (lessonNumber == 5)
            questionGenerator.StartLesson5Quiz();
    }

    void OnTriggerEnter2D(Collider2D other)
{
    Debug.Log("Something entered NPC trigger: " + other.gameObject.name);

    if (other.GetComponentInParent<KnightPlayerMovementPlayerMovement>() != null)
    {
        playerIsNearby = true;
        Debug.Log("Player entered lesson NPC range.");
    }
}

void OnTriggerExit2D(Collider2D other)
{
    Debug.Log("Something left NPC trigger: " + other.gameObject.name);

    if (other.GetComponentInParent<KnightPlayerMovementPlayerMovement>() != null)
    {
        playerIsNearby = false;
        Debug.Log("Player left lesson NPC range.");
    }
}
}