using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParelVR.AvatarSDK
{
    /// <summary>
    /// Extra built-in parameters the wearer's client writes when switched on, how synced floats ease on other players'
    /// screens, and which parameters world scripts (Volt) and external apps (RSP) may read or set.
    /// </summary>
    [CreateAssetMenu(fileName = "Parameters & Apps", menuName = "ParelVR/Avatars/Advanced/Parameters & Apps", order = 24)]
    public sealed partial class ParelAvatarParameters : ParelAvatarSection
    {
        public enum Access
        {
            Every = 0,
            Listed = 1,
            None = 2,
        }

        [Tooltip("Synced floats that jump to each new value on other players' screens instead of easing (a float used as a selector). A name ending in * covers every name that starts with it.")]
        public List<string> snapParameters = new List<string>();
        [Tooltip("With Listed only: what world scripts may read. A name ending in * covers every name that starts with it.")]
        public List<string> worldReadable = new List<string>();
        [Tooltip("With Listed only: what world scripts may set on your avatar.")]
        public List<string> worldSettable = new List<string>();
        [Tooltip("With Listed only: what external apps may set.")]
        public List<string> appSettable = new List<string>();

        public override string Title => "Parameters & Apps";

        public override IReadOnlyList<ParelSettingSpec> Settings => All;

        public override string Summary => snapParameters.Count == 0 ? base.Summary : $"{base.Summary}, {snapParameters.Count} snapping";

        public float RemoteSmoothing => RemoteSmoothingSpec.Of(remoteSmoothing);
        public bool AppsMayResize => AppsResizeSpec.Of(appsResize);

        public bool Snaps(string name) => Listed(snapParameters, name);
        public bool WorldMayRead(string name) => Allows((Access)WorldsReadSpec.Of(worldsRead), worldReadable, name);
        public bool WorldMaySet(string name) => Allows((Access)WorldsSetSpec.Of(worldsSet), worldSettable, name);
        public bool AppMaySet(string name) => Allows((Access)AppsSetSpec.Of(appsSet), appSettable, name);

        /// <summary>Whether a name is on a list: exactly, or after a prefix that ends in *.</summary>
        public static bool Listed(IReadOnlyList<string> list, string name)
        {
            if (list == null || string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                string entry = list[i];
                if (string.IsNullOrEmpty(entry)) continue;
                bool prefix = entry[entry.Length - 1] == '*';
                if (prefix ? name.AsSpan().StartsWith(entry.AsSpan(0, entry.Length - 1), StringComparison.Ordinal) : entry == name) return true;
            }
            return false;
        }

        private static bool Allows(Access access, IReadOnlyList<string> list, string name) => access == Access.Every || access == Access.Listed && Listed(list, name);

        public override IEnumerable<string> Conflicts()
        {
            if ((Access)WorldsReadSpec.Of(worldsRead) == Access.Listed && worldReadable.Count == 0) yield return "World scripts may read only listed parameters, and none are listed.";
            if ((Access)WorldsSetSpec.Of(worldsSet) == Access.Listed && worldSettable.Count == 0) yield return "World scripts may set only listed parameters, and none are listed.";
            if ((Access)AppsSetSpec.Of(appsSet) == Access.Listed && appSettable.Count == 0) yield return "External apps may set only listed parameters, and none are listed.";
        }
    }
}
