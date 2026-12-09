using UnityEngine;
using UnityEngine.InputSystem;

public class BossNPC : MonoBehaviour
{
    public Unit1BossController bossController;

    private bool playerIsNearby;

    void Update()
    {
        if (playerIsNearby &&
            !SettingsState.quizUIOpen &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (bossController == null)
            {
                Debug.LogError("No Boss Controller assigned on " + gameObject.name);
                return;
            }

            bossController.StartBoss();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<KnightPlayerMovementPlayerMovement>() != null)
        {
            playerIsNearby = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<KnightPlayerMovementPlayerMovement>() != null)
        {
            playerIsNearby = false;
        }
    }
}