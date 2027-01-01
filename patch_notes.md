# Update 2.78.00
* Added new Core Behavior: Route Navigation:
    * Lets a modder create a network of nodes and routes in a world, then add it to their encounter mod.
    * Encounters can then navigate this network to get to destination nodes.
    * Exhaustive overview available on discord, wiki has been updated with Actions, Event Actions, Conditions, Spawn Conditions, Autopilot Profile tags, etc.
* Added new tag variable handling:
    * Now supports custom "patterns" defined in mods.
        * Defined in new Data\TextComponentCollections\YourKey.xml in mods.
        * See file format within MES as reference: [MES GitHub TextComponentCollections](https://github.com/MeridiusIX/Modular-Encounters-Systems/tree/master/Data/TextComponentCollections)
    * Valid Formats are:
        * {Pattern.YourKey}
        * {NPC.SpawnGroupName}, {NPC.SpawnGroupNameTruncated}, {NPC.Faction}, {NPC.EventInstanceId}, {NPC.CustomVariablesName}, {NPC.Position}
        * {RouteNav.ClosestNodeId}, {RouteNav.RandomNodeId}, {RouteNav.DestinationNodeId}, {RouteNav.NextDestinationNodeId}
        * {CustomString.YourStringName}
        * {CustomCounterVariable.YourCountersVariableName}
        * {CustomVector3D.YourVector3DName}
        * {SandboxVariable.YourSandboxVariableName}
    * Wiki documentation available here: [Variables](https://meridiusix.github.io/Modular-Encounters-Systems/Variables/)
* Added Bot Dialogue Interaction:
    * Lets you define DialogueBanks for bots, and active cue IDs which they will use to respond if the player interacts with them.
    * Actions: [ChangeBotInteractionActiveCueId:bool], [BotInteractionActiveCueId:string]
    * Bot Spawner Profile: [InteractionDialogueBank:string], [InteractionActiveDialogueCueId:string], [InteractionPlayerConditionIds:string]
* Added [#487](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/487): Zone Profile tag [PlanetCoordinateRadiusPairs:Vector3D, double, double] to define multiple points of origins for single zones, but tied to the planet's location. Thanks to Jasper for the PR!
* Added Action [BotSpawnBlockNameOverrides:string] allowing you to define specific blocks by name into which bots should spawn.
* Added Manipulation tags [RecolorHuesFrom:double], [RecolorHuesTo:double] to swap the hue of blocks which are painted a specific hue (e.g. blue to green, without changing saturation or value).
* Fixed [#509](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/509): Drone Encounters did not respect their Timeout settings in the Admin Config. Thanks to adepaolo for the PR!
* Fixed [#506](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/506): Fix static encounters reporting as spawning successfully when they did not. Thanks to Mike Dude for the PR!
* Fixed [#399](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/399): Random waypoint altitude ignored water surface while other code did not. New tag: [IgnoreWater:bool]. Thanks to Villanor for the PR!
* Fixed [#283](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/283): When two planets were close, MES would not always recognize the closest one. Thanks to Koruzarius for the PR!
* Fixed: Zone Visualizer was displaying broken spheres.
* Fixed: Further issues with logic of Condition [MainCockpitOccupied:bool].

Don't forget that the current MES Wiki is not the GitHub one. Find the updated one here: https://meridiusix.github.io/Modular-Encounters-Systems/