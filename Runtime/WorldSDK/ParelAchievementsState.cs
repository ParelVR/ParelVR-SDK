using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>
    /// The local player's progress on a world's achievements, shared by ParelVR and the SDK's simulator: what scripts
    /// unlock and count, what the menu page lists, and the saved text kept on the device and the account. An unlock is
    /// for good; saved copies merge (an unlock in either stays, the higher count wins), and saved ids the world no
    /// longer lists are kept, so a later version that brings them back finds them.
    /// </summary>
    public sealed class ParelAchievementsState
    {
        [Serializable]
        private sealed class SavedEntry
        {
            public string id;
            public int progress;
            public long unlockedAt;
        }

        [Serializable]
        private sealed class SavedFile
        {
            public int version = 1;
            public List<SavedEntry> items = new List<SavedEntry>();
        }

        private sealed class Entry
        {
            public ParelAchievement Def;
            public int Progress;
            public long UnlockedAt;   // Unix seconds; 0 while locked
        }

        private readonly List<Entry> _list = new List<Entry>();
        private readonly Dictionary<string, Entry> _byId = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, SavedEntry> _unlisted = new Dictionary<string, SavedEntry>(StringComparer.Ordinal);

        /// <summary>The player earned an achievement just now.</summary>
        public event Action<ParelAchievement> Unlocked;
        /// <summary>Something the page shows changed (an unlock, a count, a merged saved copy).</summary>
        public event Action Changed;

        public ParelAchievementsState(ParelWorldAchievements source)
        {
            if (source == null || source.achievements == null) return;
            foreach (ParelAchievement a in source.achievements)
            {
                if (a == null || string.IsNullOrWhiteSpace(a.id) || _byId.ContainsKey(a.id)) continue;
                if (_list.Count >= ParelWorldAchievements.MaxAchievements) break;
                var e = new Entry { Def = a };
                _list.Add(e);
                _byId.Add(a.id, e);
            }
        }

        // ── reading ──────────────────────────────────────────────────────────

        public int Count => _list.Count;

        public int UnlockedCount
        {
            get
            {
                int n = 0;
                foreach (Entry e in _list) if (e.UnlockedAt > 0) n++;
                return n;
            }
        }

        /// <summary>The world's achievements in the creator's order.</summary>
        public IEnumerable<ParelAchievement> All
        {
            get { foreach (Entry e in _list) yield return e.Def; }
        }

        public bool IsUnlocked(string id) => _byId.TryGetValue(id ?? string.Empty, out Entry e) && e.UnlockedAt > 0;
        public int ProgressOf(string id) => _byId.TryGetValue(id ?? string.Empty, out Entry e) ? e.Progress : 0;
        public int GoalOf(string id) => _byId.TryGetValue(id ?? string.Empty, out Entry e) ? Goal(e.Def) : 0;
        /// <summary>When it was earned, local time; null while locked.</summary>
        public DateTime? UnlockedAt(string id) =>
            _byId.TryGetValue(id ?? string.Empty, out Entry e) && e.UnlockedAt > 0 ? DateTimeOffset.FromUnixTimeSeconds(e.UnlockedAt).LocalDateTime : (DateTime?)null;

        /// <summary>What the page shows as the name: "Secret achievement" for a secret one still locked.</summary>
        public string Title(ParelAchievement a) => Hidden(a) ? "Secret achievement" : Trim(a.title, ParelWorldAchievements.MaxTitle, a.id);
        public string Description(ParelAchievement a) => Hidden(a) ? "Keep exploring to find it." : Trim(a.description, ParelWorldAchievements.MaxDescription, string.Empty);
        public bool Hidden(ParelAchievement a) => a != null && a.secret && !IsUnlocked(a.id);

        public static int Goal(ParelAchievement a) => a == null ? 1 : Mathf.Clamp(a.goal, 1, ParelWorldAchievements.MaxGoal);

        // ── scripts ──────────────────────────────────────────────────────────

        public void Unlock(string id)
        {
            if (_byId.TryGetValue(id ?? string.Empty, out Entry e)) SetProgress(e, Goal(e.Def));
        }

        /// <summary>Sets the count (kept between 0 and the goal); reaching the goal unlocks it. An unlocked one stays unlocked.</summary>
        public void SetProgress(string id, int progress)
        {
            if (_byId.TryGetValue(id ?? string.Empty, out Entry e)) SetProgress(e, progress);
        }

        public void AddProgress(string id, int amount)
        {
            if (amount == 0 || !_byId.TryGetValue(id ?? string.Empty, out Entry e)) return;
            SetProgress(e, (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)e.Progress + amount)));
        }

        private void SetProgress(Entry e, int progress)
        {
            if (e.UnlockedAt > 0) return;
            int goal = Goal(e.Def);
            int value = Mathf.Clamp(progress, 0, goal);
            if (value == e.Progress) return;
            e.Progress = value;
            if (value >= goal)
            {
                e.UnlockedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                Raise(Changed);
                try { Unlocked?.Invoke(e.Def); }
                catch (Exception ex) { Debug.LogException(ex); }
                return;
            }
            Raise(Changed);
        }

        // ── saved copies ─────────────────────────────────────────────────────

        /// <summary>The player's progress as text, for the device and the account.</summary>
        public string Save()
        {
            var file = new SavedFile();
            foreach (Entry e in _list)
                if (e.Progress > 0 || e.UnlockedAt > 0) file.items.Add(new SavedEntry { id = e.Def.id, progress = e.Progress, unlockedAt = e.UnlockedAt });
            file.items.AddRange(_unlisted.Values);
            return JsonUtility.ToJson(file);
        }

        /// <summary>Merges a saved copy in. Raises no unlock: these were earned before. Returns whether anything changed.</summary>
        public bool Merge(string saved)
        {
            if (string.IsNullOrWhiteSpace(saved)) return false;
            SavedFile file;
            try { file = JsonUtility.FromJson<SavedFile>(saved); }
            catch (Exception) { return false; }
            if (file?.items == null) return false;
            bool changed = false;
            foreach (SavedEntry s in file.items)
            {
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                if (!_byId.TryGetValue(s.id, out Entry e))
                {
                    changed |= KeepUnlisted(s);
                    continue;
                }
                int goal = Goal(e.Def);
                int progress = Mathf.Clamp(s.progress, 0, goal);
                // Earned with a goal this version has raised: still earned.
                long unlocked = s.unlockedAt > 0 ? s.unlockedAt : progress >= goal ? DateTimeOffset.UtcNow.ToUnixTimeSeconds() : 0;
                if (unlocked > 0) progress = goal;
                if (progress > e.Progress) { e.Progress = progress; changed = true; }
                if (unlocked > 0 && (e.UnlockedAt == 0 || unlocked < e.UnlockedAt)) { e.UnlockedAt = unlocked; e.Progress = goal; changed = true; }
            }
            if (changed) Raise(Changed);
            return changed;
        }

        private bool KeepUnlisted(SavedEntry s)
        {
            if (_unlisted.Count >= ParelWorldAchievements.MaxAchievements && !_unlisted.ContainsKey(s.id)) return false;
            if (_unlisted.TryGetValue(s.id, out SavedEntry had) && had.progress >= s.progress &&
                (s.unlockedAt == 0 || (had.unlockedAt > 0 && had.unlockedAt <= s.unlockedAt))) return false;
            _unlisted[s.id] = new SavedEntry
            {
                id = s.id,
                progress = Math.Max(s.progress, had?.progress ?? 0),
                unlockedAt = had != null && had.unlockedAt > 0 && (s.unlockedAt == 0 || had.unlockedAt < s.unlockedAt) ? had.unlockedAt : s.unlockedAt
            };
            return true;
        }

        private static void Raise(Action a)
        {
            try { a?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        private static string Trim(string s, int max, string fallback)
        {
            if (string.IsNullOrWhiteSpace(s)) return fallback ?? string.Empty;
            s = s.Replace('\n', ' ').Replace('\r', ' ').Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }
    }
}
