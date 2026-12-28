using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.SDK.Core.Http;

namespace ParelVR.SDK.Backend
{
    [Serializable]
    public class WorldRecord
    {
        public string id;
        public string name;
        public string description;
        public string authorName;
        /// <summary>"public" for a world everyone can find. The Builder sends back what the world has when it updates one.</summary>
        public string releaseStatus;
        public string thumbnailUrl;
        public int recommendedCapacity;
        public int maximumCapacity;
        public List<string> tags;
        public bool allowDebugging;
        public List<string> contentWarnings;
        public string createdAt;
        public string updatedAt;

        /// <summary>The builds the world has: "windows" for PC / PCVR, "android" for Meta / Standalone VR.</summary>
        public AvatarPlatformsRecord platforms;
        /// <summary>"pc" and/or "standalone"; empty for worlds published before platforms could be picked (both).</summary>
        public List<string> targetPlatforms;
        public ParelQuestConversionRecord questConversion;
    }

    [Serializable]
    public class WorldListResponse
    {
        public bool success;
        public string scope;
        public List<WorldRecord> worlds;
    }

    [Serializable]
    public class WorldResponse
    {
        public bool success;
        public string message;
        public WorldRecord world;
    }

    public static class WorldApiClient
    {
        /// <summary>
        /// Fetches the worlds owned by the currently authenticated user.
        /// </summary>
        public static async Task<List<WorldRecord>> GetMyWorldsAsync(CancellationToken ct = default)
        {
            var res = await ParelApiClient.GetJsonAsync<WorldListResponse>("/api/parelvr/worlds?scope=mine", ct);
            return res?.worlds ?? new List<WorldRecord>();
        }

        /// <summary>
        /// Deletes one of the signed-in user's worlds.
        /// </summary>
        public static Task<WorldResponse> DeleteWorldAsync(string worldId, CancellationToken ct = default)
        {
            return ParelApiClient.DeleteJsonAsync<WorldResponse>($"/api/parelvr/worlds/{worldId}", ct);
        }

        /// <summary>
        /// Uploads a built AssetBundle to a specific world and platform.
        /// </summary>
        public static async Task<WorldResponse> UploadBundleAsync(
            string worldId, 
            string platform, 
            byte[] bundleData, 
            IProgress<float> progress = null, 
            CancellationToken ct = default)
        {
            string url = $"/api/parelvr/worlds/{worldId}/bundle?platform={platform}";

            // Big bundles go up in parts (the proxy refuses bodies over 100 MB); the server joins and checks them.
            return bundleData != null && bundleData.Length > ParelApiClient.ChunkThresholdBytes
                ? await ParelApiClient.PutChunkedAsync<WorldResponse>($"/api/parelvr/worlds/{worldId}/bundle", $"platform={platform}", bundleData, progress, ct)
                : await ParelApiClient.PutBytesAsync<WorldResponse>(url, bundleData, "application/octet-stream", progress, ct);
        }

        /// <summary>
        /// Uploads a world's thumbnail. The picture has to be a JPEG: that is what the request says it is.
        /// </summary>
        public static Task<WorldResponse> UploadImageAsync(
            string worldId, 
            byte[] jpegData, 
            CancellationToken ct = default)
        {
            return ParelApiClient.PutBytesAsync<WorldResponse>($"/api/parelvr/worlds/{worldId}/image", jpegData, "image/jpeg", null, ct);
        }

        /// <summary>
        /// Saves the world's menu page: credits, shop theme, store, tiers and in-game products.
        /// </summary>
        public static Task<WorldResponse> SaveWorldPageAsync(string worldId, string pageJson, CancellationToken ct = default)
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(pageJson ?? "{}");
            return ParelApiClient.PutBytesAsync<WorldResponse>($"/api/parelvr/worlds/{worldId}/page", body, "application/json", null, ct);
        }

        /// <summary>
        /// Uploads one picture of the world's menu page (slot = "shop-background" or "store/items/{id}/image").
        /// </summary>
        public static Task<WorldResponse> UploadWorldPageImageAsync(string worldId, string slot, byte[] imageData, string contentType, CancellationToken ct = default)
        {
            return ParelApiClient.PutBytesAsync<WorldResponse>($"/api/parelvr/worlds/{worldId}/page/{slot}", imageData, contentType, null, ct);
        }

        [Serializable]
        public struct CreateWorldRequest
        {
            public string blueprintId;
            public string name;
            public string description;
            public string authorName;
            public string releaseStatus;
            public List<string> tags;
            public int recommendedCapacity;
            public int maximumCapacity;
            public bool allowDebugging;
            public bool portalEnabled;
            public List<string> contentWarnings;
            /// <summary>Upload for someone else: the approved request this new world is created for (it becomes theirs).</summary>
            public string uploadRequestId;
        }

        /// <summary>
        /// Creates a new world entry or updates an existing one (if blueprintId is provided).
        /// </summary>
        public static async Task<WorldRecord> CreateWorldAsync(CreateWorldRequest payload, CancellationToken ct = default)
        {
            var res = await ParelApiClient.PostJsonAsync<WorldResponse>("/api/parelvr/worlds", payload, ct);
            return res?.world;
        }
    }
}
