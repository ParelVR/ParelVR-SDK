namespace ParelVR.SDK.Core.Settings
{
    /// <summary>
    /// The kind of content this Unity project is being developed for. Drives which ParelVR SDK
    /// systems (tabs, editor hooks) are active -- see ParelModeManager.
    /// </summary>
    public enum ParelProjectType
    {
        World,
        Avatar,
        /// <summary>Market items that are neither: props and cosmetics (which one: <see cref="ParelOtherKind"/>).</summary>
        Other
    }

    /// <summary>What an Others project makes: user props (held items a player brings into any world, like the camera)
    /// or cosmetics (worn looks, such as the ring round a player's portals).</summary>
    public enum ParelOtherKind
    {
        Props,
        Cosmetics
    }
}
