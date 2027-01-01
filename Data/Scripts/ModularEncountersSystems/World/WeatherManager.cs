using ModularEncountersSystems.Core;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Tasks;
using ModularEncountersSystems.Zones;
using ProtoBuf;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.World
{
    [ProtoContract]
    public class WeatherChange
    {
        [ProtoMember(1)] public Vector3D Coordinates;
        [ProtoMember(2)] public string WeatherSubtypeId;
        [ProtoMember(3)] public double Radius;
        [ProtoMember(4)] public int Duration;
        [ProtoMember(5)] public string ZoneId; // ProfileSubtypeId of the zone this weather was created for
        [ProtoMember(6)] public long PlanetId; // Only set for changes from actions
        [ProtoIgnore] public bool Instant; // Loaded from a save, so the weather appears without any fading
    }

    [ProtoContract]
    public class ZoneWeatherState
    {
        [ProtoMember(1)] public string ZoneId;
        [ProtoMember(2)] public long PlanetId;
        [ProtoMember(3)] public string WeatherSubtypeId;
        [ProtoMember(4)] public DateTime WeatherEnd; // The default weather is used afterwards
        [ProtoMember(5)] public DateTime NextRoll;
        [ProtoMember(6)] public List<Vector3D> ClearedAreas = new List<Vector3D>(); // Centers of areas that were cleared by an action, until the next roll
    }

    public static class WeatherManager
    {
        // The game fades weathers in over their first and out over their last 1000 ticks.
        private const int FadeTicks = 1000;
        private const int MinimumDuration = 34;
        private const double MaximumPlayerDistance = 20000; // From the edge of the weather
        private const string SaveName = "MES-PendingWeatherChanges";
        private const string SaveNameActive = "MES-ActiveWeathers";
        private const string SaveNameZones = "MES-ActiveZoneWeathers";
        private const string SaveNameStates = "MES-ZoneWeatherStates";
        private const int ZoneWeatherTicks = 216000; // Renewed while the zone keeps its weather

        // Weathers that are created with the next update.
        public static List<WeatherChange> PendingChanges = new List<WeatherChange>();

        // Weathers that were created by MES and may still exist.
        public static List<WeatherChange> ActiveWeathers = new List<WeatherChange>();

        // Weathers that were created by zones with UseZoneWeather and may still exist.
        public static List<WeatherChange> ActiveZoneWeathers = new List<WeatherChange>();

        public static List<ZoneWeatherState> ZoneStates = new List<ZoneWeatherState>();

        // All areas of active zones with UseZoneWeather and the weather they should have, null if clear.
        private static List<WeatherChange> _zoneAreas = new List<WeatherChange>();
        private static bool _zoneWeatherInstant = true; // No fading for the first zone weathers after loading

        private static HashSet<string> _zoneWarnings = new HashSet<string>(); // Each one is only logged once

        private static int _distanceCheckCounter = 0;

        public static void Setup()
        {
            MES_SessionCore.UnloadActions += UnloadData;
            TaskProcessor.Tick10.Tasks += RemoveExpiredWeathers;
            TaskProcessor.Tick10.Tasks += ProcessPendingChanges;
            TaskProcessor.Tick10.Tasks += HoldBackLightning;
            TaskProcessor.Tick10.Tasks += DelayRandomWeather;
            TaskProcessor.Tick60.Tasks += ProcessZoneWeathers;
            TaskProcessor.Tick100.Tasks += RemoveDistantWeathers;

            PendingChanges = LoadData<WeatherChange>(SaveName);
            ActiveWeathers = LoadData<WeatherChange>(SaveNameActive);
            ActiveZoneWeathers = LoadData<WeatherChange>(SaveNameZones);
            ZoneStates = LoadData<ZoneWeatherState>(SaveNameStates);

            foreach (var change in PendingChanges)
                change.Instant = true;

            _zoneAreas.Clear();
            _zoneWarnings.Clear();
            _zoneWeatherInstant = true;
            ValidateZoneProfiles();
        }

        public static void ChangeWeather(string profileSubtypeId, string weatherSubtypeId, Vector3D coords, double radius, int duration, string zoneName, bool overrideGlobal)
        {
            if (!MyAPIGateway.Session.SessionSettings.WeatherSystem)
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because the weather system is disabled in this world.", BehaviorDebugEnum.Action);
                return;
            }

            bool clear = weatherSubtypeId == "Clear";
            var weather = clear ? null : weatherSubtypeId;

            if (!clear && !WeatherExists(weatherSubtypeId))
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because weather '{weatherSubtypeId}' does not exist.", BehaviorDebugEnum.Action);
                return;
            }

            var areas = new List<BoundingSphereD>();
            string zoneId = null;

            if (!string.IsNullOrWhiteSpace(zoneName))
            {
                var zone = ZoneManager.FindZoneByNameOrSubtype(zoneName);
                if (zone == null)
                {
                    BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because zone '{zoneName}' was not found.", BehaviorDebugEnum.Action);
                    return;
                }

                if (!clear && !PlayerManager.Players.Any(x => HasPosition(x) && zone.PositionInsideZone(x.GetPosition())))
                {
                    BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because there is no player in zone '{zoneName}'.", BehaviorDebugEnum.Action);
                    return;
                }

                zoneId = zone.ProfileSubtypeId;
                areas = GetZoneAreas(zone, radius, !clear);
                if (areas.Count == 0)
                {
                    BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because zone '{zoneName}' has no area within {MaximumPlayerDistance} meters of a player.", BehaviorDebugEnum.Action);
                    return;
                }
            }
            else if (coords.IsValid())
            {
                areas.Add(new BoundingSphereD(coords, Math.Max(radius, 0)));
            }

            if (areas.Count == 0)
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because no position was provided.", BehaviorDebugEnum.Action);
                return;
            }

            if (!clear && duration < MinimumDuration)
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather duration {duration} was raised to the minimum of {MinimumDuration} seconds.", BehaviorDebugEnum.Action);
                duration = MinimumDuration;
            }

            bool changed = false;
            foreach (var area in areas)
                changed |= ChangeWeatherInArea(profileSubtypeId, weather, area, duration, zoneId, overrideGlobal);

            if (changed)
                SaveData();
        }

        // Clears the area if no weather is provided.
        private static bool ChangeWeatherInArea(string profileSubtypeId, string weather, BoundingSphereD area, int duration, string zoneId, bool overrideGlobal)
        {
            var planet = GetPlanetAtPosition(area.Center);
            if (planet == null)
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because there is no planet at {area.Center}.", BehaviorDebugEnum.Action);
                return false;
            }

            if (!string.IsNullOrEmpty(planet.Generator?.PersistentWeather))
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because planet '{planet.Generator.Id.SubtypeName}' has permanent weather.", BehaviorDebugEnum.Action);
                return false;
            }

            if (!overrideGlobal && planet.Generator?.GlobalWeather == true)
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed because planet '{planet.Generator.Id.SubtypeName}' uses global weather and WeatherOverrideGlobal is false.", BehaviorDebugEnum.Action);
                return false;
            }

            // Same default size as the game uses
            if (weather != null && area.Radius <= 0)
                area.Radius = Math.Max(75.0 / 668.0 * planet.AtmosphereRadius, 5000);

            if (weather != null && !IsPlayerInRange(area))
            {
                BehaviorLogger.Write($"{profileSubtypeId}: Weather was not changed at {area.Center} because no player is within {MaximumPlayerDistance} meters of it.", BehaviorDebugEnum.Action);
                return false;
            }

            PendingChanges.RemoveAll(x => weather == null ? area.Intersects(new BoundingSphereD(x.Coordinates, x.Radius)) : IsInside(x.Coordinates, x.Radius, area.Center, area.Radius));

            var change = new WeatherChange { Coordinates = area.Center, WeatherSubtypeId = weather, Radius = area.Radius, Duration = duration, ZoneId = zoneId, PlanetId = planet.EntityId };

            if (weather != null)
            {
                PendingChanges.Add(change);
                BehaviorLogger.Write($"{profileSubtypeId}: Changing weather to '{weather}' at {area.Center} with radius {area.Radius} for {duration} seconds.", BehaviorDebugEnum.Action);
            }
            else
            {
                FadeOutWeathers(GetPlanetData(planet), change);
                ClearZoneWeathers(change);
                BehaviorLogger.Write($"{profileSubtypeId}: Clearing weather at {area.Center}.", BehaviorDebugEnum.Action);
            }

            return true;
        }

        // Overlapping areas are merged, because weathers that touch each other can't exist at the same time.
        private static List<BoundingSphereD> GetZoneAreas(Zone zone, double radius, bool onlyNearPlayers)
        {
            var zoneAreas = new List<BoundingSphereD> { new BoundingSphereD(zone.Coordinates, zone.Radius) };
            foreach (var pair in zone.CoordinateRadiusPairs)
                zoneAreas.Add(new BoundingSphereD(pair.Key, pair.Value));

            var result = new List<BoundingSphereD>();
            foreach (var zoneArea in zoneAreas)
            {
                if (zoneArea.Radius <= 0)
                    continue;

                var area = new BoundingSphereD(zoneArea.Center, radius > 0 ? radius : zoneArea.Radius);
                if (onlyNearPlayers && !IsPlayerInRange(area))
                    continue;

                int index;
                while ((index = result.FindIndex(x => x.Intersects(area))) >= 0)
                {
                    area = BoundingSphereD.CreateMerged(area, result[index]);
                    result.RemoveAt(index);
                }

                result.Add(area);
            }

            return result;
        }

        // PlayerManager keeps offline players with their last position. Players who are respawning have no entity.
        private static bool HasPosition(PlayerEntity player)
        {
            return player.Online && player.GetEntity() != null;
        }

        private static bool IsAnyPositionUnknown()
        {
            return PlayerManager.Players.Any(x => x.Online && x.GetEntity() == null);
        }

        private static void ProcessPendingChanges()
        {
            bool changed = false;

            // The newest change is added last, so it ends up on top
            for (int i = 0; i < PendingChanges.Count; i++)
            {
                var change = PendingChanges[i];
                var planetEntity = PlanetManager.GetPlanetWithId(change.PlanetId);
                var planet = planetEntity == null || planetEntity.IsClosed() ? null : planetEntity.Planet;

                // After loading, players may not be available yet. RemoveDistantWeathers takes care of those weathers.
                bool inRange = change.Instant || IsPlayerInRange(new BoundingSphereD(change.Coordinates, change.Radius));

                if (planet == null || !inRange || !MyAPIGateway.Session.SessionSettings.WeatherSystem || !string.IsNullOrEmpty(planet.Generator?.PersistentWeather))
                {
                    PendingChanges.RemoveAt(i--);
                    changed = true;
                    continue;
                }

                // The game needs up to a second to register new planets
                var data = GetPlanetData(planet);
                if (data == null)
                    continue;

                // New random weather covers the whole planet here, so it would always remove this weather
                if (planet.Generator?.GlobalWeather == true)
                    data.NextWeather = Math.Max(data.NextWeather, change.Duration * 60 + FadeTicks);

                PendingChanges.RemoveAt(i--);

                // Only the first weather in the list counts at a position. WeatherBlending mixes it with those below.
                AddWeather(data, change, change.Duration * 60, 0, false);
                ActiveWeathers.Add(change);
                changed = true;
            }

            if (changed)
                SaveData();

            if (ActiveWeathers.Count > 0)
                RemoveCoveredWeathers();
        }

        // Weathers that are completely covered by a newer one from an action disappear as soon as it has faded in. Zone weathers stay.
        private static void RemoveCoveredWeathers()
        {
            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                if (data?.Weathers == null)
                    continue;

                for (int i = 1; i < data.Weathers.Count; i++)
                {
                    var weather = data.Weathers[i];
                    if (weather.Velocity != Vector3D.Zero || IsZoneWeather(weather))
                        continue;

                    for (int j = 0; j < i; j++)
                    {
                        var upper = data.Weathers[j];
                        if (upper.Intensity < 1 || IsZoneWeather(upper) || !IsInside(weather.Position, weather.Radius, upper.Position, upper.Radius) || !ActiveWeathers.Exists(x => IsSameWeather(upper, x)))
                            continue;

                        FadeOutWeather(data, weather);
                        break;
                    }
                }
            }
        }

        // The game creates lightning for every weather, even if another one completely covers it.
        private static void HoldBackLightning()
        {
            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                if (data?.Weathers == null)
                    continue;

                for (int i = 1; i < data.Weathers.Count; i++)
                {
                    var weather = data.Weathers[i];
                    if (data.Weathers.FindIndex(0, i, x => x.Intensity >= 0.5f && IsInside(weather.Position, weather.Radius, x.Position, x.Radius)) < 0)
                        continue;

                    // Lightning strikes when a counter goes from 1 to 0. From 0 on, the game picks a new interval instead.
                    if (weather.NextLightning <= 20)
                        weather.NextLightning = 0;

                    if (weather.NextLightningCharacter <= 20)
                        weather.NextLightningCharacter = 0;

                    if (weather.NextLightningGrid <= 20)
                        weather.NextLightningGrid = 0;
                }
            }
        }

        // SetWeather is not used, because it removes every weather that touches the new one, including those of neighboring zones.
        private static void AddWeather(MyObjectBuilder_WeatherPlanetData data, WeatherChange change, int ticks, int index, bool zoneWeather)
        {
            var weather = new MyObjectBuilder_WeatherEffect
            {
                Weather = change.WeatherSubtypeId,
                Position = change.Coordinates,
                StartPoint = zoneWeather ? change.Coordinates + Vector3D.Up : change.Coordinates, // See IsZoneWeather
                Radius = (float)change.Radius,
                MaxLife = ticks,
                Life = change.Instant ? FadeTicks + 1 : 0,
                Intensity = change.Instant ? 1 : 0
            };

            data.Weathers.Insert(index, weather);
            SyncWeather(data, weather);
        }

        // Removing a weather and adding it again makes the game send the changes to clients.
        private static void SyncWeather(MyObjectBuilder_WeatherPlanetData data, MyObjectBuilder_WeatherEffect weather)
        {
            int index = data.Weathers.IndexOf(weather);
            MyAPIGateway.Session.WeatherEffects.RemoveWeather(weather);
            data.Weathers.Insert(index, weather);
        }

        // The game removes the first weather it finds at the position of an expired one. If weathers overlap, that can be the wrong one.
        private static void RemoveExpiredWeathers()
        {
            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                var expired = data?.Weathers?.FindAll(x => x.MaxLife > 0 && x.MaxLife - x.Life <= 10);
                if (expired == null)
                    continue;

                foreach (var weather in expired)
                    MyAPIGateway.Session.WeatherEffects.RemoveWeather(weather);
            }
        }

        private static void ValidateZoneProfiles()
        {
            bool used = false;

            foreach (var profile in ProfileManager.ZoneProfiles.Values)
            {
                if (!profile.UseZoneWeather)
                    continue;

                used = true;
                profile.ZoneDefaultWeather = GetZoneWeatherName(profile, profile.ZoneDefaultWeather);

                foreach (var weather in profile.ZoneWeathers)
                {
                    weather.SubtypeId = GetZoneWeatherName(profile, weather.SubtypeId);
                    weather.MinLength = Math.Max(weather.MinLength, MinimumDuration);
                    weather.MaxLength = Math.Max(weather.MaxLength, weather.MinLength);
                }

                profile.ZoneWeathers.RemoveAll(x => x.SubtypeId == null || x.Weight <= 0);
                profile.ZoneWeatherFrequencyMin = Math.Max(profile.ZoneWeatherFrequencyMin, MinimumDuration);
                profile.ZoneWeatherFrequencyMax = Math.Max(profile.ZoneWeatherFrequencyMax, profile.ZoneWeatherFrequencyMin);
            }

            if (used && !MyAPIGateway.Session.SessionSettings.WeatherSystem)
                SpawnLogger.Write("Zone weathers are not used because the weather system is disabled in this world.", SpawnerDebugEnum.Zone, true);

            // Roll again if the profile no longer matches
            ZoneStates.RemoveAll(x =>
            {
                Zone profile;
                return !ProfileManager.ZoneProfiles.TryGetValue(x.ZoneId ?? "", out profile)
                    || (x.WeatherSubtypeId != "Clear" && !profile.ZoneWeathers.Exists(y => y.SubtypeId == x.WeatherSubtypeId))
                    || (x.NextRoll - MyAPIGateway.Session.GameDateTime).TotalSeconds > profile.ZoneWeatherFrequencyMax;
            });
        }

        // Returns null if the weather doesn't exist.
        private static string GetZoneWeatherName(Zone profile, string weatherSubtypeId)
        {
            weatherSubtypeId = weatherSubtypeId?.Trim();

            if (string.IsNullOrEmpty(weatherSubtypeId) || weatherSubtypeId == "Clear")
                return "Clear";

            if (WeatherExists(weatherSubtypeId))
                return weatherSubtypeId;

            SpawnLogger.Write($"Warning: Weather '{weatherSubtypeId}' in zone profile [{profile.ProfileSubtypeId}] is ignored because it does not exist.", SpawnerDebugEnum.Zone, true);
            return null;
        }

        // Runs every second.
        private static void ProcessZoneWeathers()
        {
            UpdateZoneAreas();

            if (_zoneAreas.Count == 0 && ActiveZoneWeathers.Count == 0)
            {
                _zoneWeatherInstant = false;
                return;
            }

            // Without all player positions it's unknown which areas need weather
            if (!PlayerManager.Players.Any(x => x.Online) || IsAnyPositionUnknown())
                return;

            var targets = _zoneAreas.FindAll(x => x.WeatherSubtypeId != null && IsPlayerInRange(new BoundingSphereD(x.Coordinates, x.Radius)));
            bool changed = false;

            for (int i = ActiveZoneWeathers.Count - 1; i >= 0; i--)
            {
                var active = ActiveZoneWeathers[i];
                var weather = FindWeather(active, true);

                if (weather != null)
                {
                    var data = MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData().Find(x => x?.Weathers != null && x.Weathers.Contains(weather));
                    bool fading = weather.MaxLife - weather.Life <= FadeTicks || (_zoneWeatherInstant && weather.Life <= FadeTicks);

                    var target = targets.Find(x => x.ZoneId == active.ZoneId && IsSameArea(x, active));

                    if (!fading && target != null && target.WeatherSubtypeId == active.WeatherSubtypeId)
                    {
                        if (weather.MaxLife - weather.Life < ZoneWeatherTicks / 4)
                        {
                            weather.Life = FadeTicks + 1;
                            SyncWeather(data, weather);
                        }

                        continue;
                    }

                    if (!_zoneWeatherInstant)
                    {
                        // The next weather of the zone fades in on top of this one
                        if (target == null || IsFadedIn(target))
                            FadeOutWeather(data, weather);

                        continue;
                    }

                    MyAPIGateway.Session.WeatherEffects.RemoveWeather(weather);
                }

                ActiveZoneWeathers.RemoveAt(i);
                changed = true;
            }

            bool instant = _zoneWeatherInstant;
            _zoneWeatherInstant = false;

            foreach (var target in targets)
            {
                if (ActiveZoneWeathers.Exists(x => x.ZoneId == target.ZoneId && x.WeatherSubtypeId == target.WeatherSubtypeId && IsSameArea(x, target)))
                    continue;

                target.Instant = instant;
                changed |= AddZoneWeather(target);
            }

            if (changed)
                SaveData();
        }

        private static void UpdateZoneAreas()
        {
            _zoneAreas.Clear();

            if (!MyAPIGateway.Session.SessionSettings.WeatherSystem)
                return;

            foreach (var zone in ZoneManager.ActiveZones)
                AddZoneAreas(zone);
        }

        private static void AddZoneAreas(Zone zone)
        {
            Zone profile;
            if (zone == null || !zone.Active || !ProfileManager.ZoneProfiles.TryGetValue(zone.ProfileSubtypeId ?? "", out profile) || !profile.UseZoneWeather || !zone.SandboxBoolCheck())
                return;

            var state = GetZoneState(zone, profile);
            var weather = MyAPIGateway.Session.GameDateTime < state.WeatherEnd ? state.WeatherSubtypeId : profile.ZoneDefaultWeather;

            foreach (var area in GetZoneAreas(zone, 0, false))
            {
                bool clear = weather == "Clear" || state.ClearedAreas.Exists(x => Vector3D.Distance(x, area.Center) < 1);
                _zoneAreas.Add(new WeatherChange { Coordinates = area.Center, Radius = area.Radius, WeatherSubtypeId = clear ? null : weather, ZoneId = zone.ProfileSubtypeId });
            }
        }

        private static ZoneWeatherState GetZoneState(Zone zone, Zone profile)
        {
            var now = MyAPIGateway.Session.GameDateTime;
            var state = ZoneStates.Find(x => x.ZoneId == zone.ProfileSubtypeId && x.PlanetId == zone.PlanetId);

            if (state == null)
            {
                state = new ZoneWeatherState { ZoneId = zone.ProfileSubtypeId, PlanetId = zone.PlanetId, NextRoll = now };
                ZoneStates.Add(state);
            }

            if (now >= state.NextRoll)
            {
                RollZoneWeather(state, profile, now);
                SaveData();
            }

            return state;
        }

        private static void RollZoneWeather(ZoneWeatherState state, Zone profile, DateTime now)
        {
            int frequency = MathTools.RandomBetween(profile.ZoneWeatherFrequencyMin, profile.ZoneWeatherFrequencyMax + 1);

            state.NextRoll = now.AddSeconds(frequency);
            state.WeatherSubtypeId = "Clear";
            state.WeatherEnd = now;
            state.ClearedAreas.Clear();

            int totalWeight = 0;
            foreach (var weather in profile.ZoneWeathers)
                totalWeight += weather.Weight;

            if (totalWeight == 0)
                return;

            int roll = MathTools.RandomBetween(0, totalWeight);
            foreach (var weather in profile.ZoneWeathers)
            {
                roll -= weather.Weight;
                if (roll >= 0)
                    continue;

                int length = Math.Min(MathTools.RandomBetween(weather.MinLength, weather.MaxLength + 1), frequency);
                state.WeatherSubtypeId = weather.SubtypeId;
                state.WeatherEnd = now.AddSeconds(length);
                SpawnLogger.Write($"Zone [{state.ZoneId}] rolled weather '{weather.SubtypeId}' for {length} seconds. Next roll in {frequency} seconds.", SpawnerDebugEnum.Zone);
                return;
            }
        }

        private static bool AddZoneWeather(WeatherChange target)
        {
            var planet = GetPlanetAtPosition(target.Coordinates);
            if (planet == null || planet.Generator?.GlobalWeather == true || !string.IsNullOrEmpty(planet.Generator?.PersistentWeather))
            {
                var reason = planet == null ? "it is not near a planet" : $"planet '{planet.Generator.Id.SubtypeName}' has permanent or global weather";
                var warning = $"Warning: Zone [{target.ZoneId}] can't use its own weather because {reason}.";

                if (_zoneWarnings.Add(warning))
                    SpawnLogger.Write(warning, SpawnerDebugEnum.Zone, true);

                return false;
            }

            var data = GetPlanetData(planet);
            if (data == null)
                return false;

            var area = new BoundingSphereD(target.Coordinates, target.Radius);
            var storms = data.Weathers.FindAll(x => x.Velocity != Vector3D.Zero);
            var touchingStorms = storms.FindAll(x => area.Intersects(new BoundingSphereD(x.Position, x.Radius)));

            if (target.Instant)
            {
                storms.RemoveAll(x => touchingStorms.Contains(x));
                data.Weathers.RemoveAll(x => touchingStorms.Contains(x));
            }
            else if (touchingStorms.Count > 0)
            {
                foreach (var storm in touchingStorms)
                    FadeOutWeather(data, storm);

                return false;
            }

            // Only the first weather in the list counts at a position: actions first, then small zones, large zones and moving storms
            data.Weathers.RemoveAll(x => storms.Contains(x));
            data.Weathers.AddRange(storms);

            int index = data.Weathers.FindLastIndex(x => x.Velocity == Vector3D.Zero && (x.Radius < (float)target.Radius || !IsZoneWeather(x))) + 1;
            AddWeather(data, target, ZoneWeatherTicks, index, true);

            ActiveZoneWeathers.Add(target);
            SpawnLogger.Write($"Zone [{target.ZoneId}] weather set to '{target.WeatherSubtypeId}' at {target.Coordinates} with radius {target.Radius}.", SpawnerDebugEnum.Zone);
            return true;
        }

        // Covered areas stay clear until the next roll of their zone.
        private static void ClearZoneWeathers(WeatherChange change)
        {
            UpdateZoneAreas();

            foreach (var area in _zoneAreas)
            {
                if (!CoversZoneArea(change, area))
                    continue;

                area.WeatherSubtypeId = null;

                foreach (var state in ZoneStates)
                {
                    if (state.ZoneId == area.ZoneId && !state.ClearedAreas.Exists(x => Vector3D.Distance(x, area.Coordinates) < 1))
                        state.ClearedAreas.Add(area.Coordinates);
                }
            }
        }

        // Smaller changes don't clear the weather of a zone. Without a radius, the position only needs to be inside of it.
        private static bool CoversZoneArea(WeatherChange change, WeatherChange area)
        {
            double distance = Vector3D.Distance(change.Coordinates, area.Coordinates);
            if (!string.IsNullOrEmpty(change.ZoneId) && change.ZoneId == area.ZoneId)
                return distance < change.Radius + area.Radius;

            if (change.Radius <= 0)
                return distance < area.Radius;

            return distance < change.Radius && change.Radius >= area.Radius / 2;
        }

        private static WeatherChange GetZoneEntry(MyObjectBuilder_WeatherEffect weather)
        {
            return IsZoneWeather(weather) ? ActiveZoneWeathers.Find(x => IsSameWeather(weather, x)) : null;
        }

        // An action can create the same weather in the same area as a zone. The start point tells them apart, the game only uses it for moving weathers.
        private static bool IsZoneWeather(MyObjectBuilder_WeatherEffect weather)
        {
            return weather.Velocity == Vector3D.Zero && weather.StartPoint != weather.Position;
        }

        public static bool IsInside(Vector3D innerCenter, double innerRadius, Vector3D outerCenter, double outerRadius)
        {
            return Vector3D.Distance(innerCenter, outerCenter) + innerRadius <= outerRadius + 1;
        }

        private static bool IsFadedIn(WeatherChange zoneWeather)
        {
            var weather = FindWeather(zoneWeather, true);
            return weather != null && weather.Intensity >= 1;
        }

        private static bool IsSameArea(WeatherChange a, WeatherChange b)
        {
            return (float)a.Radius == (float)b.Radius && Vector3D.Distance(a.Coordinates, b.Coordinates) < 1;
        }

        private static bool IsSameWeather(MyObjectBuilder_WeatherEffect weather, WeatherChange change)
        {
            return weather.Weather == change.WeatherSubtypeId && weather.Radius == (float)change.Radius && Vector3D.Distance(weather.Position, change.Coordinates) < 1;
        }

        // Runs every 10 seconds.
        private static void RemoveDistantWeathers()
        {
            _distanceCheckCounter++;
            if (_distanceCheckCounter < 6)
                return;

            _distanceCheckCounter = 0;

            // The position of players who are respawning is unknown, so wait for them
            if (ActiveWeathers.Count == 0 || IsAnyPositionUnknown())
                return;

            int count = ActiveWeathers.Count;
            for (int i = ActiveWeathers.Count - 1; i >= 0; i--)
            {
                var active = ActiveWeathers[i];
                var weather = FindWeather(active, false);

                if (weather != null)
                {
                    if (IsPlayerInRange(new BoundingSphereD(weather.Position, weather.Radius)))
                        continue;

                    MyAPIGateway.Session.WeatherEffects.RemoveWeather(weather);
                    BehaviorLogger.Write($"Removed weather '{active.WeatherSubtypeId}' at {active.Coordinates} because no player is within {MaximumPlayerDistance} meters of it.", BehaviorDebugEnum.Action);
                }

                ActiveWeathers.RemoveAt(i);
            }

            if (ActiveWeathers.Count != count)
                SaveData();
        }

        private static MyObjectBuilder_WeatherEffect FindWeather(WeatherChange change, bool zoneWeather)
        {
            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                var weather = data?.Weathers?.Find(x => IsSameWeather(x, change) && IsZoneWeather(x) == zoneWeather);
                if (weather != null)
                    return weather;
            }

            return null;
        }

        private static bool IsPlayerInRange(BoundingSphereD area)
        {
            return PlayerManager.Players.Any(x => HasPosition(x) && x.Distance(area.Center) <= area.Radius + MaximumPlayerDistance);
        }

        // Random weathers remove all weathers they touch. They only appear near players who have no weather,
        // so they are delayed as long as one of those players is close enough to a weather created by MES.
        private static void DelayRandomWeather()
        {
            if (!MyAPIGateway.Session.SessionSettings.WeatherSystem)
                return;

            foreach (var data in MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData())
            {
                if (data?.Weathers == null || data.NextWeather > 30)
                    continue;

                // Nothing to protect. Random weathers always move, unlike those created by MES.
                if (PendingChanges.Count == 0 && _zoneAreas.Count == 0 && !data.Weathers.Exists(x => x.Velocity == Vector3D.Zero))
                    continue;

                var planetEntity = PlanetManager.GetPlanetWithId(data.PlanetId);
                var planet = planetEntity?.Planet;
                if (planet?.Generator?.WeatherGenerators == null || planetEntity.IsClosed() || planet.Generator.GlobalWeather || !string.IsNullOrEmpty(planet.Generator.PersistentWeather))
                    continue;

                // Without any weathers, the game would only search for one in vain, every tick if the frequency is 0
                if (!planet.Generator.WeatherGenerators.Exists(x => x.Weathers.Count > 0))
                {
                    data.NextWeather = 600;
                    continue;
                }

                int spawnOffset = 0;
                foreach (var generator in planet.Generator.WeatherGenerators)
                    foreach (var weather in generator.Weathers)
                        spawnOffset = Math.Max(spawnOffset, weather.SpawnOffset);

                // Distance from the player to the far side of a random weather
                double reach = spawnOffset + 2 * 75.0 / 668.0 * planet.AtmosphereRadius;

                foreach (var player in PlayerManager.Players)
                {
                    if (!HasPosition(player) || !planetEntity.IsPositionInRange(player.GetPosition()))
                        continue;

                    var position = planet.GetClosestSurfacePointGlobal(player.GetPosition());
                    MyObjectBuilder_WeatherEffect currentWeather;

                    if (MyAPIGateway.Session.WeatherEffects.GetWeather(position, out currentWeather) || !IsWeatherInReach(data, position, reach))
                        continue;

                    data.NextWeather = 600;
                    break;
                }
            }
        }

        private static bool IsWeatherInReach(MyObjectBuilder_WeatherPlanetData data, Vector3D position, double reach)
        {
            return data.Weathers.Exists(x => x.Velocity == Vector3D.Zero && Vector3D.Distance(x.Position, position) < x.Radius + reach)
                || PendingChanges.Exists(x => Vector3D.Distance(x.Coordinates, position) < x.Radius + reach)
                || _zoneAreas.Exists(x => Vector3D.Distance(x.Coordinates, position) < x.Radius + reach);
        }

        private static void FadeOutWeathers(MyObjectBuilder_WeatherPlanetData data, WeatherChange change)
        {
            var weathers = data?.Weathers?.FindAll(x => IsClearedBy(x, change));
            if (weathers == null)
                return;

            foreach (var weather in weathers)
                FadeOutWeather(data, weather);
        }

        private static void FadeOutWeather(MyObjectBuilder_WeatherPlanetData data, MyObjectBuilder_WeatherEffect weather)
        {
            if (weather.Life > FadeTicks && weather.MaxLife - weather.Life <= FadeTicks)
                return; // Already fading out

            // Skip to the point of the fade out that matches the current intensity
            weather.MaxLife = FadeTicks * 3;
            weather.Life = weather.MaxLife - (int)(FadeTicks * MathHelper.Clamp(weather.Intensity, 0, 1));

            if (weather.Velocity != Vector3D.Zero)
                weather.StartPoint = weather.Position - weather.Velocity * (weather.Life / 60.0);

            SyncWeather(data, weather);
        }

        private static bool IsClearedBy(MyObjectBuilder_WeatherEffect weather, WeatherChange change)
        {
            var zoneEntry = GetZoneEntry(weather);
            if (zoneEntry != null)
                return CoversZoneArea(change, zoneEntry);

            return Vector3D.Distance(weather.Position, change.Coordinates) < weather.Radius + change.Radius;
        }

        // GetNearestPlanet also returns planets that are far away.
        private static MyPlanet GetPlanetAtPosition(Vector3D coords)
        {
            var planet = PlanetManager.GetNearestPlanet(coords);
            if (planet == null || planet.IsClosed() || !planet.IsPositionInRange(coords))
                return null;

            return planet.Planet;
        }

        private static MyObjectBuilder_WeatherPlanetData GetPlanetData(MyPlanet planet)
        {
            return MyAPIGateway.Session.WeatherEffects.GetWeatherPlanetData().Find(x => x != null && x.PlanetId == planet.EntityId);
        }

        private static bool WeatherExists(string weatherSubtypeId)
        {
            foreach (var definition in MyDefinitionManager.Static.GetWeatherDefinitions())
            {
                if (definition.Public && definition.Id.SubtypeName == weatherSubtypeId)
                    return true;
            }

            return false;
        }

        private static List<T> LoadData<T>(string name)
        {
            string dataString = "";
            if (!MyAPIGateway.Utilities.GetVariable<string>(name, out dataString) || string.IsNullOrWhiteSpace(dataString))
                return new List<T>();

            return MyAPIGateway.Utilities.SerializeFromBinary<List<T>>(Convert.FromBase64String(dataString)) ?? new List<T>();
        }

        private static void SaveData()
        {
            SaveData(SaveName, PendingChanges);
            SaveData(SaveNameActive, ActiveWeathers);
            SaveData(SaveNameZones, ActiveZoneWeathers);
            SaveData(SaveNameStates, ZoneStates);
        }

        private static void SaveData<T>(string name, List<T> list)
        {
            var data = MyAPIGateway.Utilities.SerializeToBinary<List<T>>(list);
            MyAPIGateway.Utilities.SetVariable<string>(name, Convert.ToBase64String(data));
        }

        private static void UnloadData()
        {
            MES_SessionCore.UnloadActions -= UnloadData;
            TaskProcessor.Tick10.Tasks -= RemoveExpiredWeathers;
            TaskProcessor.Tick10.Tasks -= ProcessPendingChanges;
            TaskProcessor.Tick10.Tasks -= HoldBackLightning;
            TaskProcessor.Tick10.Tasks -= DelayRandomWeather;
            TaskProcessor.Tick60.Tasks -= ProcessZoneWeathers;
            TaskProcessor.Tick100.Tasks -= RemoveDistantWeathers;
        }
    }
}
