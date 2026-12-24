using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.WorldSDK
{
    /// <summary>One achievement a player can earn in a world.</summary>
    [Serializable]
    public sealed class ParelAchievement
    {
        [Tooltip("Scripts name the achievement by this (VoltAchievements, OnAchievementUnlocked). Unique in the world. Keep it once players have earned it: their unlock is saved under it.")]
        public string id = "achievement";
        [Tooltip("The achievement's name.")]
        public string title = "Achievement";
        [Tooltip("What the player does to earn it.")]
        public string description = string.Empty;
        [Tooltip("Its picture, square. Optional.")]
        public Texture2D icon;
        [Tooltip("Steps to earn it. 1 unlocks at once; more counts progress (find 10 coins) and unlocks when the count reaches it.")]
        [Min(1)] public int goal = 1;
        [Tooltip("Players see \"Secret achievement\" instead of its name and description until they earn it.")]
        public bool secret;
    }

    /// <summary>
    /// The world's achievements: a list players see in the world's page of ParelVR's main menu, each with its name,
    /// description, picture and, for counted ones, a progress bar. Volt scripts unlock them for the local player
    /// (VoltAchievements.Unlock, AddProgress); ParelVR shows a notification, saves the unlock on the player's device and
    /// on their account, so it is there on their next visit and on their other devices. One per world.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ParelVR/World SDK/World Achievements")]
    public sealed class ParelWorldAchievements : MonoBehaviour
    {
        public const int MaxAchievements = 100;
        public const int MaxTitle = 64;
        public const int MaxDescription = 160;
        public const int MaxGoal = 1000000;

        public List<ParelAchievement> achievements = new List<ParelAchievement> { new ParelAchievement() };

        /// <summary>The achievement with this id, or null.</summary>
        public ParelAchievement Find(string id)
        {
            if (achievements == null || string.IsNullOrEmpty(id)) return null;
            foreach (ParelAchievement a in achievements)
                if (a != null && a.id == id) return a;
            return null;
        }

        /// <summary>The achievements in the loaded scene, or null.</summary>
        public static ParelWorldAchievements Find(UnityEngine.SceneManagement.Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                ParelWorldAchievements found = root.GetComponentInChildren<ParelWorldAchievements>(true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
