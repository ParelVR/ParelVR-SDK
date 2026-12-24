using System;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.SDK.Core.Http;

namespace ParelVR.SDK.Backend
{
    [Serializable]
    public sealed class MarketPerformance
    {
        public int triangleCount;
        public int materialCount;
    }

    [Serializable]
    public sealed class MarketBuildRecord
    {
        public string platform;
        public string bundleUrl;
        public long size;
        public string sha256;
        public string uploadedAt;
    }

    [Serializable]
    public sealed class MarketPlatforms
    {
        public MarketBuildRecord windows;
        public MarketBuildRecord android;
    }

    [Serializable]
    public sealed class MarketListing
    {
        public bool listed;
        public int price;
        public string listedAt;
        public int sales;
    }

    /// <summary>A Market item (prop or cosmetic) as its creator sees it.</summary>
    [Serializable]
    public sealed class MarketItemRecord
    {
        public string id;
        public string kind;
        public string slot;
        public string name;
        public string description;
        public string[] tags;
        public string authorName;
        public string thumbnailUrl;
        public MarketPlatforms platforms;
        public MarketPerformance performance;
        /// <summary>"pending", "approved" or "rejected": staff look at every new item and every new build before it can sell.</summary>
        public string review;
        public string reviewNote;
        public MarketListing listing;
        public bool onSale;
        public int sales;
        public string createdAt;
        public string updatedAt;

        public bool HasBuild(string platform)
        {
            MarketBuildRecord build = platform == "android" ? platforms?.android : platforms?.windows;
            return build != null && !string.IsNullOrEmpty(build.bundleUrl);
        }
    }

    [Serializable]
    public sealed class MarketItemResponse
    {
        public bool success;
        public MarketItemRecord item;
    }

    [Serializable]
    public sealed class MarketItemListResponse
    {
        public bool success;
        public MarketItemRecord[] items;
        /// <summary>Whether the creator has ParelVR+ (needed to sell for Credits, and to list avatars at all).</summary>
        public bool plus;
    }

    [Serializable]
    public sealed class MarketAvatarListingResponse
    {
        public bool success;
        public MarketListing listing;
        public bool plus;
    }

    [Serializable]
    public sealed class MarketItemRequest
    {
        public string kind;
        public string slot;
        public string name;
        public string description;
        public string[] tags;
        public string authorName;
        public MarketPerformance performance;
    }

    [Serializable]
    public sealed class MarketListingRequest
    {
        public bool listed;
        public int price;
    }

    /// <summary>
    /// The Market's creator side (/api/parelvr/market): props and cosmetics made in an Others project, and the
    /// listing of avatars. Free listings are open to everyone except avatars; listing an avatar, or asking Credits
    /// for anything, needs ParelVR+ (the server answers 403 with the reason otherwise).
    /// </summary>
    public static class MarketApiClient
    {
        private const string Root = "/api/parelvr/market";

        /// <summary>Most a price may be, in Credits.</summary>
        public const int MaxPrice = 1000000;

        public static Task<MarketItemListResponse> GetMyItemsAsync(CancellationToken ct = default) =>
            ParelApiClient.GetJsonAsync<MarketItemListResponse>(Root + "/items", ct);

        public static async Task<MarketItemRecord> GetItemAsync(string id, CancellationToken ct = default) =>
            (await ParelApiClient.GetJsonAsync<MarketItemResponse>(Root + "/items/" + Uri.EscapeDataString(id), ct))?.item;

        public static async Task<MarketItemRecord> CreateItemAsync(MarketItemRequest request, CancellationToken ct = default) =>
            (await ParelApiClient.PostJsonAsync<MarketItemResponse>(Root + "/items", request, ct))?.item;

        public static async Task<MarketItemRecord> UpdateItemAsync(string id, MarketItemRequest request, CancellationToken ct = default) =>
            (await ParelApiClient.PatchJsonAsync<MarketItemResponse>(Root + "/items/" + Uri.EscapeDataString(id), request, ct))?.item;

        public static Task DeleteItemAsync(string id, CancellationToken ct = default) =>
            ParelApiClient.DeleteJsonAsync<MarketItemResponse>(Root + "/items/" + Uri.EscapeDataString(id), ct);

        /// <summary>Uploads one platform's build ("windows" or "android"); large ones go up in parts.</summary>
        public static async Task<MarketItemRecord> UploadBundleAsync(string id, string platform, byte[] bundle, IProgress<float> progress, CancellationToken ct = default)
        {
            string root = Root + "/items/" + Uri.EscapeDataString(id) + "/bundle";
            string query = "platform=" + Uri.EscapeDataString(platform);
            MarketItemResponse response = bundle.Length > ParelApiClient.ChunkThresholdBytes
                ? await ParelApiClient.PutChunkedAsync<MarketItemResponse>(root, query, bundle, progress, ct)
                : await ParelApiClient.PutBytesAsync<MarketItemResponse>(root + "?" + query, bundle, "application/octet-stream", progress, ct);
            return response?.item;
        }

        /// <summary>The picture buyers see on the Market (PNG or JPG).</summary>
        public static async Task<MarketItemRecord> UploadPictureAsync(string id, byte[] image, bool png, CancellationToken ct = default) =>
            (await ParelApiClient.PutBytesAsync<MarketItemResponse>(Root + "/items/" + Uri.EscapeDataString(id) + "/image", image,
                png ? "image/png" : "image/jpeg", null, ct))?.item;

        public static async Task<MarketItemRecord> SetListingAsync(string id, bool listed, int price, CancellationToken ct = default) =>
            (await ParelApiClient.PutJsonAsync<MarketItemResponse>(Root + "/items/" + Uri.EscapeDataString(id) + "/listing",
                new MarketListingRequest { listed = listed, price = price }, ct))?.item;

        public static Task<MarketAvatarListingResponse> GetAvatarListingAsync(string avatarId, CancellationToken ct = default) =>
            ParelApiClient.GetJsonAsync<MarketAvatarListingResponse>(Root + "/avatars/" + Uri.EscapeDataString(avatarId) + "/listing", ct);

        public static Task<MarketAvatarListingResponse> SetAvatarListingAsync(string avatarId, bool listed, int price, CancellationToken ct = default) =>
            ParelApiClient.PutJsonAsync<MarketAvatarListingResponse>(Root + "/avatars/" + Uri.EscapeDataString(avatarId) + "/listing",
                new MarketListingRequest { listed = listed, price = price }, ct);

        /// <summary>The words for a price: "Free" or "1,200 Credits".</summary>
        public static string PriceLabel(int price) => price <= 0 ? "Free" : price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " Credits";

        /// <summary>The words for a review state.</summary>
        public static string ReviewLabel(string review)
        {
            switch (review)
            {
                case "approved": return "Approved";
                case "rejected": return "Not approved";
                default: return "Waiting for review";
            }
        }
    }
}
