using UnityEngine;

namespace PachinkoVR
{
    /// Lightweight acceptance probe: reports average FPS/frame time every 5s.
    public class PachinkoPerformanceProbe : MonoBehaviour
    {
        float window;
        int frames;

        void Update()
        {
            window += Time.unscaledDeltaTime;
            frames++;
            if (window < 5f) return;
            float fps = frames / window;
            float ms = 1000f * window / frames;
            Debug.Log($"PACHINKO_PERF fps={fps:F1} avgFrameMs={ms:F2} frames={frames}");
            window = 0f;
            frames = 0;
        }
    }
}
