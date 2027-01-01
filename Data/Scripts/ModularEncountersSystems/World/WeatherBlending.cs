using ModularEncountersSystems.Core;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using VRage.Game;
using VRage.Game.Components;
using VRageMath;

namespace ModularEncountersSystems.World
{
    // The game's weather component has priority 555 and only shows the first weather at the camera.
    // The blended weather is added right before its update and removed right after it, so it's not saved and nothing else gets to see it.
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, 554)]
    public class WeatherBlendingStart : MySessionComponentBase
    {
        public override void LoadData()
        {
            UpdateOnPause = true;
            WeatherBlending.Setup();
        }

        public override void UpdateAfterSimulation()
        {
            WeatherBlending.AddBlendedWeather();
        }
    }

    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, 556)]
    public class WeatherBlendingEnd : MySessionComponentBase
    {
        public override void LoadData()
        {
            UpdateOnPause = true;
        }

        public override void UpdateAfterSimulation()
        {
            if (WeatherBlending.BlendedWeatherAdded)
                WeatherBlending.RemoveBlendedWeather();
        }
    }

    public static class WeatherBlending
    {
        private const string BlendedWeather = "MES-BlendedWeather";
        private const float SoundFadeRange = 0.15f;

        private static MyWeatherEffectDefinition _blended;
        public static bool BlendedWeatherAdded = false;
        private static List<MyObjectBuilder_WeatherEffect> _weathers = new List<MyObjectBuilder_WeatherEffect>();
        private static List<MyWeatherEffectDefinition> _definitions = new List<MyWeatherEffectDefinition>();
        private static List<double> _ratios = new List<double>();

        public static void Setup()
        {
            BlendedWeatherAdded = false;
            _blended = MyAPIGateway.Utilities.IsDedicated ? null : MyDefinitionManager.Static.GetWeatherEffect(BlendedWeather);
        }

        public static void AddBlendedWeather()
        {
            var camera = MyAPIGateway.Session?.Camera;
            if (!MES_SessionCore.ModEnabled || _blended == null || camera == null || MyAPIGateway.Session.WeatherEffects == null)
                return;

            // The weathers sent by a host can include the blended weather of that player
            RemoveBlendedWeather();

            _weathers.Clear();
            _definitions.Clear();
            _ratios.Clear();

            var position = camera.Position;
            MyObjectBuilder_WeatherPlanetData planetData = null;

            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                if (data?.Weathers == null)
                    continue;

                foreach (var weather in data.Weathers)
                {
                    double distance = Vector3D.Distance(position, weather.Position) / weather.Radius;
                    if (!(distance < 1))
                        continue;

                    planetData = planetData ?? data;
                    _weathers.Add(weather);
                    _ratios.Add(1 - distance * distance * distance); // Same as the game uses
                }
            }

            if (_weathers.Count < 2)
                return;

            foreach (var weather in _weathers)
            {
                var definition = MyDefinitionManager.Static.GetWeatherEffect(weather.Weather);
                if (definition == null)
                    return;

                _definitions.Add(definition);
            }

            var blendedWeather = new MyObjectBuilder_WeatherEffect
            {
                Weather = BlendedWeather,
                Position = position,
                StartPoint = position,
                Radius = 1,
                Life = 1500, // The game changes the intensity during the first and last 1000 ticks
                MaxLife = 3000,
                Intensity = (float)Blend()
            };

            // The list is replaced instead of changed, because other threads may be reading it
            var weathers = new List<MyObjectBuilder_WeatherEffect>(planetData.Weathers.Count + 1) { blendedWeather };
            weathers.AddRange(planetData.Weathers);
            planetData.Weathers = weathers;
            BlendedWeatherAdded = true;
        }

        public static void RemoveBlendedWeather()
        {
            BlendedWeatherAdded = false;

            if (_blended == null || MyAPIGateway.Session?.WeatherEffects == null)
                return;

            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                if (data?.Weathers != null && data.Weathers.Exists(x => x.Weather == BlendedWeather))
                    data.Weathers = data.Weathers.FindAll(x => x.Weather != BlendedWeather);
            }
        }

        // Mixes the weathers from bottom to top and returns the intensity of the result.
        private static double Blend()
        {
            double total = 0;

            for (int i = _weathers.Count - 1; i >= 0; i--)
            {
                double strength = GetVisibleStrength(i);
                total += strength;

                if (i == _weathers.Count - 1)
                    _definitions[i].Lerp(_definitions[i], _blended, 1);
                else if (strength > 0)
                    BlendDefinition(_definitions[i], (float)(strength / total));
            }

            return Math.Min(total, 1);
        }

        // Weathers hide those below them as much as their own strength at the camera, or everywhere if the other weather is completely inside of them.
        private static double GetVisibleStrength(int index)
        {
            var weather = _weathers[index];
            double strength = _ratios[index] * weather.Intensity;

            for (int i = 0; i < index; i++)
            {
                var upper = _weathers[i];
                bool covered = weather.Velocity == Vector3D.Zero && WeatherManager.IsInside(weather.Position, weather.Radius, upper.Position, upper.Radius);
                strength *= 1 - MathHelper.Clamp(upper.Intensity * (covered ? 1 : _ratios[i]), 0, 1);
            }

            return Math.Max(strength, 0);
        }

        private static void BlendDefinition(MyWeatherEffectDefinition definition, float ratio)
        {
            var sound = GetBlendedName(_blended.AmbientSound, definition.AmbientSound, ratio);
            var effect = GetBlendedName(_blended.EffectName, definition.EffectName, ratio);
            bool soundChanges = !string.IsNullOrEmpty(_blended.AmbientSound) && !string.IsNullOrEmpty(definition.AmbientSound) && _blended.AmbientSound != definition.AmbientSound;
            var sunIntensity = MathHelper.Lerp(_blended.SunIntensity, definition.SunIntensity, ratio);

            _blended.Lerp(definition, _blended, ratio);
            _blended.AmbientSound = sound;
            _blended.EffectName = effect;
            _blended.SunIntensity = sunIntensity; // Lerp changes it twice as fast

            // The game can only play one weather sound, so it fades out before the switch at 50% and back in after it
            if (soundChanges)
                _blended.AmbientVolume *= Math.Min(Math.Abs(ratio - 0.5f) / SoundFadeRange, 1);
        }

        private static string GetBlendedName(string current, string next, float ratio)
        {
            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(next))
                return string.IsNullOrEmpty(current) ? next : current;

            return ratio < 0.5f ? current : next;
        }
    }
}
