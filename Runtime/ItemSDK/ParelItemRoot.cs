namespace ParelVR.ItemSDK
{
    /// <summary>The root of a Market item in a creator's scene: a prop or a cosmetic. It remembers which Market item it publishes to.</summary>
    public interface IParelItemRoot
    {
        /// <summary>The Market item this publishes to ("itm_..."); empty until the first publish.</summary>
        string ItemId { get; set; }

        /// <summary>The server's kind: "prop" or "cosmetic".</summary>
        string Kind { get; }

        /// <summary>The cosmetic slot ("portal-frame"); empty for props.</summary>
        string Slot { get; }
    }
}
