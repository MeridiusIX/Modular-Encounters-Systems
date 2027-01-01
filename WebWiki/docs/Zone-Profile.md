#Zone-Profile

Zones (formerly Territories) are pre-defined locations in the game world that can be used to control what encounters are allowed to spawn and when. Zone Profiles do not attach to SpawnGroups or any other profile.

Here is an example of how a Zone is defined:

```
<?xml version="1.0"?>
<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
  <EntityComponents>

    <EntityComponent xsi:type="MyObjectBuilder_InventoryComponentDefinition">
      <Id>
        <TypeId>Inventory</TypeId>
        <SubtypeId>MES-Zone-PirateZone</SubtypeId>
      </Id>
      <Description>

        [MES Zone]

        [PublicName:Pirate Space]

        [Active:true]
        [Persistent:true]
        [Strict:true]

        [Coordinates:{X:1 Y:1 Z:1}]
        [Radius:25000]

      </Description>

    </EntityComponent>

  </EntityComponents>
</Definitions>
```

Below are the types of tags you can include in your Zone Profile:

<!--Active-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | Active                                                                    |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[Active:Value]`                                                        |
| Description:                                                                                                                                                                                   | This tag specifies if the Zone should be active in the game world or not. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                             |
| Default Value(s):                                                                                                                                                                              | `false`                                                                 |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                        |

<!--Persistent-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | Persistent                                                                                  |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[Persistent:Value]`                                                                      |
| Description:                                                                                                                                                                                   | This tag must be set to `true` for the Zone to be created in the game world. If it is `false` or not provided, the Zone Profile is ignored and a warning is written to the game log.<br />Created Zones are always saved with the world along with changes made to them by actions. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                               |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                   |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                          |

<!--Strict-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | Strict                                                                                         |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[Strict:Value]`                                                                             |
| Description:                                                                                                                                                                                   | This tag determines if encounters must be able to spawn in this zone in order to spawn at all. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                  |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                      |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                             |

<!--NoSpawnZone-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | NoSpawnZone                                                                                                           |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[NoSpawnZone:Value]`                                                                                               |
| Description:                                                                                                                                                                                   | This tag determines if the Zone should be considered a No Spawn Zone, preventing any type of encounter from spawning. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                                         |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                                             |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                                    |

<!--PublicName-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | PublicName                                                                                                                       |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[PublicName:Value]`                                                                                                           |
| Description:                                                                                                                                                                                   | This tag determines the name the Zone will use with the Spawner. You'll use this to link Zones to your Zone Conditions Profiles. |
| Allowed Values:                                                                                                                                                                                | Any Name                                                                                                                         |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                          |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                                               |

<!--Coordinates-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | Coordinates                                                        |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[Coordinates:Value]`                                            |
| Description:                                                                                                                                                                                   | This tag determines the exact location of the center of this Zone. |
| Allowed Values:                                                                                                                                                                                | Vector3D Coordinates<br />eg: `{X:0 Y:0 Z:0}`                    |
| Default Value(s):                                                                                                                                                                              | `{X:0 Y:0 Z:0}`                                                  |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                 |

<!--CoordinateRadiusPairs-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | CoordinateRadiusPairs                                                                                                                           |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :---------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[CoordinateRadiusPairs:Coordinates, Radius]`                                                                                                 |
| Description:                                                                                                                                                                                   | This tag allows for defining more zone centers, with their associated radii. This only supports world coordinates. For planet-relative setups use `PlanetCoordinateRadiusPairs`. |
| Allowed Values:                                                                                                                                                                                | Vector3D Coordinates<br />eg: `{X:0 Y:0 Z:0}`<br />Double Radius<br />eg: `1000`                                                            |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                                         |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                                                                                             |

<!--PlanetCoordinateRadiusPairs-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | PlanetCoordinateRadiusPairs |
| :--- | :--- |
| Tag Format: | `[PlanetCoordinateRadiusPairs:Direction, HeightOffset, Radius]` |
| Description: | This tag allows for defining more zone centers relative to the planet, with their associated radii. It is the planet-relative version of `CoordinateRadiusPairs` and works like the `Direction` and `HeightOffset` tags: the center of each sphere is the surface location nearest to its direction from the planet center, moved by its height offset along that direction. The spheres are added to the zone's other spheres. This tag only takes effect if `PlanetaryZone` is `true` and `PlanetName` is not empty; otherwise the entries are ignored and a warning is written to the MES log.<br />Use the `/MES.Info.GetLocationMatrix` chat command to get a ready-made line for your current player position. Persistent zones that already exist in a world need `/MES.Debug.ResetZones` before changes to this tag take effect. |
| Allowed Values: | Vector3D Direction<br />eg: `{X:0 Y:1 Z:0}`<br />Double Height Offset (can be negative)<br />eg: `250`<br />Double Radius<br />eg: `1000` |
| Default Value(s): | `N/A` |
| Multiple Tag Allowed: | Yes |

<!--Radius-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | Radius                                                                    |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[Radius:Value]`                                                        |
| Description:                                                                                                                                                                                   | This tag determines the radius distance from the Zone center coordinates. |
| Allowed Values:                                                                                                                                                                                | Any Number Greater Than`0`                                              |
| Default Value(s):                                                                                                                                                                              | `0`                                                                     |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                        |

<!--PlanetaryZone-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | PlanetaryZone                                                                                       |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[PlanetaryZone:Value]`                                                                           |
| Description:                                                                                                                                                                                   | This tag determines if a zone should be dynamically calculated based on provided planetary details. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                       |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                           |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                  |

<!--PlanetName-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | PlanetName                                                                   |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[PlanetName:Value]`                                                       |
| Description:                                                                                                                                                                                   | This tag determines the name of the planet that the Zone will be created on. |
| Allowed Values:                                                                                                                                                                                | Any Planet Name                                                              |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                      |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                           |

<!--Direction-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | Direction                                                                                                                                                                                                                                                                                                                                                                                                                               |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[Direction:Value]`                                                                                                                                                                                                                                                                                                                                                                                                                   |
| Description:                                                                                                                                                                                   | This tag determines the direction from the center of the planet that the Zone is created at. If a direction is provided, then the Zone center will be at the surface location nearest to the direction provided. If no direction is provided, then the center of the planet is instead used for the Zone center.<br />Use the `/MES.Info.GetLocationMatrix` chat command to get the direction vector at your current player position. |
| Allowed Values:                                                                                                                                                                                | Vector3D Coordinates<br />eg: `{X:0 Y:0 Z:0}`                                                                                                                                                                                                                                                                                                                                                                                         |
| Default Value(s):                                                                                                                                                                              | `{X:0 Y:0 Z:0}`                                                                                                                                                                                                                                                                                                                                                                                                                       |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                                                                                                                                                                                                                                                                                                                                                      |

<!--HeightOffset-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | HeightOffset                                                                                                                                                                                                         |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[HeightOffset:Value]`                                                                                                                                                                                             |
| Description:                                                                                                                                                                                   | This tag determines the height offset from the planet surface if a`Direction` tag is provided.<br />Use the `/MES.Info.GetLocationMatrix` chat command to get the height offset at your current player position. |
| Allowed Values:                                                                                                                                                                                | Any Number                                                                                                                                                                                                           |
| Default Value(s):                                                                                                                                                                              | `0`                                                                                                                                                                                                                |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                                                                                                                                   |

<!--ScaleZoneRadiusWithPlanet NOT YET-->

<!--IntendedPlanetSize NOT YET-->

<!--UseAllowedFactions-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseAllowedFactions                                                                                     |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseAllowedFactions:Value]`                                                                         |
| Description:                                                                                                                                                                                   | This tag determines if the Zone should only allow encounters from certain factions to spawn within it. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                          |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                              |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                     |

<!--AllowedFactions-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | AllowedFactions                                                                                                    |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[AllowedFactions:Value]`                                                                                        |
| Description:                                                                                                                                                                                   | This tag determines the Factions that are allowed to spawn within the Zone if using the`UseAllowedFactions` tag. |
| Allowed Values:                                                                                                                                                                                | Any Faction Tag                                                                                                    |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                            |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                                                                |

<!--UseRestrictedFactions-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseRestrictedFactions                                                                                 |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :---------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseRestrictedFactions:Value]`                                                                     |
| Description:                                                                                                                                                                                   | This tag determines if the Zone should not allow encounters from certain factions to spawn within it. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                         |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                             |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                    |

<!--RestrictedFactions-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | RestrictedFactions                                                                                                        |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[RestrictedFactions:Value]`                                                                                            |
| Description:                                                                                                                                                                                   | This tag determines the Factions that are not allowed to spawn within the Zone if using the`UseRestrictedFactions` tag. |
| Allowed Values:                                                                                                                                                                                | Any Faction Tag                                                                                                           |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                   |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                                                                       |

<!--UseAllowedSpawnGroups-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseAllowedSpawnGroups                                                                                    |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseAllowedSpawnGroups:Value]`                                                                        |
| Description:                                                                                                                                                                                   | This tag determines if only a list of specific SpawnGroups should only be allowed to spawn in this Zone. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                            |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                                |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                       |

<!--AllowedSpawnGroups-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | AllowedSpawnGroups                                                           |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[AllowedSpawnGroups:Value]`                                               |
| Description:                                                                                                                                                                                   | This tag determines which SpawnGroups are allowed to spawn inside this Zone. |
| Allowed Values:                                                                                                                                                                                | Any SpawnGroup SubtypeID                                                     |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                      |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                          |

<!--UseRestrictedSpawnGroups-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseRestrictedSpawnGroups                                                                      |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseRestrictedSpawnGroups:Value]`                                                          |
| Description:                                                                                                                                                                                   | This tag determines if certain SpawnGroups should not be allowed to spawn while in this Zone. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                 |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                     |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                            |

<!--RestrictedSpawnGroups-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | RestrictedSpawnGroups                                                            |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[RestrictedSpawnGroups:Value]`                                                |
| Description:                                                                                                                                                                                   | This tag determines which SpawnGroups are not allowed to spawn inside this Zone. |
| Allowed Values:                                                                                                                                                                                | Any SpawnGroup SubtypeID                                                         |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                          |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                              |

<!--UseAllowedModIDs-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseAllowedModIDs                                                                                                                                                                                                                                                      |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseAllowedModIDs:Value]`                                                                                                                                                                                                                                          |
| Description:                                                                                                                                                                                   | When`true`, only SpawnGroups from mods listed in `AllowedModIDs` may spawn **while the spawn position is inside this zone**. This does not prevent those mods from spawning outside the zone. Note: this feature is only available for Steam workshop mods. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                                                                                                                                                                                         |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                                                                                                                                                                                             |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                                                                                                                                                                                    |

<!--AllowedModIDs-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | AllowedModIDs                                                                                                                                                                                                                |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[AllowedModIDs:Value]`                                                                                                                                                                                                    |
| Description:                                                                                                                                                                                   | Workshop mod published file IDs allowed to spawn inside this zone when`UseAllowedModIDs` is `true`. Multiple tags or comma-separated values are supported. Note: this feature is only available for Steam workshop mods. |
| Allowed Values:                                                                                                                                                                                | Any workshop mod published file ID (`ulong`)                                                                                                                                                                               |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                                                                                                                      |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                                                                                                                                                                          |

<!--UseRestrictedModIDs-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseRestrictedModIDs                                                                                                                                                                                                                                                                                                                   |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[UseRestrictedModIDs:Value]`                                                                                                                                                                                                                                                                                                       |
| Description:                                                                                                                                                                                   | When`true`, SpawnGroups from mods listed in `RestrictedModIDs` are blocked **while the spawn position is inside this zone**. This does not block those mods outside the zone. If a mod is both allowed and restricted at the same position, restriction wins. Note: this feature is only available for Steam workshop mods. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                                                                                                                                                                                                                                                                         |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                                                                                                                                                                                                                                                             |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                                                                                                                                                                                                                                                                    |

<!--RestrictedModIDs-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | RestrictedModIDs                                                                                                                                                                                                                     |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[RestrictedModIDs:Value]`                                                                                                                                                                                                         |
| Description:                                                                                                                                                                                   | Workshop mod published file IDs blocked from spawning inside this zone when`UseRestrictedModIDs` is `true`. Multiple tags or comma-separated values are supported. Note: this feature is only available for Steam workshop mods. |
| Allowed Values:                                                                                                                                                                                | Any workshop mod published file ID (`ulong`)                                                                                                                                                                                       |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                                                                                                                              |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                                                                                                                                                                                  |

<!--UseZoneAnnounce-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseZoneAnnounce                                                                          |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseZoneAnnounce:Value]`                                                              |
| Description:                                                                                                                                                                                   | This tag determines if players should receive an alert if they enter or leave this Zone. |
| Allowed Values:                                                                                                                                                                                | `truefalse`                                                                            |
| Default Value(s):                                                                                                                                                                              | `false`                                                                                |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                                       |

<!--ZoneEnterAnnounce-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | ZoneEnterAnnounce                                                               |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[ZoneEnterAnnounce:Value]`                                                   |
| Description:                                                                                                                                                                                   | This tag determines the message players will receive when they enter this Zone. |
| Allowed Values:                                                                                                                                                                                | Any Message                                                                     |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                         |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                              |

<!--ZoneLeaveAnnounce-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | ZoneLeaveAnnounce                                                               |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------ |
| Tag Format:                                                                                                                                                                                    | `[ZoneLeaveAnnounce:Value]`                                                   |
| Description:                                                                                                                                                                                   | This tag determines the message players will receive when they leave this Zone. |
| Allowed Values:                                                                                                                                                                                | Any Message                                                                     |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                         |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                              |

<!-- RequiredSandboxBool -->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | RequiredSandboxBool                                                                                                    |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :--------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[RequiredSandboxBool:Value]`                                                                                        |
| Description:                                                                                                                                                                                   | This tag allows you to specify the name of a Sandbox Boolean that must be`true` in order for this zone to be Active. |
| Allowed Value(s):                                                                                                                                                                              | Any Sandbox Boolean Name                                                                                               |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                |
| Multiple Tags Allowed:                                                                                                                                                                         | No                                                                                                                     |

<!-- RequiredFalseSandboxBool -->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | RequiredFalseSandboxBool                                                                                                |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :---------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[RequiredFalseSandboxBool:Value]`                                                                                    |
| Description:                                                                                                                                                                                   | This tag allows you to specify the name of a Sandbox Boolean that must be`false` in order for this zone to be Active. |
| Allowed Value(s):                                                                                                                                                                              | Any Sandbox Boolean Name                                                                                                |
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                 |
| Multiple Tags Allowed:                                                                                                                                                                         | No                                                                                                                      |

<!--UseZoneWeather-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | UseZoneWeather           |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------- |
| Tag Format:                                                                                                                                                                                    | `[UseZoneWeather:Value]` |
| Description:                                                                                                                                                                                   |Whether zones should spawn weather within their bounds or not. Overrides any weather defined for the planet as a whole and only works on planets.|
| Allowed Values:                                                                                                                                                                                | `true`<br>`false`        |
| Default Value(s):                                                                                                                                                                              | `false`                  |
| Multiple Tag Allowed:                                                                                                                                                                          | No                       |

<!--ZoneDefaultWeather-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | ZoneDefaultWeather               |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[ZoneDefaultWeather:Value]`     |
| Description:                                                                                                                                                                                   |The Subtype ID of the weather this zone should spawn by default.|
| Allowed Values:                                                                                                                                                                                | Any Weather SubtypeId<br>`Clear` |
| Default Value(s):                                                                                                                                                                              | `Clear`                          |
| Multiple Tag Allowed:                                                                                                                                                                          | No                               |

<!--ZoneWeathers-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | ZoneWeathers                                                                                                                                                                                                                           |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[ZoneWeathers:SubtypeId, Weight, MinLength, MaxLength]`                                                                                                                                                                               |
| Description:                                                                                                                                                                                   |The Subtype ID of one of the weathers to switch between, the weight (controlling how often this weather is picked among the weathers defined here), MinLength and MaxLength for how long the weather should persist in seconds.|
| Allowed Values:                                                                                                                                                                                | `SubtypeId`: Any Weather SubtypeId or `Clear`<br>`Weight`: Any Integer Greater Than `0`<br>`MinLength`: Any Integer Greater Than or Equal To `34`<br>`MaxLength`: Any Integer Greater Than or Equal To `MinLength`|
| Default Value(s):                                                                                                                                                                              | `N/A`                                                                                                                                                                                                                                  |
| Multiple Tag Allowed:                                                                                                                                                                          | Yes                                                                                                                                                                                                                                    |

<!--ZoneWeatherFrequencyMin-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | ZoneWeatherFrequencyMin                             |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[ZoneWeatherFrequencyMin:Value]`                   |
| Description:                                                                                                                                                                                   |How frequently, at minimum, the weather should switch to a new one in this zone (in seconds).|
| Allowed Values:                                                                                                                                                                                | Any Integer Greater Than or Equal To `34`|
| Default Value(s):                                                                                                                                                                              | `900`                                               |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                  |

<!--ZoneWeatherFrequencyMax-->

| Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | ZoneWeatherFrequencyMax                                                  |
| :--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | :----------------------------------------------------------------------- |
| Tag Format:                                                                                                                                                                                    | `[ZoneWeatherFrequencyMax:Value]`                                        |
| Description:                                                                                                                                                                                   |How frequently, at maximum, the weather should switch to a new one in this zone (in seconds).|
| Allowed Values:                                                                                                                                                                                | Any Integer Greater Than or Equal To `ZoneWeatherFrequencyMin`|
| Default Value(s):                                                                                                                                                                              | `1500`                                                                   |
| Multiple Tag Allowed:                                                                                                                                                                          | No                                                                       |

<!--FlashZoneRadius NOT YET-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->

<!--XXX-->
