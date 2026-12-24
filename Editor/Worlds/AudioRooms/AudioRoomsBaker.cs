using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using ParelVR.SDK.Build;
using ParelVR.WorldSDK;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Finds the rooms of every open scene that has a 3D Audio component hearing by Rooms, when the world is built (or
    /// from the menu), and stores them in the scene for the game.
    /// </summary>
    internal static class AudioRoomsBaker
    {
        private const string HolderName = "[3D Audio Rooms]";

        [InitializeOnLoadMethod]
        private static void Hook() => WorldBuilder.BakeAudioRooms = BakeWorld;

        [MenuItem("ParelVR SDK/3D Audio Rooms/Find Rooms Now")]
        private static void FindNow()
        {
            string report = BakeOpenScenes();
            Debug.Log(string.IsNullOrEmpty(report) ? "[ParelVR SDK] No 3D Audio component hears by Rooms in the open scenes." : report);
        }

        [MenuItem("ParelVR SDK/3D Audio Rooms/Find Rooms Now", true)]
        private static bool CanFindNow() => !EditorApplication.isPlaying;

        internal static string BakeOpenScenes()
        {
            var report = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !string.IsNullOrEmpty(scene.path)) report.Add(BakeSafely(scene));
            }

            return Join(report);
        }

        /// <summary>World build: the open scenes, then every other scene of the world, opened and closed again.</summary>
        private static string BakeWorld()
        {
            var report = new List<string> { BakeOpenScenes() };
            foreach (string path in WorldScenes.BuildOrder())
            {
                if (SceneManager.GetSceneByPath(path).isLoaded) continue;
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                report.Add(BakeSafely(scene));
                if (scene.isDirty) EditorSceneManager.SaveScene(scene);
                EditorSceneManager.CloseScene(scene, true);
            }

            return Join(report);
        }

        private static string Join(List<string> lines)
        {
            lines.RemoveAll(string.IsNullOrEmpty);
            return string.Join("\n", lines);
        }

        private static string BakeSafely(Scene scene)
        {
            try
            {
                return Bake(scene);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                return $"[ParelVR SDK] 3D Audio Rooms in {scene.name} could not be found: {e.Message}";
            }
        }

        private static string Bake(Scene scene)
        {
            List<ParelRaycastAudio> owners = Owners(scene);
            ParelAudioRoomsBake holder = InScene<ParelAudioRoomsBake>(scene).Find(_ => true);
            if (owners.Count == 0)
            {
                if (holder != null) Remove(scene, holder);
                return "";
            }

            var clock = Stopwatch.StartNew();
            List<ParelAudioOpening> doors = InScene<ParelAudioOpening>(scene);
            ParelAudioRoomsSettings chosen = Settings(owners, out string clash);
            ParelAudioRoomsSettings settings = chosen != null ? chosen : ScriptableObject.CreateInstance<ParelAudioRoomsSettings>();
            try
            {
                AudioRoomsFind found = AudioRoomsFind.Run(scene, owners, InScene<ParelAudioRoom>(scene), settings);
                ParelAudioRoomsData fresh = AudioRoomsAssemble.ToData(found, doors);
                string waves = owners.Exists(o => o.bakeBassWithWaves) ? AudioRoomsWaveRefine.Apply(found, fresh) : "";
                ParelAudioRoomsData data = Save(scene, fresh);
                Store(scene, holder, data, doors, chosen);
                return $"[ParelVR SDK] 3D Audio Rooms in {scene.name}: {data.zones.Length} rooms, {data.openings.Length} openings, " +
                       $"{data.walls.Length} walls, {found.Space.Probes.Length} probes, {found.Space.Tree.MinLeaf * 100f:0.#} cm detail, " +
                       $"{clock.Elapsed.TotalSeconds:0.0} s.{waves}{found.Warning}{clash}\n  Steps start at: {found.Times}";
            }
            finally
            {
                if (chosen == null) Object.DestroyImmediate(settings);
            }
        }

        /// <summary>
        /// Points the scene's found rooms at the Rooms Settings its components use now, so a new or swapped settings
        /// asset hears by its own Hearing While Playing values without finding the rooms again.
        /// </summary>
        internal static void LinkSettings(Scene scene)
        {
            ParelAudioRoomsBake holder = InScene<ParelAudioRoomsBake>(scene).Find(_ => true);
            if (holder == null) return;
            ParelAudioRoomsSettings chosen = Settings(Owners(scene), out _);
            if (holder.settings == chosen) return;
            Undo.RecordObject(holder, "Use 3D Audio Rooms Settings");
            holder.settings = chosen;
            EditorUtility.SetDirty(holder);
        }

        private static List<ParelRaycastAudio> Owners(Scene scene) =>
            InScene<ParelRaycastAudio>(scene).FindAll(o => o.hearing == ParelRaycastAudio.Hearing.Rooms);

        /// <summary>The Rooms Settings the components point at; with several different ones, the first and a note.</summary>
        private static ParelAudioRoomsSettings Settings(List<ParelRaycastAudio> owners, out string clash)
        {
            ParelAudioRoomsSettings first = null;
            clash = "";
            foreach (ParelRaycastAudio o in owners)
            {
                if (o.roomsSettings == null) continue;
                if (first == null) first = o.roomsSettings;
                else if (o.roomsSettings != first) clash = $" The 3D Audio components point at different Rooms Settings; '{first.name}' was used.";
            }

            return first;
        }

        internal static List<T> InScene<T>(Scene scene) where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects()) found.AddRange(root.GetComponentsInChildren<T>(true));
            return found;
        }

        private static ParelAudioRoomsData Save(Scene scene, ParelAudioRoomsData fresh)
        {
            string path = Path.Combine(Path.GetDirectoryName(scene.path) ?? "Assets", scene.name + "_AudioRooms.asset").Replace('\\', '/');
            var existing = AssetDatabase.LoadAssetAtPath<ParelAudioRoomsData>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }

            fresh.name = existing.name;
            EditorUtility.CopySerialized(fresh, existing);
            Object.DestroyImmediate(fresh);
            existing.Changed();
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        private static void Store(Scene scene, ParelAudioRoomsBake holder, ParelAudioRoomsData data, List<ParelAudioOpening> doors, ParelAudioRoomsSettings settings)
        {
            if (holder == null)
            {
                var go = new GameObject(HolderName);
                SceneManager.MoveGameObjectToScene(go, scene);
                holder = go.AddComponent<ParelAudioRoomsBake>();
            }

            holder.data = data;
            holder.doors = doors.ToArray();
            holder.settings = settings;
            foreach (ParelAudioOpening door in doors)
            {
                Undo.RecordObject(door, "Find 3D Audio Rooms");
                door.MarkBuiltPose();
                PrefabUtility.RecordPrefabInstancePropertyModifications(door);
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(holder);
            EditorUtility.SetDirty(holder);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void Remove(Scene scene, ParelAudioRoomsBake holder)
        {
            Object.DestroyImmediate(holder.gameObject.name == HolderName ? (Object)holder.gameObject : holder);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
