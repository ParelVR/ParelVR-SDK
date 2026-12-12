using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Copies one collider's shape onto an object already posed like the original.</summary>
    internal static class AudioRoomsColliderCopy
    {
        internal static Collider Make(Collider source, GameObject onto)
        {
            switch (source)
            {
                case BoxCollider b:
                    var box = onto.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                    return box;
                case SphereCollider s:
                    var sphere = onto.AddComponent<SphereCollider>();
                    sphere.center = s.center;
                    sphere.radius = s.radius;
                    return sphere;
                case CapsuleCollider c:
                    var capsule = onto.AddComponent<CapsuleCollider>();
                    capsule.center = c.center;
                    capsule.radius = c.radius;
                    capsule.height = c.height;
                    capsule.direction = c.direction;
                    return capsule;
                case MeshCollider m when m.sharedMesh != null:
                    var mesh = onto.AddComponent<MeshCollider>();
                    mesh.convex = m.convex;
                    mesh.sharedMesh = m.sharedMesh;
                    return mesh;
                case TerrainCollider t when t.terrainData != null:
                    onto.transform.localScale = Vector3.one;
                    var terrain = onto.AddComponent<TerrainCollider>();
                    terrain.terrainData = t.terrainData;
                    return terrain;
                default:
                    return null;
            }
        }
    }
}
