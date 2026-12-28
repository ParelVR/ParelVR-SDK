using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using ParelVR.SDK.Core.Settings;

namespace ParelVR.SDK.Build.Quest
{
    /// <summary>
    /// How a world's or avatar's Meta / Standalone VR version is made, per project. Converted: ParelVR's servers make it
    /// from the PC build after each publish and nothing is built here. Upload: the SDK builds it and uploads it, and
    /// headsets load it first, with the server's conversion as the fallback. An upload is made one of two ways.
    /// Automatic: the SDK builds it on this PC in the background (headset-ready shaders, textures and settings) while
    /// the project stays on Windows. Manual: the creator switches the project to Android and publishes from there; the
    /// SDK builds exactly what the Android project has (no changes made), and the PC version is published from Windows.
    /// </summary>
    public static class ParelQuestBuildMode
    {
        private static string ProjectKey => ParelQuestLocalBuild.ProjectRoot.Replace('\\', '/').ToLowerInvariant();
        private static string ManualKey => "ParelVR.SDK.QuestBuildManual:" + ProjectKey;
        private static string ConvertedKey => "ParelVR.SDK.QuestConverted:" + ProjectKey;
        private static string ChosenAtKey => "ParelVR.SDK.QuestSourceChosenAt:" + ProjectKey;

        /// <summary>Converted: nothing is built here for headsets; the server's conversion is what they load first.</summary>
        public static bool Converted
        {
            get => EditorPrefs.GetBool(ConvertedKey, false);
            private set => EditorPrefs.SetBool(ConvertedKey, value);
        }

        /// <summary>What the server is told (questsource.js): which headset build players load first.</summary>
        public static string SourceName => Converted ? "converted" : "upload";

        /// <summary>When the creator last picked Upload or Converted in this project on this PC (UTC); MinValue if never.</summary>
        public static DateTime SourceChosenAt =>
            long.TryParse(EditorPrefs.GetString(ChosenAtKey, string.Empty), out long ticks) ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.MinValue;

        /// <summary>Converted with Meta / Standalone VR on: the server makes the headset version from the PC one, so that goes up too.</summary>
        public static bool NeedsPc(bool standalone) => Converted && standalone;

        // PC / PCVR toggles HoldPc turned on itself: letting go turns them off again, back to the creator's own choice.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Toggle, object> TurnedOnByHold =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Toggle, object>();

        /// <summary>
        /// Sets the platform toggles from a record or a reset: what they show is then the record's choice, which letting go
        /// of <see cref="HoldPc"/> must not undo.
        /// </summary>
        public static void ShowPlatforms(Toggle pc, Toggle standalone, bool pcOn, bool standaloneOn)
        {
            if (pc != null)
            {
                TurnedOnByHold.Remove(pc);
                pc.SetValueWithoutNotify(pcOn);
            }
            standalone?.SetValueWithoutNotify(standaloneOn);
        }

        /// <summary>While <see cref="NeedsPc"/>, the PC / PCVR toggle shows on and can't be turned off; the Converted status line says why.</summary>
        public static void HoldPc(Toggle pc, bool standalone)
        {
            if (pc == null) return;
            bool held = NeedsPc(standalone);
            if (held && !pc.value)
            {
                pc.SetValueWithoutNotify(true);
                // Something else may have turned it off again while it was held.
                if (!TurnedOnByHold.TryGetValue(pc, out _)) TurnedOnByHold.Add(pc, null);
            }
            else if (!held && TurnedOnByHold.Remove(pc))
                pc.SetValueWithoutNotify(false);
            pc.SetEnabled(!held);
        }

        /// <summary>The line in the publish dialog with Converted and Meta / Standalone VR on.</summary>
        public const string ConvertedPublishNote = "Headset players get a version made from this upload once it's ready.";

        private static bool ManualSetting
        {
            get => EditorPrefs.GetBool(ManualKey, false);
            set => EditorPrefs.SetBool(ManualKey, value);
        }

        /// <summary>Manual uploads: the creator builds the headset version from an Android project. Never with <see cref="Converted"/>.</summary>
        public static bool Manual => !Converted && ManualSetting;

        public static bool EditorOnAndroid => EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;

        /// <summary>Manual, with the project switched to Android: this editor builds and uploads the Meta / Standalone VR version itself.</summary>
        public static bool BuildsHere => Manual && EditorOnAndroid;

        /// <summary>Automatic: the background build makes the Meta / Standalone VR version.</summary>
        public static bool Background => !Converted && !Manual;

        /// <summary>What the Platforms section says above its toggles, on the world and the avatar Builder alike.</summary>
        public const string PlatformsHint =
            "Converted: headset players get a version made from your PC upload, with nothing extra to build. " +
            "Upload: they get the version you build, and the converted one if yours can't load. Uploads are Automatic or Manual. " +
            "Automatic: you build on PC and the Meta / Standalone VR version is built on this PC too, in the background (shaders, textures and performance settings made headset-ready); this project stays on Windows. " +
            "Manual: switch the project to Android yourself and publish from there.";

        private static readonly List<string> SourceChoices = new List<string>
        {
            "Upload: headset players get the version you build",
            "Converted: headset players get a version made from your PC upload",
        };

        /// <summary>The line under the platform toggles with Converted on and Meta / Standalone VR picked, or null.</summary>
        public static string ConvertedStatus(bool standalone) =>
            Converted && standalone ? "Converted: headset players get a version made from your PC upload after each publish, so PC / PCVR is on too. Nothing extra to build." : null;

        private static readonly List<string> ModeChoices = new List<string>
        {
            "Automatic: built on this PC in the background (recommended)",
            "Manual: switch the project to Android and publish from there",
        };

        /// <summary>The line under the platform toggles in Manual mode, or null in Automatic.</summary>
        public static string ManualStatus(string kind, bool pc, bool standalone)
        {
            if (!Manual) return null;
            if (EditorOnAndroid)
                return standalone
                    ? $"Manual: this project is on Android, so publishing builds and uploads the Meta / Standalone VR version only, exactly as this project has it (the SDK changes nothing). " +
                      (pc ? $"The PC / PCVR version keeps its last upload: switch back to PC to update it." : string.Empty)
                    : $"Manual: this project is on Android. Turn on {ParelPlatformTargets.StandaloneLabel} to publish its version, or switch to PC for the PC / PCVR version.";
            return standalone
                ? $"Manual: publishing uploads the PC / PCVR version only. For Meta / Standalone VR, switch the project to Android and publish this {kind} again."
                : null;
        }

        /// <summary>The note after a Manual publish from PC with Meta / Standalone VR on.</summary>
        public static string ManualPcNote(string kind) =>
            $"Manual Meta / Standalone VR builds are on: switch the project to Android (Platforms > Switch Project to Android) and publish this {kind} again to upload its headset version.";

        /// <summary>
        /// The Automatic / Manual choice, the background build's CPU limit (Automatic) and the switch button (Manual),
        /// for under the platform toggles. <paramref name="changed"/> runs when any of them changes.
        /// </summary>
        public static VisualElement CreateOptions(Action changed)
        {
            var root = new VisualElement();
            root.style.marginTop = 2;
            root.style.marginBottom = 2;

            var source = new DropdownField("Meta / Standalone VR version", SourceChoices, Converted ? 1 : 0);
            source.tooltip = "Upload: headset players get the version you build. If it can't load, they get the converted one.\n" +
                             "Converted: headset players get a version made from your PC upload. Nothing extra to build.";
            var mode = new DropdownField("Meta / Standalone VR build", ModeChoices, ManualSetting ? 1 : 0);
            mode.tooltip = "Automatic: the SDK builds the headset version on this PC in the background and makes it headset-ready (shaders, textures, settings); the project stays on Windows.\n" +
                           "Manual: you switch the project to Android yourself and publish from there. What the Android project has is built and uploaded as it is.";
            var speed = new DropdownField("Background build CPU", new List<string>(ParelQuestMachine.SpeedLabels), (int)ParelQuestMachine.Speed);
            speed.tooltip = "How much of this PC's CPU the background build may use. It takes less whenever the rest of the PC is busy, and is held at Light on battery.";
            var switchButton = new Button();
            switchButton.style.alignSelf = Align.FlexStart;
            switchButton.style.marginTop = 2;

            void Refresh()
            {
                bool manual = Manual;
                mode.style.display = Converted ? DisplayStyle.None : DisplayStyle.Flex;
                speed.style.display = Background ? DisplayStyle.Flex : DisplayStyle.None;
                switchButton.style.display = manual ? DisplayStyle.Flex : DisplayStyle.None;
                switchButton.text = EditorOnAndroid ? "Switch Project to PC" : "Switch Project to Android";
            }

            source.RegisterValueChangedCallback(e =>
            {
                Converted = SourceChoices.IndexOf(e.newValue) == 1;
                EditorPrefs.SetString(ChosenAtKey, DateTime.UtcNow.Ticks.ToString());
                Refresh();
                changed?.Invoke();
            });
            mode.RegisterValueChangedCallback(e =>
            {
                ManualSetting = ModeChoices.IndexOf(e.newValue) == 1;
                Refresh();
                changed?.Invoke();
            });
            speed.RegisterValueChangedCallback(e =>
            {
                int index = Array.IndexOf(ParelQuestMachine.SpeedLabels, e.newValue);
                if (index >= 0) ParelQuestMachine.Speed = (ParelQuestBuildSpeed)index;
                changed?.Invoke();
            });
            switchButton.clicked += () => SwitchProject(EditorOnAndroid ? BuildTarget.StandaloneWindows64 : BuildTarget.Android);
            // The button's label follows a switch made anywhere (Build Profiles too).
            switchButton.schedule.Execute(Refresh).Every(1000);

            root.Add(source);
            root.Add(mode);
            root.Add(speed);
            root.Add(switchButton);
            Refresh();
            return root;
        }

        /// <summary>Asks, then switches the project's platform (Unity reimports its assets for it).</summary>
        public static void SwitchProject(BuildTarget target)
        {
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            string name = target == BuildTarget.Android ? "Android (Meta / Standalone VR)" : "Windows (PC / PCVR)";
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
            {
                EditorUtility.DisplayDialog("Switch Platform", target == BuildTarget.Android
                    ? ParelQuestLocalBuild.AndroidSupportMissingMessage
                    : "This Unity Editor has no Windows build support. Add it in Unity Hub > Installs > this version > Add Modules.", "OK");
                return;
            }
            if (EditorUtility.DisplayDialog("Switch Platform",
                    $"Switch this project to {name}? Unity reimports the project's assets for it, which can take a while the first time.", "Switch", "Cancel"))
                EditorUserBuildSettings.SwitchActiveBuildTargetAsync(group, target);
        }
    }
}
