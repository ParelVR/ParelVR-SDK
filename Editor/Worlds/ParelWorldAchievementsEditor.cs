using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ParelVR.SDK.Core.Validation;
using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParelVR.SDK.Worlds
{
    /// <summary>
    /// A world has one World Achievements: adding a second in the open scenes is refused (with the way to the first) and
    /// the world check reports extra ones with an Auto Fix that keeps the first. Also ParelVR SDK > World > Create World
    /// Achievements, and the list's own checks (ids, names, goals, pictures).
    /// </summary>
    [InitializeOnLoad]
    public static class ParelWorldAchievementsEditor
    {
        static ParelWorldAchievementsEditor()
        {
            ObjectFactory.componentWasAdded -= OnAdded;
            ObjectFactory.componentWasAdded += OnAdded;
        }

        private static void OnAdded(Component component)
        {
            if (!(component is ParelWorldAchievements added)) return;
            ParelWorldAchievements other = Loaded().FirstOrDefault(a => a != added);
            if (other == null) return;
            // Removed once Unity has finished adding it (it can't be removed from inside the add).
            EditorApplication.delayCall += () =>
            {
                if (added != null) Undo.DestroyObjectImmediate(added);
                EditorUtility.DisplayDialog("World Achievements",
                    "A world has one World Achievements. This world already has one on '" + other.gameObject.name + "' (selected now).\n\nAdd achievements to that list instead.", "OK");
                Selection.activeObject = other.gameObject;
            };
        }

        [MenuItem("ParelVR SDK/World/Create World Achievements", priority = 61)]
        private static void Create()
        {
            ParelWorldAchievements existing = Loaded().FirstOrDefault();
            if (existing != null)
            {
                Selection.activeObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                EditorUtility.DisplayDialog("World Achievements", "This world already has its World Achievements (selected). A world has one; add achievements to it.", "OK");
                return;
            }
            var go = new GameObject("World Achievements");
            var list = go.AddComponent<ParelWorldAchievements>();
            list.achievements = new List<ParelAchievement>
            {
                new ParelAchievement { id = "welcome", title = "Welcome", description = "Visit the world for the first time." },
                new ParelAchievement { id = "explorer", title = "Explorer", description = "Find all 5 hidden signs.", goal = 5 },
                new ParelAchievement { id = "secret_room", title = "Behind the Wall", description = "Find the secret room.", secret = true },
            };
            Undo.RegisterCreatedObjectUndo(go, "Create World Achievements");
            Selection.activeObject = go;
        }

        private static IEnumerable<ParelWorldAchievements> Loaded()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (ParelWorldAchievements a in root.GetComponentsInChildren<ParelWorldAchievements>(true))
                        yield return a;
            }
        }

        // ── the world check ──────────────────────────────────────────────────

        public sealed class Validator : IValidator
        {
            public string Name => "World Achievements";
            public Core.Settings.ParelProjectType RequiredMode => Core.Settings.ParelProjectType.World;

            public Task<ValidationReport> ValidateAsync()
            {
                var report = new ValidationReport();
                List<ParelWorldAchievements> lists = Loaded().ToList();
                if (lists.Count > 1)
                    report.AddError("Your world has " + lists.Count + " World Achievements (" + string.Join(", ", lists.Select(l => "'" + l.gameObject.name + "'")) +
                        "). A world has exactly one: the extra ones are removed by Auto Fix (the first one stays).", () =>
                        {
                            foreach (ParelWorldAchievements extra in Loaded().Skip(1).ToList()) Undo.DestroyObjectImmediate(extra);
                        }, lists[1]);
                foreach (ParelWorldAchievements list in lists.Take(1)) Check(list, report);
                return Task.FromResult(report);
            }
        }

        private static void Check(ParelWorldAchievements list, ValidationReport report)
        {
            int count = list.achievements?.Count(a => a != null) ?? 0;
            if (count == 0)
            {
                report.AddWarning("The World Achievements list is empty; players see nothing to earn.", null, list);
                return;
            }
            if (count > ParelWorldAchievements.MaxAchievements)
                report.AddWarning("The world has " + count + " achievements; only the first " + ParelWorldAchievements.MaxAchievements + " count.", null, list);

            var ids = new HashSet<string>();
            foreach (ParelAchievement a in list.achievements)
            {
                if (a == null) continue;
                string name = "\"" + (string.IsNullOrWhiteSpace(a.title) ? a.id : a.title) + "\"";
                if (string.IsNullOrWhiteSpace(a.id)) report.AddError("The achievement " + name + " has no id; scripts name it by its id and players' unlocks are saved under it.", null, list);
                else if (!ids.Add(a.id)) report.AddError("Two achievements have the id \"" + a.id + "\"; each needs its own.", null, list);
                else if (a.id.Length > 64) report.AddError("The achievement id \"" + a.id + "\" is longer than 64 letters.", null, list);
                if (string.IsNullOrWhiteSpace(a.title)) report.AddWarning("The achievement \"" + a.id + "\" has no name; players see its id.", null, list);
                else if (a.title.Length > ParelWorldAchievements.MaxTitle) report.AddWarning("The name of " + name + " is cut to " + ParelWorldAchievements.MaxTitle + " letters.", null, list);
                if (!string.IsNullOrEmpty(a.description) && a.description.Length > ParelWorldAchievements.MaxDescription)
                    report.AddWarning("The description of " + name + " is cut to " + ParelWorldAchievements.MaxDescription + " letters.", null, list);
                if (a.goal < 1 || a.goal > ParelWorldAchievements.MaxGoal)
                    report.AddWarning("The goal of " + name + " is " + a.goal + "; it counts as " + ParelAchievementsState.Goal(a) + " (1 to " + ParelWorldAchievements.MaxGoal + ").", null, list);
                if (a.icon != null && (a.icon.width > 512 || a.icon.height > 512))
                    report.AddInfo("The picture of " + name + " is " + a.icon.width + "x" + a.icon.height + "; it shows at 52 pixels, so 128x128 is plenty.", null, a.icon);
            }
        }
    }
}
