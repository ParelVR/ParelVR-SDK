using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using ParelVR.SDK.Core.Settings;

namespace ParelVR.SDK.Core.Util
{
    /// <summary>In-memory cache for remote thumbnails shown in Editor UI lists.</summary>
    public static class ParelTextureCache
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, List<Action<Texture2D>>> Waiting = new Dictionary<string, List<Action<Texture2D>>>();

        /// <summary>
        /// The picture when it is already here; otherwise null, and <paramref name="onLoaded"/> runs once it arrives.
        /// Every caller waiting on the same picture is called.
        /// </summary>
        public static Texture2D GetOrFetch(string url, Action<Texture2D> onLoaded)
        {
            string resolved = ResolveUrl(url);
            if (string.IsNullOrEmpty(resolved)) return null;
            if (Cache.TryGetValue(resolved, out var cached) && cached != null) return cached;
            bool fetching = Waiting.TryGetValue(resolved, out List<Action<Texture2D>> waiting);
            if (!fetching) Waiting[resolved] = waiting = new List<Action<Texture2D>>();
            if (onLoaded != null) waiting.Add(onLoaded);
            if (!fetching) _ = FetchAsync(resolved);
            return null;
        }

        /// <summary>Forgets a picture that was replaced on the server under the same address, so it is fetched again.</summary>
        public static void Forget(string url)
        {
            string resolved = ResolveUrl(url);
            if (!string.IsNullOrEmpty(resolved)) Cache.Remove(resolved);
        }

        private static string ResolveUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return url;
            }

            return ParelEnvironment.BaseUrl + (url.StartsWith("/") ? url : "/" + url);
        }

        private static async System.Threading.Tasks.Task FetchAsync(string url)
        {
            Texture2D texture = null;
            try
            {
                using var request = UnityWebRequestTexture.GetTexture(url);
                var operation = request.SendWebRequest();
                while (!operation.isDone) await System.Threading.Tasks.Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    texture = DownloadHandlerTexture.GetContent(request);
                    Cache[url] = texture;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ParelVR SDK] Could not load thumbnail '{url}': {ex.Message}");
            }

            if (!Waiting.TryGetValue(url, out List<Action<Texture2D>> waiting)) return;
            Waiting.Remove(url);
            if (texture == null) return;
            foreach (Action<Texture2D> callback in waiting)
            {
                try { callback(texture); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }
    }
}
