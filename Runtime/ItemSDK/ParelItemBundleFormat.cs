namespace ParelVR.ItemSDK
{
    /// <summary>
    /// What the SDK writes and the game expects inside a Market item bundle (a prop or a cosmetic). A bundle holds
    /// exactly one prefab whose root carries the item's descriptor (<see cref="ParelPropDescriptor"/> or
    /// <see cref="ParelPortalFrame"/>); everything it references rides along.
    /// </summary>
    public static class ParelItemBundleFormat
    {
        public const string FormatVersion = "1.0.0";

        /// <summary>Asset path of the item prefab inside the bundle (lower-case, as Unity stores it).</summary>
        public const string PrefabAssetName = "assets/parelvr_item_build/item.prefab";

        /// <summary>Server kinds (market items): "prop" or "cosmetic".</summary>
        public const string PropKind = "prop", CosmeticKind = "cosmetic";
    }

    /// <summary>The cosmetic slots the game can wear. The server refuses a slot it does not list.</summary>
    public static class ParelCosmeticSlots
    {
        /// <summary>The ring round every portal the wearer drops (<see cref="ParelPortalFrame"/>).</summary>
        public const string PortalFrame = "portal-frame";
    }
}
