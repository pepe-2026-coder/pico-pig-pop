#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PachinkoVR.EditorTools
{
    public static class PachinkoModelProbe
    {
        [MenuItem("Pachinko/Probe Sculta Model")]
        public static void Probe()
        {
            var prefab = Resources.Load<GameObject>("Models/PachinkoV2");
            if (prefab == null)
            {
                Debug.LogError("PACHINKO_MODEL missing Resources/Models/PachinkoV2");
                return;
            }

            var go = Object.Instantiate(prefab);
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                Debug.Log($"PACHINKO_MODEL bounds min={b.min} max={b.max} size={b.size} renderers={renderers.Length}");
            }

            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                if (t.name == "button" || t.name == "lever_knob" || t.name == "feed_mouth" ||
                    t.name == "payout_floor" || t.name == "board" || t.name == "cabinet")
                    Debug.Log($"PACHINKO_MODEL node {t.name} local={t.localPosition} world={t.position} scale={t.lossyScale}");
            }

            Object.DestroyImmediate(go);
        }
    }
}
#endif
