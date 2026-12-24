using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.AvatarSDK;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ParelVR.SDK.Avatars.UI
{
    /// <summary>
    /// An avatar's project: saved and uploaded with every publish (its scene and everything it uses), and brought
    /// back with Import Project, which needs ParelVR+ (2026-12-14). Unlike a world's, it is added to this project.
    /// </summary>
    public abstract partial class AvatarsTab
    {
        private async Task SaveProjectAsync(AvatarRecord record, ParelAvatarDescriptor descriptor, List<string> notes, CancellationToken ct)
        {
            SetProgress(96, "Saving the project for Import Project...");
            try
            {
                string scene = descriptor.gameObject.scene.path;
                string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(descriptor.gameObject);
                var paths = new List<string>();
                if (!string.IsNullOrEmpty(scene)) paths.Add(scene);
                if (!string.IsNullOrEmpty(prefab)) paths.Add(prefab);
                if (paths.Count == 0) return;

                ProjectSourceStore.Info source = ProjectSourceStore.Save(record.id, record.name, scene, paths.ToArray());
                if (source == null) return;
                SetProgress(98, "Uploading the project...");
                if (!await ProjectSourceStore.UploadAsync(source, ct)) notes.Add("The project was saved on this computer but didn't upload. Publish again to retry.");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                // The avatar itself is published; only Import Project misses this version.
                Debug.LogWarning("[AvatarsTab] The project was not saved for Import Project: " + ex.Message);
            }
        }

        private async Task ImportProjectAsync(AvatarRecord record)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                EditorUtility.DisplayDialog("Import Project", "Leave play mode and wait for scripts to finish compiling, then try again.", "OK");
                return;
            }
            if (!await ProjectSourceStore.HasPlusAsync())
            {
                EditorUtility.DisplayDialog("Import Project", ProjectSourceStore.NeedsPlusMessage, "OK");
                return;
            }

            ProjectSourceStore.Info source;
            try
            {
                source = await ProjectSourceStore.FetchLatestAsync(record.id);
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Import Project", ex.Message, "OK");
                return;
            }
            if (source == null)
            {
                EditorUtility.DisplayDialog("Import Project",
                    "There is no saved project for '" + record.name + "'. It is saved each time the avatar is published with this version of the SDK.", "OK");
                return;
            }

            string saved = DateTime.TryParse(source.savedAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime when)
                ? when.ToLocalTime().ToString("d MMM yyyy, HH:mm", CultureInfo.CurrentCulture)
                : "an unknown date";
            string message = "Import the project of '" + record.name + "' (saved " + saved + ")?\n\n" +
                             "Its scene and everything it uses are added to this Unity project; files with the same names are replaced. Then its scene opens.";
            if (!EditorUtility.DisplayDialog("Import Project", message, "Import", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                ProjectSourceStore.Import(source, replaceAssets: false);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Import Project", "The import did not complete: " + ex.Message, "OK");
            }
        }
    }
}
