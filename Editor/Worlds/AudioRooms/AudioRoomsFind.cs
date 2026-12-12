using System;
using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Finds a scene's rooms by simulation: shapes the air in fine detail, listens from many points to split it into
    /// zones, then lets sound loose in each zone to measure it. See docs/audio-rooms-ray-bake.md.
    /// </summary>
    internal sealed class AudioRoomsFind
    {
        private const float FinestLeaf = 1f / 16f, CoarsestLeaf = 0.5f;
        private const float Margin = 0.5f;
        private const int MaxAnchors = 1024;
        private const float ProbeSpacing = 1f;
        private const float OpenSkyShare = 0.15f;
        private const string Title = "Finding 3D Audio Rooms";

        internal Bounds Area;
        internal RoomSpace Space;
        internal RoomZoning Zoning;
        internal AudioRoomsMeasure Measured;
        internal string Warning = "";
        internal string Times = "";

        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

        internal static AudioRoomsFind Run(Scene scene, List<ParelRaycastAudio> owners, List<ParelAudioRoom> rooms)
        {
            ParelRaycastAudioEngine.ForgetMaterials();
            Bounds area = AudioRoomsArea.Of(scene, owners, rooms);
            var found = new AudioRoomsFind { Area = area };
            try
            {
                using AudioRoomsGeometry geometry = AudioRoomsGeometry.Copy(scene, AudioRoomsArea.Mask(owners), area);
                found.Steps(geometry, area, AudioRoomsArea.Seeds(scene, area, rooms), rooms);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return found;
        }

        private void Steps(AudioRoomsGeometry geometry, Bounds area, List<System.Numerics.Vector3> seeds, List<ParelAudioRoom> rooms)
        {
            var tracer = new AudioRoomsTracer(geometry);
            var queries = new AudioRoomsSpaceQueries(geometry);
            Progress("Shaping the air", 0.05f);
            Space = Shape(queries, area, seeds);
            Progress("Listening from every part of it", 0.3f);
            int[] anchors = Space.ChooseAnchors(Math.Min(MaxAnchors, Space.Probes.Length));
            float[,] heard = AudioRoomsProfilePass.Run(tracer, Space, anchors, ProbeSpacing);
            Progress("Splitting it into rooms", 0.6f);
            Zoning = RoomZoning.Build(Space, heard, anchors, Forced(rooms), new RoomZoningSettings(), queries.OpenSky(Space.Probes, OpenSkyShare));
            Progress("Measuring each room", 0.75f);
            Measured = AudioRoomsMeasure.From(Zoning, AudioRoomsCouplingPass.Run(tracer, Space, Zoning));
            Progress("Done", 1f);
            if (Space.Tree.MinLeaf > FinestLeaf) Warning = " The area is too big for full detail, so thin walls and small gaps may be missed: make the 3D Audio areas smaller.";
        }

        private static RoomSpace Shape(AudioRoomsSpaceQueries queries, Bounds area, List<System.Numerics.Vector3> seeds)
        {
            Vector3 origin = area.min - Vector3.one * Margin;
            float extent = Mathf.Max(area.size.x, Mathf.Max(area.size.y, area.size.z)) + 2f * Margin;
            for (float leaf = FinestLeaf; ; leaf *= 2f)
            {
                var input = new RoomSpaceInput
                {
                    Origin = origin.ToNumerics(),
                    MinLeaf = leaf,
                    Depth = Mathf.Max(1, Mathf.CeilToInt(Mathf.Log(extent / leaf, 2f))),
                    Overlaps = queries.Overlaps,
                    Contained = queries.Contained,
                    NeedsDetail = queries.NeedsDetail,
                    Inside = queries.Inside,
                    Walkable = queries.Walkable,
                    Seeds = seeds,
                    Area = new RoomBox(area.min.ToNumerics(), area.max.ToNumerics()),
                    ProbeSpacing = ProbeSpacing
                };
                try
                {
                    return RoomSpace.Build(input);
                }
                catch (RoomBudgetException) when (leaf < CoarsestLeaf)
                {
                }
            }
        }

        private static List<ForcedRoom> Forced(List<ParelAudioRoom> rooms)
        {
            var forced = new List<ForcedRoom>();
            foreach (ParelAudioRoom r in rooms)
            {
                Bounds b = r.WorldBounds;
                forced.Add(new ForcedRoom { Box = new RoomBox { Min = b.min.ToNumerics(), Max = b.max.ToNumerics() }, Outdoors = r.outdoors });
            }

            return forced;
        }

        private void Progress(string step, float done)
        {
            Times += $"{_clock.Elapsed.TotalSeconds:0.0} s {step.ToLowerInvariant()}; ";
            EditorUtility.DisplayProgressBar(Title, step, done);
        }
    }
}
