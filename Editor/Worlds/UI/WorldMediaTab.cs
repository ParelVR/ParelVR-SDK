using System.IO;
using ParelVR.SDK.Worlds.Components;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace ParelVR.SDK.Worlds.UI
{
    /// <summary>
    /// The world page's trailer and gallery. Players see them in the menu as the strip under the world's big
    /// picture: the trailer first with a play button, then the pictures. Sent with every publish.
    /// </summary>
    public class WorldMediaTab : WorldPageTabBase
    {
        public const int MaxPictures = 8;
        public const long MaxTrailerBytes = 95L * 1024 * 1024;

        public override string TabName => "Trailer & Gallery";
        public override int TabOrder => 15;

        protected override void Build(VisualElement root)
        {
            ParelWorldMedia media = Descriptor.media ??= new ParelWorldMedia();

            root.Add(Heading("Trailer"));
            root.Add(Note("Plays once when a player presses play on your world page, then the strip moves on to the pictures. MP4 (H.264) or WebM, up to 95 MB."));
            var trailer = new ObjectField("Video") { objectType = typeof(VideoClip), allowSceneObjects = false, value = media.trailer };
            trailer.RegisterValueChangedCallback(evt => Change(() => media.trailer = evt.newValue as VideoClip, true));
            root.Add(trailer);
            VisualElement buttons = Row();
            buttons.style.justifyContent = Justify.FlexEnd;
            buttons.Add(Small("Choose file…", () =>
            {
                VideoClip picked = ChooseVideo();
                if (picked != null) Change(() => media.trailer = picked, true);
            }));
            if (media.trailer != null) buttons.Add(Small("Clear", () => Change(() => media.trailer = null, true)));
            root.Add(buttons);
            string problem = TrailerProblem(media.trailer);
            if (problem != null) root.Add(new HelpBox(problem, HelpBoxMessageType.Warning));

            root.Add(Heading("Gallery"));
            root.Add(Note("Up to " + MaxPictures + " pictures of your world, shown after the trailer. Wide (16:9) pictures look best."));
            for (int i = 0; i < media.pictures.Count; i++)
            {
                int index = i;
                VisualElement card = Card();
                card.Add(Picture("Picture " + (index + 1), media.pictures[index], t => media.pictures[index] = t, "gallery-" + (index + 1)));
                VisualElement remove = Row();
                remove.style.justifyContent = Justify.FlexEnd;
                remove.Add(Small("Remove", () => Change(() => media.pictures.RemoveAt(index), true)));
                card.Add(remove);
                root.Add(card);
            }
            if (media.pictures.Count < MaxPictures)
                root.Add(new Button(() => Change(() => media.pictures.Add(null), true)) { text = "Add picture" });
        }

        /// <summary>Why a trailer can't be sent (null when it can).</summary>
        public static string TrailerProblem(VideoClip clip)
        {
            if (clip == null) return null;
            string path = AssetDatabase.GetAssetPath(clip);
            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension != ".mp4" && extension != ".webm") return "The trailer has to be an .mp4 or .webm file; this one is " + extension + ".";
            if (File.Exists(path) && new FileInfo(path).Length > MaxTrailerBytes) return "The trailer is over 95 MB. Shorten it or export it smaller.";
            return null;
        }

        private static VideoClip ChooseVideo()
        {
            string source = EditorUtility.OpenFilePanel("Choose a trailer", string.Empty, "mp4,webm");
            if (string.IsNullOrEmpty(source)) return null;
            Directory.CreateDirectory(WorldPageImages.Folder);
            string target = WorldPageImages.Folder + "/trailer" + Path.GetExtension(source).ToLowerInvariant();
            File.Copy(source, target, true);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<VideoClip>(target);
        }
    }
}
