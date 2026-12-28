using System;
using System.IO;
using UnityEngine;

namespace ParelVR.SDK.Core
{
    public static class ParelGameFolders
    {
        /// <summary>The game's Application.persistentDataPath on this computer, where it reads SDK test builds (an SDK project's own differs).</summary>
        public static string PersistentData(string company, string product)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (Application.platform != RuntimePlatform.LinuxEditor) return Path.Combine(home, "AppData", "LocalLow", company, product);
            string config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            return Path.Combine(string.IsNullOrEmpty(config) ? Path.Combine(home, ".config") : config, "unity3d", company, product);
        }
    }
}
