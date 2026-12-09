using UnityEngine;
using UnityEngine.Rendering;

// Add to Main Camera, which should be a scene-root object, outside Player.
// This component now handles BOTH centered following and area boundaries.
// Intended for a normal, orthographic 2D camera facing the XY map.
// Area boxes must have zero rotation. They describe the FULL visible map,
// not just its walkable path. Keep grassland and neon boxes separate.
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(32000)]
public sealed class CameraAreaClamp2D : MonoBehaviour
{
    [Tooltip("Drag the knight's root GameObject from the Hierarchy here.")]
    [SerializeField] private Transform player;

    [Tooltip("One unrotated BoxCollider2D for each area. Use triggers, or disable the collider after editing its shape.")]
    [SerializeField] private BoxCollider2D[] cameraAreas = new BoxCollider2D[2];

    private Camera viewCamera;
    private Rigidbody2D playerBody;
    private BoxCollider2D activeArea;
    private bool warnedAboutSize;

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        if (player != null) playerBody = player.GetComponent<Rigidbody2D>();
        if (player == null)
            Debug.LogWarning("CameraAreaClamp2D: assign Player on Main Camera.", this);
        if (!viewCamera.orthographic)
            Debug.LogWarning("CameraAreaClamp2D needs an Orthographic camera.", this);
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += BeforeCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeforeCameraRendering;
    }

    private void LateUpdate()
    {
        ClampCamera();
    }

    // Final check for the built-in render pipeline.
    private void OnPreCull()
    {
        ClampCamera();
    }

    // Final check for URP, including projects using the 2D renderer.
    private void BeforeCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera == viewCamera) ClampCamera();
    }

    private void ClampCamera()
    {
        if (player == null || viewCamera == null || !viewCamera.orthographic) return;

        // Physics position detects a teleport even with Rigidbody interpolation.
        Vector2 playerPosition = playerBody != null ? playerBody.position : (Vector2)player.position;
        if (activeArea == null || !WorldRect(activeArea).Contains(playerPosition))
        {
            if (cameraAreas != null)
            {
                foreach (BoxCollider2D area in cameraAreas)
                {
                    if (area == null || !WorldRect(area).Contains(playerPosition)) continue;
                    if (activeArea != area) warnedAboutSize = false;
                    activeArea = area;
                    break;
                }
            }
        }

        // Retain the last known area if the knight briefly passes its edge.
        if (activeArea == null) return;
        Rect limits = WorldRect(activeArea);
        float halfHeight = viewCamera.orthographicSize;
        float halfWidth = halfHeight * viewCamera.aspect;

        if (!warnedAboutSize && (limits.width < halfWidth * 2f || limits.height < halfHeight * 2f))
        {
            warnedAboutSize = true;
            Debug.LogWarning("CameraAreaClamp2D: '" + activeArea.name
                + "' is smaller than the camera view. Extend the background and bounds, or zoom in. "
                + "The camera will center on any axis that is too small.", activeArea);
        }

        // Aim at the rendered player, then constrain that aim to the map.
        // At an area's entrance the camera stays at the nearest allowed edge
        // until the player reaches its center; it then follows the player.
        // Use the Transform for smooth rendering with Rigidbody interpolation;
        // the physics position above is only for immediate area selection.
        Vector3 position = transform.position;
        position.x = player.position.x;
        position.y = player.position.y;
        position.x = ClampAxis(position.x, limits.xMin, limits.xMax, halfWidth);
        position.y = ClampAxis(position.y, limits.yMin, limits.yMax, halfHeight);
        transform.position = position; // Preserve camera Z.
    }

    private static float ClampAxis(float value, float min, float max, float halfView)
    {
        if (max - min <= halfView * 2f) return (min + max) * 0.5f;
        return Mathf.Clamp(value, min + halfView, max - halfView);
    }

    private static Rect WorldRect(BoxCollider2D area)
    {
        // Read the shape directly so boxes also work with their collider disabled.
        // Keep their rotation at zero; rotated boxes would describe a larger AABB.
        Vector2 center = area.offset;
        Vector2 half = area.size * 0.5f;
        Transform t = area.transform;
        Vector2 a = t.TransformPoint(new Vector3(center.x - half.x, center.y - half.y, 0f));
        Vector2 b = t.TransformPoint(new Vector3(center.x + half.x, center.y - half.y, 0f));
        Vector2 c = t.TransformPoint(new Vector3(center.x - half.x, center.y + half.y, 0f));
        Vector2 d = t.TransformPoint(new Vector3(center.x + half.x, center.y + half.y, 0f));
        Vector2 min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
        Vector2 max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private void OnDrawGizmosSelected()
    {
        if (cameraAreas == null) return;
        Gizmos.color = Color.cyan;
        foreach (BoxCollider2D area in cameraAreas)
        {
            if (area == null) continue;
            Rect rect = WorldRect(area);
            Gizmos.DrawWireCube(new Vector3(rect.center.x, rect.center.y, area.transform.position.z),
                new Vector3(rect.width, rect.height, 0f));
        }
    }
}
