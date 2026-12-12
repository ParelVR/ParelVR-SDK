using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Draws the 3D Audio Rooms debugger in the Scene view: room shapes and bounds, openings, walls, live sounds.</summary>
    [InitializeOnLoad]
    internal static class AudioRoomsDebugView
    {
        private static Mesh _shape;
        private static Material _material;
        private static ParelAudioRoomsData _shapeOf;
        private static int _shapeZone = -2, _shapeStamp = -1;
        private static AudioRoomsColourBy _shapeColours;

        static AudioRoomsDebugView()
        {
            SceneView.duringSceneGui += Draw;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
        }

        private static void Dispose()
        {
            if (_shape != null) Object.DestroyImmediate(_shape);
            if (_material != null) Object.DestroyImmediate(_material);
        }

        internal static void Invalidate() => _shapeStamp = -1;

        private static void Draw(SceneView view)
        {
            if (!AudioRoomsDebugSettings.Visible || Event.current.type != EventType.Repaint) return;
            ParelAudioRoomsData data = AudioRoomsDebugSettings.Current();
            if (data == null) return;
            ParelAudioRoomsBake bake = AudioRoomsDebugSettings.CurrentBake;
            AudioRoomsColourBy by = AudioRoomsDebugSettings.ColourBy;
            int pick = AudioRoomsDebugSettings.Selected;
            if (AudioRoomsDebugSettings.ShowShapes) DrawShape(data, by, pick);
            for (int i = 0; i < data.zones.Length; i++)
                if (AudioRoomsDebugSettings.ShowBounds && (pick < 0 || pick == i)) DrawZone(i, data.zones[i], by, i == ListenerZone(data));
            if (AudioRoomsDebugSettings.ShowOpenings)
                foreach (ParelAudioRoomsData.Opening o in data.openings) DrawOpening(o, bake, by);
            if (AudioRoomsDebugSettings.ShowWalls)
                foreach (ParelAudioRoomsData.Wall w in data.walls) DrawWall(data, w, by);
            if (AudioRoomsDebugSettings.ShowProbes) DrawProbes(data, by, pick);
            if (AudioRoomsDebugSettings.ShowSounds && EditorApplication.isPlaying) AudioRoomsDebugSounds.Draw(data);
        }

        private static int ListenerZone(ParelAudioRoomsData data)
        {
            ParelAudioRoomsHearing rooms = ParelRaycastAudioEngine.Rooms;
            return EditorApplication.isPlaying && rooms != null && rooms.Data == data ? rooms.ListenerZone : -1;
        }

        private static void DrawShape(ParelAudioRoomsData data, AudioRoomsColourBy by, int pick)
        {
            int stamp = data.Version;
            if (_shape == null || _shapeOf != data || _shapeZone != pick || _shapeColours != by || _shapeStamp != stamp)
            {
                if (_shape != null) Object.DestroyImmediate(_shape);
                _shape = AudioRoomsShape.Build(data, pick, z => Faded(AudioRoomsDebugColours.ZoneColour(by, data.zones[z]), 0.22f));
                _shapeOf = data;
                _shapeZone = pick;
                _shapeColours = by;
                _shapeStamp = stamp;
            }

            if (_material == null) _material = MakeMaterial();
            _material.SetPass(0);
            Graphics.DrawMeshNow(_shape, Matrix4x4.identity);
        }

        private static Material MakeMaterial()
        {
            var m = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            m.SetInt("_ZWrite", 0);
            return m;
        }

        private static Color Faded(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        private static void DrawZone(int i, ParelAudioRoomsData.Zone z, AudioRoomsColourBy by, bool listener)
        {
            Color c = AudioRoomsDebugColours.ZoneColour(by, z);
            float pulse = listener ? 0.6f + 0.4f * Mathf.Sin((float)EditorApplication.timeSinceStartup * 4f) : 0.8f;
            Handles.color = Faded(c, pulse);
            Handles.DrawWireCube(z.bounds.center, z.bounds.size);
            Handles.Label(z.center, ZoneLabel(i, z), EditorStyles.whiteMiniLabel);
            if (listener) SceneView.RepaintAll();
        }

        internal static string ZoneLabel(int i, ParelAudioRoomsData.Zone z) => z.outdoors
            ? $"Room {i}  outdoors"
            : $"Room {i}  {z.volume:0} m3  echo {z.decaySeconds.mid:0.0} s  soaks {z.absorptionArea.mid / Mathf.Max(z.surface, 0.01f):0.00}";

        private static void DrawOpening(ParelAudioRoomsData.Opening o, ParelAudioRoomsBake bake, AudioRoomsColourBy by)
        {
            float open = ParelAudioRoomsEnergy.Open(bake, o);
            Handles.color = AudioRoomsDebugColours.OpeningColour(by, o, open);
            DrawRect(o, 1f);
            DrawRect(o, Mathf.Max(0.05f, open));
            Handles.DrawLine(o.center - o.normal * 0.3f, o.center + o.normal * 0.3f);
            string what = o.door >= 0 ? $"door {open * 100f:0}% open" : "opening";
            Handles.Label(o.center + o.up * (o.halfHeight + 0.1f), $"{what}  {o.area:0.0} m2  passes {ParelAudioRoomsEnergy.Passing(bake, o, 1):0.00} m2", EditorStyles.whiteMiniLabel);
        }

        private static void DrawRect(ParelAudioRoomsData.Opening o, float scale)
        {
            Vector3 x = o.right * (o.halfWidth * scale), y = o.up * (o.halfHeight * scale);
            Handles.DrawAAPolyLine(2f, o.center - x - y, o.center + x - y, o.center + x + y, o.center - x + y, o.center - x - y);
        }

        private static void DrawProbes(ParelAudioRoomsData data, AudioRoomsColourBy by, int pick)
        {
            foreach (ParelAudioRoomsData.Probe p in data.probes)
            {
                if (p.zone < 0 || p.zone >= data.zones.Length || (pick >= 0 && p.zone != pick)) continue;
                Handles.color = AudioRoomsDebugColours.ZoneColour(by, data.zones[p.zone]);
                Handles.DotHandleCap(0, p.position, Quaternion.identity, HandleUtility.GetHandleSize(p.position) * 0.02f, EventType.Repaint);
            }
        }

        private static void DrawWall(ParelAudioRoomsData data, ParelAudioRoomsData.Wall w, AudioRoomsColourBy by)
        {
            Handles.color = AudioRoomsDebugColours.WallColour(by, w);
            Handles.DrawDottedLine(data.zones[w.a].center, w.center, 4f);
            Handles.DrawDottedLine(w.center, data.zones[w.b].center, 4f);
            Handles.Label(w.center, $"wall {w.area:0} m2  {AudioRoomsDebugColours.LossDb(w.transmission.mid):0} dB", EditorStyles.whiteMiniLabel);
        }
    }
}
