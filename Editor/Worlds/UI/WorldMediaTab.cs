using System.IO;
using ParelVR.SDK.Worlds.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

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

        // A folder ending in "~" is skipped by Unity's importer, so the video is never decoded. Unity's Linux
        // editor has no H.264 decoder, and the publisher only sends the file's bytes.
        private const string TrailerFolder = WorldPageImages.Folder + "/Trailer~";

        public override string TabName => "Trailer & Gallery";
        public override int TabOrder => 15;

        protected override void Build(VisualElement root)
        {
            ParelWorldMedia media = Descriptor.media ??= new ParelWorldMedia();
            if (media.trailer != null) Change(() => { media.trailerFile = TrailerPath(media); media.trailer = null; });

            root.Add(Heading("Trailer"));
            root.Add(Note("Plays once when a player presses play on your world page, then the strip moves on to the pictures. MP4 (H.264) or WebM, up to 95 MB."));
            string path = TrailerPath(media);
            root.Add(new TextField("Video") { value = string.IsNullOrEmpty(path) ? "None" : Path.GetFileName(path), isReadOnly = true });
            VisualElement buttons = Row();
            buttons.style.justifyContent = Justify.FlexEnd;
            buttons.Add(Small("Choose file…", () =>
            {
                string picked = ChooseVideo();
                if (picked != null) Change(() => media.trailerFile = picked, true);
            }));
            if (!string.IsNullOrEmpty(path)) buttons.Add(Small("Clear", () => Change(() => media.trailerFile = string.Empty, true)));
            root.Add(buttons);
            string problem = TrailerProblem(path);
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

        /// <summary>The trailer's file, relative to the project folder (empty when there is none).</summary>
        public static string TrailerPath(ParelWorldMedia media)
        {
            if (media == null) return string.Empty;
            if (!string.IsNullOrEmpty(media.trailerFile)) return media.trailerFile;
            return media.trailer != null ? AssetDatabase.GetAssetPath(media.trailer) : string.Empty;
        }

        /// <summary>Why a trailer can't be sent (null when it can, or when there is none).</summary>
        public static string TrailerProblem(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension != ".mp4" && extension != ".webm") return "The trailer has to be an .mp4 or .webm file; this one is " + extension + ".";
            if (!File.Exists(path)) return "The trailer file is missing (" + path + "). Choose it again.";
            if (new FileInfo(path).Length > MaxTrailerBytes) return "The trailer is over 95 MB. Shorten it or export it smaller.";
            return null;
        }

        private static string ChooseVideo()
        {
            string source = EditorUtility.OpenFilePanel("Choose a trailer", string.Empty, "mp4,webm");
            if (string.IsNullOrEmpty(source)) return null;
            Directory.CreateDirectory(TrailerFolder);
            foreach (string old in Directory.GetFiles(TrailerFolder, "trailer.*")) File.Delete(old);
            string target = TrailerFolder + "/trailer" + Path.GetExtension(source).ToLowerInvariant();
            File.Copy(source, target, true);
            return target;
        }
    }
}
