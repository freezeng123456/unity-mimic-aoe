using UnityEngine;
using UnityEngine.Rendering;

namespace Frontier
{
    // A single directional light and an ambient gradient carry the map's
    // atmosphere. The same field remains readable without extra light passes.
    internal sealed class BattlefieldLighting
    {
        private readonly Light sun;
        private readonly Palette scene;
        private readonly AmbientMode sceneAmbientMode;
        private string activeMap;

        private readonly struct Palette
        {
            public readonly Quaternion Direction;
            public readonly Color Sun, Sky, Horizon, Ground;
            public readonly float Intensity, Shadow;

            public Palette(Quaternion direction, Color sun, Color sky, Color horizon, Color ground,
                float intensity, float shadow)
            {
                Direction = direction;
                Sun = sun;
                Sky = sky;
                Horizon = horizon;
                Ground = ground;
                Intensity = intensity;
                Shadow = shadow;
            }
        }

        private static readonly Palette Inland = new Palette(
            Quaternion.Euler(44, -48, 0), new Color(1f, .95f, .86f),
            new Color(.56f, .64f, .72f), new Color(.44f, .50f, .55f),
            new Color(.38f, .36f, .29f), 1.58f, .76f);

        private static readonly Palette Tropical = new Palette(
            Quaternion.Euler(58, -44, 0), new Color(1f, .95f, .83f),
            new Color(.58f, .70f, .78f), new Color(.47f, .59f, .61f),
            new Color(.45f, .40f, .29f), 1.60f, .74f);

        private static readonly Palette Coastal = new Palette(
            Quaternion.Euler(51, -40, 0), new Color(.95f, .98f, 1f),
            new Color(.58f, .66f, .77f), new Color(.49f, .55f, .62f),
            new Color(.40f, .43f, .40f), 1.48f, .70f);

        public BattlefieldLighting()
        {
            sun = RenderSettings.sun;
            if (sun == null) sun = GameObject.Find("Late afternoon sun")?.GetComponent<Light>();
            if (sun == null || sun.type != LightType.Directional) return;

            sceneAmbientMode = RenderSettings.ambientMode;
            scene = new Palette(sun.transform.rotation, sun.color, RenderSettings.ambientSkyColor,
                RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, sun.intensity, sun.shadowStrength);
        }

        public void Apply(string map)
        {
            if (sun == null || sun.type != LightType.Directional || map == activeMap) return;

            var palette = map switch
            {
                null => scene,
                MapTopology.Tropical => Tropical,
                MapTopology.Estuary or MapTopology.GeneratedStrait or MapTopology.CoralIsles => Coastal,
                _ => Inland
            };

            sun.transform.rotation = palette.Direction;
            sun.color = palette.Sun;
            sun.intensity = palette.Intensity;
            sun.shadowStrength = palette.Shadow;
            RenderSettings.ambientMode = map == null ? sceneAmbientMode : AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.Sky;
            RenderSettings.ambientEquatorColor = palette.Horizon;
            RenderSettings.ambientGroundColor = palette.Ground;
            activeMap = map;
        }
    }
}
