// Data classes for Assets/Thorba/Data/thorba_unity.json (written by the Blender exporter).
// Unity world space: x = east, y = up, z = north, 1 unit = 1 m. Yaw is degrees about +Y.
using System;
using UnityEngine;

namespace Thorba
{
    [Serializable] public class V2 { public float x, z; }
    [Serializable] public class SpawnData { public string team; public float x, y, z, yaw; }
    [Serializable] public class ZoneData { public string id, name, dust2, lane; public float yMin, yMax, area; public V2[] points; }
    [Serializable] public class BoxData { public string id; public float cx, cy, cz, sx, sy, sz; }
    [Serializable] public class PlacementData { public string piece, name; public float x, y, z, yaw; }
    [Serializable] public class MaterialData { public string name, color; public float smoothness, metallic; }
    [Serializable] public class SunData { public float dx, dy, dz, intensity; public string color; }

    [Serializable]
    public class PlayerData
    {
        public float radius, height, eyeHeight, stepOffset, slopeLimit, knifeSpeed, rifleSpeed, gravity, jumpSpeed;
    }

    [Serializable]
    public class Manifest
    {
        public string name, version, units, notes;
        public SpawnData[] spawns;
        public BoxData[] bombSites;
        public ZoneData[] callouts;
        public PlacementData[] kit;
        public MaterialData[] materials;
        public string[] hiddenCover;
        public SunData sun;
        public string fogColor, ambientSky, ambientEquator, ambientGround;
        public float fogDensity;
        public float minimapX0, minimapZ0, minimapSize;
        public PlayerData player;

        public static Manifest FromJson(string json) => JsonUtility.FromJson<Manifest>(json);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }
    }
}
