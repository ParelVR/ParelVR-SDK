using System;
using System.IO;
using ParelVR.VoltHost;
using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.Volt.Simulator
{
    /// <summary>
    /// The world's achievements (its ParelVR World Achievements) in the simulator: the same unlocks, counts and script
    /// events as in ParelVR. Progress is saved in the project's Library so it is still there on the next Play; the
    /// window (K, or the button at the top right) lists it and has Reset to start over. An unlock shows a banner at the
    /// top of the Game view. IsLoaded turns true one frame in, as the account's copy arrives later in ParelVR.
    /// </summary>
    internal sealed class SimulatedAchievements : MonoBehaviour, IVoltAchievementsService
    {
        private const float BannerSeconds = 4f;

        private ParelWorldAchievements _list;
        private ParelAchievementsState _state;
        private string _path;
        private bool _open, _dirty;
        private CursorLockMode _cursorBefore;
        private Vector2 _scroll;
        private Rect _window = new Rect(480f, 60f, 400f, 480f);
        private string _banner;
        private float _bannerUntil;

        public event Action<string> Unlocked;
        public event Action Loaded;

        public void Setup(UnityEngine.SceneManagement.Scene scene)
        {
            _list = ParelWorldAchievements.Find(scene);
            if (_list == null) return;
            _path = Path.Combine(Application.dataPath, "..", "Library", "ParelVR", "Achievements", (string.IsNullOrEmpty(scene.name) ? "World" : scene.name) + ".json");
            Load();
            Debug.Log("[Volt Simulator] World Achievements: " + _state.UnlockedCount + " of " + _state.Count + " earned. Press K to see them.");
        }

        private void Load()
        {
            if (_state != null)
            {
                _state.Changed -= OnChanged;
                _state.Unlocked -= OnUnlocked;
            }
            _state = new ParelAchievementsState(_list);
            try { if (File.Exists(_path)) _state.Merge(File.ReadAllText(_path)); }
            catch (Exception e) { Debug.LogWarning("[Volt Simulator] Could not read the saved achievements: " + e.Message); }
            _state.Changed += OnChanged;
            _state.Unlocked += OnUnlocked;
        }

        private System.Collections.IEnumerator Start()
        {
            yield return null;
            if (_state == null) yield break;
            IsLoaded = true;
            Loaded?.Invoke();
        }

        public bool IsAvailable => _state != null;
        public bool IsLoaded { get; private set; }
        public int Count => _state?.Count ?? 0;
        public int UnlockedCount => _state?.UnlockedCount ?? 0;
        public bool IsUnlocked(string id) => _state != null && _state.IsUnlocked(id);
        public void Unlock(string id) { Warn(id); _state?.Unlock(id); }
        public int GetProgress(string id) => _state?.ProgressOf(id) ?? 0;
        public int GetGoal(string id) => _state?.GoalOf(id) ?? 0;
        public void SetProgress(string id, int progress) { Warn(id); _state?.SetProgress(id, progress); }
        public void AddProgress(string id, int amount) { Warn(id); _state?.AddProgress(id, amount); }

        private void Warn(string id)
        {
            if (_state != null && _state.GoalOf(id) == 0)
                Debug.LogWarning("[Volt Simulator] No achievement has the id \"" + id + "\"; add it to the World Achievements list.", _list);
        }

        private void OnChanged() => _dirty = true;

        private void OnUnlocked(ParelAchievement a)
        {
            _banner = "Achievement unlocked: " + _state.Title(a);
            _bannerUntil = Time.unscaledTime + BannerSeconds;
            Debug.Log("[Volt Simulator] " + _banner + " (" + a.id + ")", _list);
            Unlocked?.Invoke(a.id);
        }

        private void LateUpdate()
        {
            if (!_dirty) return;
            _dirty = false;
            Save();
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, _state.Save());
            }
            catch (Exception e) { Debug.LogWarning("[Volt Simulator] Could not save the achievements: " + e.Message); }
        }

        private void StartOver()
        {
            try { if (File.Exists(_path)) File.Delete(_path); }
            catch (Exception e) { Debug.LogWarning("[Volt Simulator] Could not delete the saved achievements: " + e.Message); }
            Load();
            Debug.Log("[Volt Simulator] Achievements reset. Scripts see the change from their next check; Play again for a clean start.");
        }

        private void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            if (open) { _cursorBefore = Cursor.lockState; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else { Cursor.lockState = _cursorBefore; Cursor.visible = _cursorBefore != CursorLockMode.Locked; }
        }

        private void OnGUI()
        {
            if (_state == null) return;
            if (_banner != null && Time.unscaledTime < _bannerUntil)
            {
                var style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, richText = true };
                GUI.Box(new Rect(Screen.width * 0.5f - 220f, 14f, 440f, 40f), "<b>" + _banner + "</b>", style);
            }
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.K) { SetOpen(!_open); e.Use(); }
            if (!_open)
            {
                if (GUI.Button(new Rect(Screen.width - 190f, 48f, 178f, 30f), "Achievements " + _state.UnlockedCount + "/" + _state.Count + " (K)")) SetOpen(true);
                return;
            }
            _window = GUILayout.Window(0x57A2, _window, DrawWindow, "Achievements " + _state.UnlockedCount + " of " + _state.Count);
        }

        private void DrawWindow(int id)
        {
            _scroll = GUILayout.BeginScrollView(_scroll);
            var line = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            foreach (ParelAchievement a in _state.All)
            {
                bool done = _state.IsUnlocked(a.id);
                int goal = _state.GoalOf(a.id);
                string state = done ? "<color=#7fe0a0>Unlocked</color>" : goal > 1 ? _state.ProgressOf(a.id) + " / " + goal : "Locked";
                GUILayout.Label("<b>" + _state.Title(a) + "</b>   " + state + "   <color=#808890>" + a.id + (a.secret ? ", secret" : string.Empty) + "</color>", line);
                string about = _state.Description(a);
                if (!string.IsNullOrEmpty(about)) GUILayout.Label("<size=11><color=#a0a8b4>" + about + "</color></size>", line);
                GUILayout.Space(4f);
            }
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset")) StartOver();
            if (GUILayout.Button("Close")) SetOpen(false);
            GUILayout.EndHorizontal();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }

        private void OnDestroy()
        {
            if (_open) SetOpen(false);
            if (_dirty && _state != null) Save();
        }
    }
}
