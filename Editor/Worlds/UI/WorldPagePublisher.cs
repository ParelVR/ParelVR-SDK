using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Worlds.Components;
using ParelVR.SDK.Worlds.Validation;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.UI
{
    /// <summary>
    /// Sends a world's credits, shop theme and monetization along with a publish. Credit links are
    /// checked again here, so a link that was typed but never checked cannot slip through.
    /// </summary>
    public static class WorldPagePublisher
    {
        [Serializable] private class PersonDto { public string username; public string displayName; public string url; public string platform; }
        [Serializable] private class RoleDto { public string title; public List<PersonDto> people = new List<PersonDto>(); }
        [Serializable] private class ThemeDto { public string highlight, background, headerText, subText, text, card; public bool hasBackgroundImage; }
        [Serializable] private class ItemDto { public string id, name, description, price; public bool hasImage; }
        [Serializable] private class TierDto { public string id, name, description, pricePerMonth; public bool hasImage; public List<string> perks = new List<string>(); }
        [Serializable] private class ProductDto { public string id, name, description, price; public bool consumable, hasImage; }
        [Serializable] private class MediaDto { public int images; public bool hasTrailer; }

        [Serializable]
        private class StoreDto
        {
            public string currency;
            public bool enabled;
            public string name, tagline;
            public List<ItemDto> items = new List<ItemDto>();
            public List<TierDto> tiers = new List<TierDto>();
            public List<ProductDto> products = new List<ProductDto>();
        }

        private static readonly Regex UnknownAccount = new Regex("no ParelVR account named \"([^\"]+)\"", RegexOptions.IgnoreCase);

        private static string Username(ParelWorldCreditPerson person) => (person.username ?? string.Empty).Trim().TrimStart('@');

        /// <summary>
        /// The server turned the whole page down (credits, shop theme and store) over one credited username that is no
        /// ParelVR account (a creator, 11-21: There is no ParelVR account named "twix_official"). That name is now left
        /// out and the page sent again, so the rest of it is saved, with a warning naming who was left out.
        /// </summary>
        private static async Task SavePageAsync(ParelWorldDescriptor descriptor, string worldId, CancellationToken ct)
        {
            var missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    await WorldApiClient.SaveWorldPageAsync(worldId, BuildJson(descriptor, missing), ct);
                    break;
                }
                catch (Exception e) when (attempt < 5 && !(e is OperationCanceledException) && UnknownAccount.Match(e.Message ?? string.Empty) is Match m && m.Success && missing.Add(m.Groups[1].Value.Trim().TrimStart('@')))
                {
                }
            }

            foreach (string name in missing)
                Debug.LogWarning("[ParelVR SDK] Credits: \"" + name + "\" is not a ParelVR account, so it was left out of the world page (the rest of the page was saved). " +
                                 "In the world's Credits, search for the person and pick them from the list: their username can differ from the name they show.");
        }

        [Serializable]
        private class PageDto
        {
            public List<RoleDto> credits = new List<RoleDto>();
            public ThemeDto theme;
            public StoreDto store;
            public MediaDto media;
        }

        /// <summary>Throws with a readable reason when something in the page cannot be published.</summary>
        public static string BuildJson(ParelWorldDescriptor descriptor) => BuildJson(descriptor, null);

        /// <summary><paramref name="leaveOut"/>: credited usernames the server said are not ParelVR accounts.</summary>
        private static string BuildJson(ParelWorldDescriptor descriptor, ICollection<string> leaveOut)
        {
            var page = new PageDto();

            foreach (ParelWorldCreditRole role in descriptor.credits)
            {
                var dto = new RoleDto { title = (role.title ?? string.Empty).Trim() };
                foreach (ParelWorldCreditPerson person in role.people)
                {
                    if (person.kind == ParelCreditKind.ParelVRAccount)
                    {
                        string username = Username(person);
                        if (username.Length == 0 || (leaveOut != null && leaveOut.Contains(username))) continue;
                        dto.people.Add(new PersonDto { username = username });
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(person.url)) continue;
                    ParelCreditLinkValidator.Result link = ParelCreditLinkValidator.Check(person.url);
                    if (!link.ok)
                        throw new Exception("Credit link for \"" + Name(person) + "\" was not accepted: " + link.message);
                    dto.people.Add(new PersonDto { displayName = Name(person), url = link.url, platform = link.platform });
                }

                if (dto.people.Count == 0) continue;
                if (dto.title.Length == 0) throw new Exception("A credit role needs a title (for example \"Developer of UI\").");
                page.credits.Add(dto);
            }

            ParelWorldShopTheme theme = descriptor.shopTheme;
            page.theme = new ThemeDto
            {
                highlight = Hex(theme.highlight),
                background = Hex(theme.background),
                headerText = Hex(theme.headerText),
                subText = Hex(theme.subText),
                text = Hex(theme.text),
                card = Hex(theme.card),
                hasBackgroundImage = theme.backgroundImage != null,
            };

            ParelWorldMonetization money = descriptor.monetization;
            var store = new StoreDto { currency = money.currency, enabled = money.storeEnabled, name = money.storeName, tagline = money.storeTagline };
            var ids = new HashSet<string>();
            if (money.storeEnabled)
            {
                foreach (ParelWorldStoreProduct item in money.products)
                {
                    RequireId(ids, item.id, item.name);
                    store.items.Add(new ItemDto { id = item.id, name = item.name, description = item.description, price = Money(item.price), hasImage = item.image != null });
                }
            }

            foreach (ParelWorldSubscriptionTier tier in money.tiers)
            {
                RequireId(ids, tier.id, tier.name);
                var dto = new TierDto { id = tier.id, name = tier.name, description = tier.description, pricePerMonth = Money(tier.pricePerMonth), hasImage = tier.image != null };
                foreach (string perk in (tier.perks ?? string.Empty).Split('\n'))
                {
                    if (!string.IsNullOrWhiteSpace(perk)) dto.perks.Add(perk.Trim());
                }

                store.tiers.Add(dto);
            }

            foreach (ParelWorldInGameProduct product in money.inGameProducts)
            {
                RequireId(ids, product.id, product.name);
                store.products.Add(new ProductDto { id = product.id, name = product.name, description = product.description, price = Money(product.price), consumable = product.consumable, hasImage = product.image != null });
            }

            page.store = store;
            ParelWorldMedia media = descriptor.media ?? new ParelWorldMedia();
            string trailer = WorldMediaTab.TrailerPath(media);
            page.media = new MediaDto { images = Pictures(media).Count, hasTrailer = trailer.Length > 0 && WorldMediaTab.TrailerProblem(trailer) == null };
            return JsonUtility.ToJson(page);
        }

        public static async Task PublishAsync(ParelWorldDescriptor descriptor, string worldId, CancellationToken ct)
        {
            await SavePageAsync(descriptor, worldId, ct);

            await UploadMedia(descriptor.media, worldId, ct);
            await UploadImage(worldId, "shop-background", descriptor.shopTheme.backgroundImage, ct);
            if (descriptor.monetization.storeEnabled)
            {
                foreach (ParelWorldStoreProduct item in descriptor.monetization.products)
                {
                    await UploadImage(worldId, "store/items/" + item.id + "/image", item.image, ct);
                }
            }

            // Tier and in-game product pictures use the same picture route, by id. A server that does not take
            // them yet only costs the picture, never the publish.
            foreach (ParelWorldSubscriptionTier tier in descriptor.monetization.tiers)
                await UploadOptionalImage(worldId, tier.id, tier.image, ct);
            foreach (ParelWorldInGameProduct product in descriptor.monetization.inGameProducts)
                await UploadOptionalImage(worldId, product.id, product.image, ct);
        }

        /// <summary>The gallery pictures that can be sent, in order (the server numbers them 0, 1, 2...).</summary>
        private static List<Texture2D> Pictures(ParelWorldMedia media)
        {
            var list = new List<Texture2D>();
            foreach (Texture2D picture in media.pictures)
            {
                if (picture == null || list.Count >= WorldMediaTab.MaxPictures) continue;
                string extension = Path.GetExtension(AssetDatabase.GetAssetPath(picture)).ToLowerInvariant();
                if (extension == ".png" || extension == ".jpg" || extension == ".jpeg") list.Add(picture);
            }
            return list;
        }

        /// <summary>A failed trailer or picture costs only that file, never the publish.</summary>
        private static async Task UploadMedia(ParelWorldMedia media, string worldId, CancellationToken ct)
        {
            if (media == null) return;
            List<Texture2D> pictures = Pictures(media);
            for (int i = 0; i < pictures.Count; i++)
                await UploadOptionalImage(worldId, "media/images/" + i, pictures[i], ct, "Gallery picture " + (i + 1));

            string path = WorldMediaTab.TrailerPath(media);
            if (path.Length == 0 || WorldMediaTab.TrailerProblem(path) != null) return;
            string type = path.EndsWith(".webm", StringComparison.OrdinalIgnoreCase) ? "video/webm" : "video/mp4";
            try { await WorldApiClient.UploadWorldPageImageAsync(worldId, "media/trailer", File.ReadAllBytes(path), type, ct); }
            catch (OperationCanceledException) { throw; }
            catch (Exception e) { Debug.LogWarning("[ParelVR SDK] The trailer was not uploaded: " + e.Message); }
        }

        private static Task UploadOptionalImage(string worldId, string id, Texture2D image, CancellationToken ct)
        {
            return UploadOptionalImage(worldId, "store/items/" + id + "/image", image, ct, "The picture for \"" + id + "\"");
        }

        private static async Task UploadOptionalImage(string worldId, string slot, Texture2D image, CancellationToken ct, string what)
        {
            try { await UploadImage(worldId, slot, image, ct); }
            catch (OperationCanceledException) { throw; }
            catch (Exception e) { Debug.LogWarning("[ParelVR SDK] " + what + " was not uploaded: " + e.Message); }
        }

        /// <summary>Sends the picture's own file (PNG or JPG). Other formats are skipped with a note in the console.</summary>
        private static async Task UploadImage(string worldId, string slot, Texture2D image, CancellationToken ct)
        {
            if (image == null) return;

            string path = AssetDatabase.GetAssetPath(image);
            string extension = Path.GetExtension(path).ToLowerInvariant();
            string type = extension == ".png" ? "image/png" : extension == ".jpg" || extension == ".jpeg" ? "image/jpeg" : null;
            if (type == null || !File.Exists(path))
            {
                Debug.LogWarning("[ParelVR SDK] " + image.name + " was not uploaded: store pictures have to be PNG or JPG files.");
                return;
            }

            await WorldApiClient.UploadWorldPageImageAsync(worldId, slot, File.ReadAllBytes(path), type, ct);
        }

        private static void RequireId(HashSet<string> ids, string id, string name)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new Exception("\"" + name + "\" in Monetization has no id.");
            if (!ids.Add(id)) throw new Exception("Two things in Monetization share the id \"" + id + "\". Ids have to be different.");
        }

        private static string Name(ParelWorldCreditPerson person)
        {
            return string.IsNullOrWhiteSpace(person.displayName) ? person.url : person.displayName.Trim();
        }

        private static string Money(float amount)
        {
            return Mathf.Max(0f, amount).ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Hex(Color color)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }
    }
}
