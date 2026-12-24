using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Core.Auth;
using ParelVR.SDK.Core.Http;
using ParelVR.SDK.Core.Settings;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;
using static ParelVR.SDK.Core.ControlPanel.ParelUi;

namespace ParelVR.SDK.Items.UI
{
    public sealed partial class ItemsContentTab
    {
        private static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();
        private int _request;

        private async Task RefreshAsync()
        {
            if (_container == null) return;
            int request = ++_request;
            _container.Clear();
            if (!ParelSession.IsLoggedIn)
            {
                Card(_container, "Content Manager").Add(Hint("Sign in on the Authentication tab to see your props and cosmetics."));
                return;
            }
            _container.Add(Hint("Loading your items..."));
            MarketItemListResponse mine;
            try
            {
                mine = await MarketApiClient.GetMyItemsAsync();
            }
            catch (Exception ex)
            {
                if (request != _request) return;
                _container.Clear();
                Card(_container, "Content Manager").Add(Hint("Couldn't load your items: " + ex.Message));
                return;
            }
            if (request != _request) return;
            Render(mine);
        }

        private void Render(MarketItemListResponse mine)
        {
            _container.Clear();
            bool cosmetics = ParelModeManager.OtherKind == ParelOtherKind.Cosmetics;
            string kind = cosmetics ? "cosmetic" : "prop";
            MarketItemRecord[] items = (mine?.items ?? new MarketItemRecord[0]).Where(i => i.kind == kind).ToArray();

            VisualElement head = Card(_container, cosmetics ? "Your Cosmetics" : "Your Props");
            head.Add(Hint(mine != null && mine.plus
                ? "ParelVR+ is active: list for free, or set a price in Credits."
                : "List for free. Setting a price in Credits needs ParelVR+."));
            VisualElement row = Row();
            row.Add(Button("Refresh", () => _ = RefreshAsync()));
            head.Add(row);
            if (items.Length == 0) head.Add(Hint("Nothing published yet. Build & Publish one from the Builder tab."));
            foreach (MarketItemRecord item in items) _container.Add(ItemCard(item, mine != null && mine.plus));
        }

        private VisualElement ItemCard(MarketItemRecord item, bool plus)
        {
            VisualElement card = Card(null);
            VisualElement row = Row();
            row.style.alignItems = Align.FlexStart;
            row.Add(PictureFrame(192, 108, out Image picture, "No picture"));
            _ = LoadPictureAsync(item.thumbnailUrl, picture);

            var info = new VisualElement();
            info.style.flexGrow = 1;
            info.style.flexShrink = 1;
            info.style.marginLeft = 14;
            Label name = Bold(string.IsNullOrEmpty(item.name) ? "(unnamed)" : item.name);
            name.style.fontSize = 14;
            info.Add(name);
            info.Add(Hint(item.id + (item.kind == "cosmetic" ? " · Portal frame" : " · Prop")));
            VisualElement pills = Row();
            pills.style.flexWrap = Wrap.Wrap;
            pills.style.marginTop = 6;
            pills.Add(Pill(MarketApiClient.ReviewLabel(item.review), item.review == "approved" ? "bk-pill-good" : item.review == "rejected" ? "bk-pill-bad" : "bk-pill-neutral"));
            if (item.HasBuild("windows")) pills.Add(Pill("PC", "bk-pill-accent"));
            if (item.HasBuild("android")) pills.Add(Pill("Quest", "bk-pill-accent"));
            if (item.onSale) pills.Add(Pill("On the Market · " + MarketApiClient.PriceLabel(item.listing?.price ?? 0), "bk-pill-good"));
            info.Add(pills);
            if (item.review == "rejected" && !string.IsNullOrEmpty(item.reviewNote)) info.Add(Hint("Staff: " + item.reviewNote));
            info.Add(Hint($"{item.sales:N0} {(item.sales == 1 ? "owner" : "owners")} · {item.performance?.triangleCount ?? 0:N0} triangles"));
            row.Add(info);
            row.Add(Actions(item, plus));
            card.Add(row);
            return card;
        }

        private VisualElement Actions(MarketItemRecord item, bool plus)
        {
            var actions = new VisualElement();
            actions.style.width = 200;
            actions.style.flexShrink = 0;
            actions.style.marginLeft = 12;
            var listed = new Toggle("Listed on the Market") { value = item.listing != null && item.listing.listed };
            var price = new IntegerField("Price (Credits)") { value = item.listing?.price ?? 0 };
            price.SetEnabled(plus);
            actions.Add(listed);
            actions.Add(price);
            actions.Add(Hint(plus ? "0 = free." : "Free. A price needs ParelVR+."));
            actions.Add(Button("Save listing", () => _ = SaveListingAsync(item, listed.value, plus ? price.value : 0), "bk-btn-primary"));
            actions.Add(Button("Copy ID", () => EditorGUIUtility.systemCopyBuffer = item.id));
            actions.Add(Button("Delete", () => _ = DeleteAsync(item), "bk-btn-danger"));
            return actions;
        }

        private async Task SaveListingAsync(MarketItemRecord item, bool listed, int price)
        {
            if (price < 0 || price > MarketApiClient.MaxPrice)
            {
                EditorUtility.DisplayDialog("Listing", $"A price is 0 to {MarketApiClient.MaxPrice:N0} Credits.", "OK");
                return;
            }
            try
            {
                await MarketApiClient.SetListingAsync(item.id, listed, price);
                if (listed && item.review != "approved")
                    EditorUtility.DisplayDialog("Listing", "Saved. It shows on the Market once staff approve it.", "OK");
            }
            catch (ParelApiException ex)
            {
                EditorUtility.DisplayDialog("Listing", ex.Message, "OK");
            }
            await RefreshAsync();
        }

        private async Task DeleteAsync(MarketItemRecord item)
        {
            if (!EditorUtility.DisplayDialog("Delete", $"Delete '{item.name}' from the Market? Players who already have it keep it.", "Delete", "Cancel")) return;
            try
            {
                await MarketApiClient.DeleteItemAsync(item.id);
            }
            catch (ParelApiException ex)
            {
                EditorUtility.DisplayDialog("Delete", ex.Message, "OK");
            }
            await RefreshAsync();
        }

        private static async Task LoadPictureAsync(string url, Image into)
        {
            if (string.IsNullOrEmpty(url)) return;
            if (Pictures.TryGetValue(url, out Texture2D cached) && cached != null)
            {
                into.image = cached;
                return;
            }
            using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
            {
                UnityWebRequestAsyncOperation op = request.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (request.result != UnityWebRequest.Result.Success) return;
                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                Pictures[url] = texture;
                into.image = texture;
            }
        }
    }
}
