using ParelVR.ItemSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ParelVR.SDK.Items.Template
{
    /// <summary>
    /// Starting points for an Others project: a portal frame (a plain steel ring at the reference size with a turning
    /// inner band that glows, to replace with your own model) and a prop (a torch whose trigger switches its light).
    /// Both are built from the API's own components, so they also show how it is used.
    /// </summary>
    public static class ParelItemTemplates
    {
        public const string Folder = "Assets/ParelVR Items";

        [MenuItem("GameObject/ParelVR/Portal Frame (starter)", false, 20)]
        [MenuItem("ParelVR/Cosmetics/New Portal Frame", false, 50)]
        public static GameObject NewPortalFrame()
        {
            Material metal = SavedMaterial("Frame Steel", new Color(0.36f, 0.38f, 0.42f), 0.75f, false);
            Material glow = SavedMaterial("Frame Glow", new Color(0.05f, 0.06f, 0.08f), 0.4f, true);
            Vector3 centre = ParelPortalFrameSpec.Centre;
            float r = ParelPortalFrameSpec.OpeningRadius;

            var root = new GameObject("My Portal Frame");
            Undo.RegisterCreatedObjectUndo(root, "New Portal Frame");
            var frame = root.AddComponent<ParelPortalFrame>();

            Part(root.transform, "Housing", SavedMesh("Frame Housing", ParelLatheMesh.Ring("Frame Housing", ParelLatheMesh.Chamfered(r * 1.1f, r * 1.32f, 0.12f, 0.03f), centre, 96)), metal);
            GameObject rotor = Part(root.transform, "Rotor", SavedMesh("Frame Rotor", ParelLatheMesh.Ring("Frame Rotor", ParelLatheMesh.Chamfered(r * 0.985f, r * 1.09f, 0.06f, 0.012f), centre, 96)), glow);
            frame.spinParts = new[] { rotor.transform };
            frame.glowRenderers = new[] { rotor.GetComponent<Renderer>() };

            var sign = new GameObject("Sign Anchor");
            sign.transform.SetParent(root.transform, false);
            sign.transform.localPosition = new Vector3(0f, ParelPortalFrameSpec.SignHeight, 0f);
            frame.signAnchor = sign.transform;

            Place(root);
            return root;
        }

        [MenuItem("GameObject/ParelVR/Prop (starter torch)", false, 21)]
        [MenuItem("ParelVR/Props/New Prop", false, 50)]
        public static GameObject NewProp()
        {
            var root = new GameObject("My Prop");
            Undo.RegisterCreatedObjectUndo(root, "New Prop");
            var prop = root.AddComponent<ParelPropDescriptor>();
            prop.hold = ParelPropHold.Grip;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            body.transform.localScale = new Vector3(0.045f, 0.11f, 0.045f);
            body.GetComponent<Renderer>().sharedMaterial = SavedMaterial("Prop Body", new Color(0.12f, 0.12f, 0.13f), 0.55f, false);

            var grip = new GameObject("Grip");
            grip.transform.SetParent(root.transform, false);
            grip.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            grip.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            grip.AddComponent<ParelPropGrip>();

            var beam = new GameObject("Beam");
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 0.225f, 0f);
            beam.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var light = beam.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 12f;
            light.spotAngle = 40f;
            light.intensity = 2.5f;
            light.enabled = false;

            var action = root.AddComponent<ParelPropAction>();
            action.trigger = ParelPropTrigger.UseDown;
            action.everyone = true;
            action.effects.Add(new ParelPropEffect { kind = ParelPropEffectKind.ToggleLight, light = light });

            Place(root);
            return root;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        private static void Place(GameObject root)
        {
            if (Selection.activeTransform != null) root.transform.SetParent(Selection.activeTransform, false);
            Selection.activeGameObject = root;
            SceneView.lastActiveSceneView?.FrameSelected();
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "ParelVR Items");
        }

        private static Mesh SavedMesh(string name, Mesh mesh)
        {
            EnsureFolder();
            string path = Folder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material SavedMaterial(string name, Color colour, float smoothness, bool emissive)
        {
            EnsureFolder();
            string path = Folder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = name };
            material.SetColor(urp ? "_BaseColor" : "_Color", colour);
            material.SetFloat(urp ? "_Smoothness" : "_Glossiness", smoothness);
            material.SetFloat("_Metallic", 0.8f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", new Color(0.12f, 0.5f, 1f) * 1.5f);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
