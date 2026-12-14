using UnityEngine;

/// <summary>
/// Keeps gameplay at 16:9. Extra monitor space is covered with black bars.
/// Does not create a Camera: an extra camera is a full second HDRP frame.
/// </summary>
public class ForceSixteenNineAspect : MonoBehaviour
{
    private const int LockedWidth = 1920;
    private const int LockedHeight = 1080;
    private const float TargetAspect = 16f / 9f;

    private int lastWidth = -1;
    private int lastHeight = -1;
    private int lastCameraCount = -1;
    private bool resolutionLockRequested;
    private Rect viewport = new Rect(0f, 0f, 1f, 1f);
    private float barWidth;
    private float barHeight;

    private void Start()
    {
        LockResolution();
    }

    private void LateUpdate()
    {
        LockResolution();

        int width = Screen.width;
        int height = Screen.height;
        int cameraCount = Camera.allCamerasCount;
        if (width == lastWidth && height == lastHeight && cameraCount == lastCameraCount)
            return;

        Apply(width, height, cameraCount);
    }

    private void LockResolution()
    {
#if UNITY_EDITOR
        return;
#else
        bool locked = Screen.width == LockedWidth
            && Screen.height == LockedHeight
            && Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen;
        if (locked)
        {
            resolutionLockRequested = false;
            return;
        }

        if (resolutionLockRequested) return;
        resolutionLockRequested = true;
        Screen.SetResolution(LockedWidth, LockedHeight, FullScreenMode.ExclusiveFullScreen);
#endif
    }

    private void Apply(int width, int height, int cameraCount)
    {
        lastWidth = width;
        lastHeight = height;
        lastCameraCount = cameraCount;
        if (width <= 0 || height <= 0) return;

        float windowAspect = (float)width / height;
        barWidth = 0f;
        barHeight = 0f;
        viewport = new Rect(0f, 0f, 1f, 1f);

        if (windowAspect > TargetAspect + 0.001f)
        {
            float contentWidth = TargetAspect / windowAspect;
            viewport = new Rect((1f - contentWidth) * 0.5f, 0f, contentWidth, 1f);
            barWidth = (width - height * TargetAspect) * 0.5f;
        }
        else if (windowAspect < TargetAspect - 0.001f)
        {
            float contentHeight = windowAspect / TargetAspect;
            viewport = new Rect(0f, (1f - contentHeight) * 0.5f, 1f, contentHeight);
            barHeight = (height - width / TargetAspect) * 0.5f;
        }

        Camera[] cameras = Camera.allCameras;
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null) continue;
            Rect current = cam.rect;
            if (Approximately(current, viewport)) continue;
            cam.rect = viewport;
        }
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (barWidth <= 0.5f && barHeight <= 0.5f) return;

        Color previous = GUI.color;
        GUI.color = Color.black;
        Texture texture = Texture2D.whiteTexture;

        if (barWidth > 0.5f)
        {
            GUI.DrawTexture(new Rect(0f, 0f, barWidth, lastHeight), texture);
            GUI.DrawTexture(new Rect(lastWidth - barWidth, 0f, barWidth, lastHeight), texture);
        }

        if (barHeight > 0.5f)
        {
            GUI.DrawTexture(new Rect(0f, 0f, lastWidth, barHeight), texture);
            GUI.DrawTexture(new Rect(0f, lastHeight - barHeight, lastWidth, barHeight), texture);
        }

        GUI.color = previous;
    }

    private static bool Approximately(Rect a, Rect b)
    {
        return Mathf.Abs(a.x - b.x) < 0.0001f
            && Mathf.Abs(a.y - b.y) < 0.0001f
            && Mathf.Abs(a.width - b.width) < 0.0001f
            && Mathf.Abs(a.height - b.height) < 0.0001f;
    }
}
