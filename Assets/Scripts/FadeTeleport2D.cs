using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Unity 6: attach to an exit's BoxCollider2D, not to the player or destination.
// Creates the black overlay at runtime. Both areas remain in the same scene.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class FadeTeleport2D : MonoBehaviour
{
    [Header("Required")]
    [SerializeField] private Rigidbody2D playerBody;
    [Tooltip("Drag the knight's movement SCRIPT COMPONENT header here.")]
    [SerializeField] private MonoBehaviour playerMovement;
    [SerializeField] private Transform destination;

    [Header("Regular camera / simple custom camera follow")]
    [SerializeField] private Camera sceneCamera;
    [Tooltip("Optional: a marker at the desired camera CENTER in the next area. Camera Z is preserved.")]
    [SerializeField] private Transform cameraDestination;
    [Tooltip("Optional: drag your custom camera-follow SCRIPT COMPONENT here. Cinemachine needs its own warp/bounds integration.")]
    [SerializeField] private MonoBehaviour cameraFollow;

    [Header("Timing in seconds")]
    [Min(0.01f)] [SerializeField] private float fadeDuration = 0.3f;
    [Min(0f)] [SerializeField] private float blackHold = 0.2f;

    [Header("Optional: called while black, after teleport")]
    [Tooltip("For your game's area/bounds/armor changes. No listener is required for a regular stationary camera.")]
    [SerializeField] private UnityEvent onTeleported = new UnityEvent();

    private static CanvasGroup sharedFade;
    private static bool transitionBusy;
    private bool ownsTransition;
    private bool movementWasEnabled;
    private bool cameraFollowWasEnabled;
    private RigidbodyConstraints2D previousConstraints;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSharedState()
    {
        sharedFade = null;
        transitionBusy = false;
    }

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Unity can send trigger messages to disabled scripts, so check explicitly.
        if (!isActiveAndEnabled || transitionBusy) return;
        if (playerBody == null || other.attachedRigidbody != playerBody) return;

        if (destination == null || playerMovement == null || playerMovement == this || cameraFollow == this || cameraFollow == playerMovement)
        {
            Debug.LogError("FadeTeleport2D: assign Player Body, the player's movement script, and Destination. Camera Follow must be a separate component (or empty).", this);
            return;
        }

        if (sceneCamera == null) sceneCamera = Camera.main;
        if (sceneCamera == null)
        {
            Debug.LogError("FadeTeleport2D: assign your Main Camera to Scene Camera.", this);
            return;
        }

        EnsureFadeOverlay();
        StartCoroutine(Transition());
    }

    private IEnumerator Transition()
    {
        transitionBusy = true;
        ownsTransition = true;
        movementWasEnabled = playerMovement.enabled;
        cameraFollowWasEnabled = cameraFollow != null && cameraFollow.enabled;
        previousConstraints = playerBody.constraints;

        try
        {
            playerMovement.enabled = false;
            if (cameraFollow != null) cameraFollow.enabled = false;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
            playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            sharedFade.blocksRaycasts = true;

            yield return FadeTo(1f);

            Vector2 oldPosition = playerBody.position;
            Vector2 newPosition = destination.position;
            playerBody.position = newPosition;
            playerBody.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();

            Vector3 cameraPosition = sceneCamera.transform.position;
            if (cameraDestination != null)
            {
                sceneCamera.transform.position = new Vector3(
                    cameraDestination.position.x, cameraDestination.position.y, cameraPosition.z);
            }
            else if (!sceneCamera.transform.IsChildOf(playerBody.transform))
            {
                // With no room-center marker, retain the existing player-to-camera offset.
                Vector2 delta = newPosition - oldPosition;
                sceneCamera.transform.position = cameraPosition + new Vector3(delta.x, delta.y, 0f);
            }

            onTeleported.Invoke();
            if (cameraFollow != null) cameraFollow.enabled = cameraFollowWasEnabled;

            // Remain black while physics and a normal follow camera update their new positions.
            yield return null;
            if (blackHold > 0f) yield return new WaitForSecondsRealtime(blackHold);
            yield return FadeTo(0f);
        }
        finally
        {
            RestoreControls();
        }
    }

    private IEnumerator FadeTo(float target)
    {
        float start = sharedFade.alpha;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            sharedFade.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        sharedFade.alpha = target;
    }

    private void OnDisable()
    {
        if (!ownsTransition) return;
        StopAllCoroutines();
        RestoreControls();
    }

    private void RestoreControls()
    {
        if (!ownsTransition) return;
        // Clear ownership first: restoring components can itself invoke Unity callbacks.
        ownsTransition = false;
        if (sharedFade != null)
        {
            sharedFade.alpha = 0f;
            sharedFade.blocksRaycasts = false;
        }
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
            playerBody.constraints = previousConstraints;
        }
        if (cameraFollow != null) cameraFollow.enabled = cameraFollowWasEnabled;
        if (playerMovement != null) playerMovement.enabled = movementWasEnabled;
        transitionBusy = false;
    }

    private static void EnsureFadeOverlay()
    {
        if (sharedFade != null) return;

        var root = new GameObject("TransitionCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasGroup), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        sharedFade = root.GetComponent<CanvasGroup>();
        sharedFade.alpha = 0f;
        sharedFade.interactable = false;
        sharedFade.blocksRaycasts = false;

        var blackPanel = new GameObject("BlackFade", typeof(RectTransform), typeof(Image));
        RectTransform rect = blackPanel.GetComponent<RectTransform>();
        rect.SetParent(root.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = blackPanel.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
    }
}
