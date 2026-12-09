using UnityEngine;
using UnityEngine.InputSystem;

public class KnightPlayerMovementPlayerMovement : MonoBehaviour
{
    [Min(0f)] public float moveSpeed = 4f;

    [Tooltip("Movement speed at which the walk animation plays at its original rate. Keep at 4 for your current animations.")]
    [Min(0.01f)] public float animationReferenceSpeed = 4f;

    [Tooltip("Seconds between footsteps at Animation Reference Speed.")]
    [Min(0.01f)] public float stepInterval = 0.3f;

    private Rigidbody2D rb;
    private Animator animator;
    private AudioSource footstepAudio;
    private Vector2 movement;

    private string currentAnimation = "";
    private string lastDirection = "Down";
    private float stepTimer = 0f;

    // Both lesson and boss controllers already maintain quizUIOpen.
    // Keep keyboard input available to the UI, while blocking world movement.
    private bool MovementIsBlocked => SettingsState.quizUIOpen
        || SettingsState.isOpen || Time.timeScale <= 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        footstepAudio = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (MovementIsBlocked)
        {
            StopForUI();
            return;
        }

        movement = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                movement.y += 1;

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                movement.y -= 1;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                movement.x -= 1;

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                movement.x += 1;
        }

        // This already makes diagonal and straight keyboard movement equal.
        movement = movement.normalized;

        if (movement != Vector2.zero && moveSpeed > 0f)
        {
            if (Mathf.Abs(movement.x) > Mathf.Abs(movement.y))
                lastDirection = movement.x > 0 ? "Right" : "Left";
            else
                lastDirection = movement.y > 0 ? "Up" : "Down";

            // Example: Move Speed 5 / reference 4 = 1.25x walk playback.
            float speedMultiplier = moveSpeed / Mathf.Max(0.01f, animationReferenceSpeed);
            if (animator != null) animator.speed = speedMultiplier;

            PlayAnimation("Walk_" + lastDirection);
            PlayFootsteps(speedMultiplier);
        }
        else
        {
            // Idle stays at its original playback rate.
            if (animator != null) animator.speed = 1f;
            PlayAnimation("Idle_" + lastDirection);
            stepTimer = 0f;
        }
    }

    void FixedUpdate()
    {
        // Recheck here: a quiz can open after this script's Update ran,
        // leaving an old movement vector queued for the next physics step.
        if (MovementIsBlocked)
        {
            StopForUI();
            return;
        }

        Vector2 newPosition = rb.position
            + movement * Mathf.Max(0f, moveSpeed) * Time.fixedDeltaTime;
        rb.MovePosition(newPosition);
    }

    void StopForUI()
    {
        movement = Vector2.zero;
        stepTimer = 0f;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
        if (animator != null) animator.speed = 1f;
        PlayAnimation("Idle_" + lastDirection);
        if (footstepAudio != null && footstepAudio.isPlaying) footstepAudio.Stop();
    }

    void PlayAnimation(string animationName)
    {
        if (animator == null || currentAnimation == animationName) return;
        currentAnimation = animationName;
        animator.Play(currentAnimation);
    }

    void PlayFootsteps(float speedMultiplier)
    {
        if (footstepAudio == null) return;

        // Advance the footstep clock at the same rate as the walk animation.
        // Audio pitch remains unchanged.
        stepTimer -= Time.deltaTime * speedMultiplier;
        if (stepTimer <= 0f)
        {
            footstepAudio.Play();
            stepTimer = Mathf.Max(0.01f, stepInterval);
        }
    }
}
