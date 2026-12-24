using System;
using System.Collections.Generic;
using System.IO;
using ParelVR.ItemSDK;
using ParelVR.SDK.Build;
using ParelVR.SDK.Build.Quest;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Items.Build
{
    public sealed class ParelItemBuildResult
    {
        public string BundlePath;
        public long BundleBytes;
        public ParelItemStats Stats;
        public readonly List<string> RemovedComponents = new List<string>();
        public readonly List<string> Notes = new List<string>();
        /// <summary>The Meta / Standalone VR build, ready to run in the background (null when not asked for or it failed: QuestJobError).</summary>
        public ParelQuestLocalJob QuestJob;
        public string QuestJobError;
    }

    /// <summary>
    /// Builds a prop or a portal frame into a Market item bundle. The item in the scene is never changed: a copy is
    /// cleaned (EditorOnly objects, missing scripts and every component items may not carry are stripped, materials
    /// ParelVR can't draw converted), saved as the one prefab in <see cref="ParelItemBundleFormat.PrefabAssetName"/>,
    /// built into an LZ4 bundle, and deleted again. The Quest version is built from the same copy in the background
    /// Android project, the way avatars are.
    /// </summary>
    public static class ParelItemBuilder
    {
        private const string TempFolder = "Assets/ParelVR_Item_Build";
        public const string TempPrefabPath = TempFolder + "/item.prefab";
        private const string GeneratedFolder = TempFolder + "/Generated";

        public static bool CanBuildFor(BuildTarget target) =>
            BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target);

        /// <summary>Builds the item whose root is <paramref name="root"/> (a prop or a portal frame) into <paramref name="outputFile"/>.</summary>
        public static ParelItemBuildResult Build(GameObject root, string outputFile, bool questVersion)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (!CanBuildFor(BuildTarget.StandaloneWindows64)) throw new Exception("The Windows build module isn't installed. Add it in Unity Hub > Installs > Add Modules.");

            bool prop = root.GetComponent<ParelPropDescriptor>() != null;
            var result = new ParelItemBuildResult();
            string workDir = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Temp", "ParelVRItemBuild", Guid.NewGuid().ToString("N"));
            try
            {
                AssetDatabase.SaveAssets();
                SaveCleanCopy(root, prop, result);
                ParelMipStreamingOff.TurnOffFor(new[] { TempPrefabPath }, result.Notes);

                Directory.CreateDirectory(workDir);
                // Unity refuses to load two bundles with the same internal name at once, so every build gets its own.
                string bundleName = "item_" + Guid.NewGuid().ToString("N") + ".bundle";
                var builds = new[] { new AssetBundleBuild { assetBundleName = bundleName, assetNames = new[] { TempPrefabPath } } };
                AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(workDir, builds,
                    BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.ForceRebuildAssetBundle | BuildAssetBundleOptions.StrictMode,
                    BuildTarget.StandaloneWindows64);
                string built = Path.Combine(workDir, bundleName);
                if (manifest == null || !File.Exists(built)) throw new Exception("The bundle failed to build. The Console has the error Unity reported.");

                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputFile)));
                if (File.Exists(outputFile)) File.Delete(outputFile);
                File.Copy(built, outputFile);
                result.BundlePath = outputFile;
                result.BundleBytes = new FileInfo(outputFile).Length;

                if (questVersion) PrepareQuest(result);
                return result;
            }
            finally
            {
                if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
                try
                {
                    if (Directory.Exists(workDir)) Directory.Delete(workDir, true);
                }
                catch (IOException)
                {
                    // Temp/ is Unity's to clean anyway.
                }
            }
        }

        // The background Android project builds "avatar" jobs from one prefab; an item is exactly that shape.
        private static void PrepareQuest(ParelItemBuildResult result)
        {
            try
            {
                result.QuestJob = ParelQuestLocalBuild.Prepare(ParelQuestSource.AvatarKind, new[] { TempPrefabPath },
                    new[] { AssetDatabase.LoadAssetAtPath<GameObject>(TempPrefabPath) });
            }
            catch (Exception ex)
            {
                result.QuestJobError = ex.Message;
                Debug.LogError("[ParelVR SDK] Could not get the item ready for Meta / Standalone VR: " + ex);
            }
        }

        private static void SaveCleanCopy(GameObject root, bool prop, ParelItemBuildResult result)
        {
            GameObject copy = UnityEngine.Object.Instantiate(root);
            copy.name = root.name;
            try
            {
                copy.SetActive(true);
                copy.transform.SetParent(null, false);
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.transform.localScale = Vector3.one;
                StripEditorOnly(copy.transform);
                foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                result.RemovedComponents.AddRange(ParelItemComponentPolicy.RemoveDisallowed(copy, prop));

                if (!AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.CreateFolder("Assets", "ParelVR_Item_Build");
                string rendering = ParelUploadRendering.ConvertAvatar(copy, GeneratedFolder);
                if (rendering != null) result.Notes.Add(rendering);
                result.Stats = ParelItemStats.Measure(copy);

                PrefabUtility.SaveAsPrefabAsset(copy, TempPrefabPath, out bool saved);
                if (!saved) throw new Exception("Couldn't save the build copy as a prefab.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        private static void StripEditorOnly(Transform root)
        {
            var doomed = new List<GameObject>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.CompareTag("EditorOnly")) doomed.Add(t.gameObject);
            foreach (GameObject go in doomed)
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>Where builds are kept between Build and Upload: Library/ParelVR/Items/&lt;name&gt;.bundle.</summary>
        public static string OutputPath(string itemKey, string platform) =>
            Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Library", "ParelVR", "Items", itemKey + "_" + platform + ".bundle");
    }
}
