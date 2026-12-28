using System.IO;

namespace ParelVR.SDK.Avatars.Build
{
    public static class ParelAssetNames
    {
        /// <summary><paramref name="name"/> made safe for a file name on this computer, or <paramref name="fallback"/> when empty.</summary>
        public static string Safe(string name, string fallback)
        {
            string safe = string.IsNullOrWhiteSpace(name) ? fallback : name.Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
            return safe;
        }
    }
}
