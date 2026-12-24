using System;
using System.Threading.Tasks;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Core.Http;
using UnityEditor;
using UnityEngine.UIElements;

namespace ParelVR.SDK.Avatars.UI
{
    /// <summary>
    /// Monetization: an avatar's listing on the Market. Listing avatars needs ParelVR+; a price in Credits needs the
    /// avatar to be Private (buyers get to wear it when they buy it; a public avatar is anyone's to wear already).
    /// </summary>
    public abstract partial class AvatarsTab
    {
        private VisualElement MarketRow(AvatarRecord record)
        {
            var panel = new VisualElement();
            panel.style.marginTop = 10;
            panel.style.borderTopWidth = 1;
            panel.style.borderTopColor = new UnityEngine.Color(1f, 1f, 1f, 0.08f);
            panel.style.paddingTop = 8;
            var body = new VisualElement();
            Button open = SmallButton("Market listing...", null, false, 0);
            open.clicked += () =>
            {
                open.style.display = DisplayStyle.None;
                _ = LoadMarketAsync(record, body);
            };
            panel.Add(open);
            panel.Add(body);
            return panel;
        }

        private async Task LoadMarketAsync(AvatarRecord record, VisualElement body)
        {
            body.Clear();
            body.Add(Hint("Loading the Market listing..."));
            MarketAvatarListingResponse answer;
            try
            {
                answer = await MarketApiClient.GetAvatarListingAsync(record.id);
            }
            catch (Exception ex)
            {
                body.Clear();
                body.Add(Hint("Couldn't load the listing: " + ex.Message));
                return;
            }
            RenderMarket(record, body, answer);
        }

        private void RenderMarket(AvatarRecord record, VisualElement body, MarketAvatarListingResponse answer)
        {
            body.Clear();
            MarketListing listing = answer?.listing ?? new MarketListing();
            bool plus = answer != null && answer.plus;
            body.Add(Bold("Market"));
            if (!plus)
            {
                body.Add(Hint("Listing avatars on the Market needs ParelVR+. With it, list this avatar for free or for Credits."));
                if (!listing.listed) return;
            }
            body.Add(Hint(listing.listed
                ? $"On the Market · {MarketApiClient.PriceLabel(listing.price)} · {listing.sales:N0} {(listing.sales == 1 ? "owner" : "owners")}"
                : "Not on the Market."));

            VisualElement row = Row();
            row.style.marginTop = 6;
            var listed = new Toggle("Listed") { value = listing.listed };
            var price = new IntegerField("Price (Credits)") { value = listing.price };
            price.style.minWidth = 220;
            row.Add(listed);
            row.Add(price);
            row.Add(SmallButton("Save", () => _ = SaveMarketAsync(record, body, listed.value, price.value)));
            body.Add(row);
            body.Add(Hint("0 = free. A price needs the avatar set to Private: buyers get to wear it when they buy it."));
        }

        private async Task SaveMarketAsync(AvatarRecord record, VisualElement body, bool listed, int price)
        {
            if (price < 0 || price > MarketApiClient.MaxPrice)
            {
                EditorUtility.DisplayDialog("Market", $"A price is 0 to {MarketApiClient.MaxPrice:N0} Credits.", "OK");
                return;
            }
            try
            {
                await MarketApiClient.SetAvatarListingAsync(record.id, listed, price);
            }
            catch (ParelApiException ex)
            {
                EditorUtility.DisplayDialog("Market", ex.Message, "OK");
            }
            await LoadMarketAsync(record, body);
        }
    }
}
