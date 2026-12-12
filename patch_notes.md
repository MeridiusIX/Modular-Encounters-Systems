# Update 2.77.00
* Added support for issuing contracts to players in Actions without them having to accept them in a contract block:
    * Action [IssueMissions:bool]
    * Action [IssueMissionIds:string]
    * Action [IssueMissionLocations:vector3d]
    * Action [IssueMissionPlayerConditionIds:string]
    * Action [IssueMissionFactionTags:string]
    * Action [IssueMissionOverridePositioninPlayerCondition:bool]
    * Action [ContractBlockHostNpcGridNames:string]
* Added support for issuing contracts to players in Event Actions:
    * Action [IssueMissions:bool]
    * Action [IssueMissionIds:string]
    * Action [IssueMissionLocations:vector3d]
    * Action [IssueMissionPlayerConditionIds:string]
    * Action [IssueMissionFactionTags:string]
    * Action [IssueMissionOverridePositioninPlayerCondition:bool]
    * Action [IssueMissionHostNpcGridNames:string]
    * Action [IssueMissionHostContractBlocks:string]
* Added eligibility check for contracts that prevent a contract from being accepted from a contract block in the first place (the defined Event Conditions for the Mission Profile).
* Added Mission Profile tag [PreventAbandon:bool] which re-issues a contract immediately if it has been abandoned.
* Added Mission Profile tag [SharedMissionPlayerRange:double] to define in which range around the lead player other players should be considered as part of the contract during accept.
* Added /MES.Info.GetActiveContracts to receive an overview of all active MES contracts in the world and which players they belong to.
* Added Bot Spawn Profile tag [SpawnInMainCockpit:bool] and Conditions [CheckMainCockpitOccupied:bool] & [MainCockpitOccupied:bool].
* Added Event Conditions [PlayerNearDistanceFromCoordsCounter:string] & [PlayerNearMinDistanceFromCoordsCounter:string]
* Added Event Conditions [PlayerNearCoordsVariable:string], [CheckNpcGridInWorld:bool] & [CheckNpcGridInWorldByName:string]
* Added Zone tag [PlanetCoordinateRadiusPairs:{X:0 Y:0 Z:0},height,radius] to define additional planet-relative Zone spheres via Direction, HeightOffset and Radius. Only takes effect on zones with [PlanetaryZone:true] and a non-empty [PlanetName:].
* Added output of a ready-made [PlanetCoordinateRadiusPairs] line to /MES.Info.GetLocationMatrix.
* Improved: Significant improvements to the /MES.GESAP command to include more and better debugging information.
* Improved: Output for /MES.Info.GetGridBehavior command.
* Imprvoed: Teleport actions now supports sandbox Vector3Ds.
* Improvied: Swapped all instances of player iteration to PlayerManager to improve check consistency.
* Fixed [#476](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/476): Several improvements to prevent exploits. Thanks to Vanir for the PR!
* Fixed [#475](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/475): Several issues with setting WeaponCore weapon ranges from MES. Thanks to Mike Dude for the PR!
* Fixed [#469](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/469): Issue with mod storage always being purged from prefabs. Thanks to Mike Dude for the PR!
* Fixed MES Creature Spawner which broke last MES update and would no longer spawn AiEnabled bots.

Don't forget that the current MES Wiki is not the GitHub one. Find the udpated one here: https://meridiusix.github.io/Modular-Encounters-Systems/