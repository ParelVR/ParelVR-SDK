using ParelVR.SDK.Items.Build;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Items.UI
{
    /// <summary>The Market picture of an item (16:9): framed automatically from the front and a little to the side, or the Scene View as it is.</summary>
    internal static class ParelItemPicture
    {
        public const int Width = 1280, Height = 720;
        private static readonly Color Backdrop = new Color(0.09f, 0.08f, 0.13f, 1f);

        public static Texture2D Framed(GameObject root)
        {
            if (root == null) return null;
            ParelItemStats stats = ParelItemStats.Measure(root);
            Bounds local = stats.HasRenderers ? stats.LocalBounds : new Bounds(Vector3.up * 0.5f, Vector3.one);
            Vector3 focus = root.transform.TransformPoint(local.center);
            float span = Mathf.Max(local.size.magnitude * root.transform.lossyScale.x, 0.1f);

            const float Fov = 28f;
            float distance = span * 0.55f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            Vector3 toward = Quaternion.AngleAxis(-28f, root.transform.up) * -root.transform.forward + root.transform.up * 0.22f;
            Vector3 position = focus + toward.normalized * distance;

            var cameraObject = new GameObject("ParelVR Item Picture Camera") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, root.transform.up));
                camera.fieldOfView = Fov;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = distance * 10f + 10f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Backdrop;
                return Render(camera);
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
            }
        }

        public static Texture2D SceneView()
        {
            UnityEditor.SceneView view = UnityEditor.SceneView.lastActiveSceneView;
            if (view == null || view.camera == null) return null;
            var cameraObject = new GameObject("ParelVR Item Picture Camera") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(view.camera);
                return Render(camera);
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
            }
        }

        private static Texture2D Render(Camera camera)
        {
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.aspect = (float)Width / Height;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply();
                return texture;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }
    }
}
