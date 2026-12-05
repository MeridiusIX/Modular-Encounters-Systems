# Mission Profile
The mission profile defines all the custom styling and logic hooks for MES logic for a contract. It also contains some general settings on how to treat a contract.

```xml
<?xml version="1.0"?>
<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
  <EntityComponents>

    <EntityComponent xsi:type="MyObjectBuilder_InventoryComponentDefinition">
      <Id>
        <TypeId>Inventory</TypeId>
        <SubtypeId>GFA_ANS_MainPlot_1_Mission</SubtypeId>
      </Id>
      <Description>
        [MES Mission]

        [Title:Survey Surroundings]
        [Description:Please do this, thanks.]

        [ContractSubtypeId:GFA_ANS_MainPlot_1_Contract]

        [OverrideFaction:CIV]
        [Exclusive:true]
        [PreventAbandon:true]

        [PersistantEventConditionIds:GFA_ANS_MainPlot_1_EventCondition_StartRequirements]

        [InstanceEventGroupId:GFA_MissionLibrary_GoTo_TemplateGroup]

        [ReplaceKeys:{GPSName}]
        [ReplaceValues:Reach Viewpoint]
        [ReplaceKeys:{GPSCoords}]
        [ReplaceValues:{X:2981193.04403033 Y:-995851.040699687 Z:-3819025.03470023}]
        [ReplaceKeys:{GPSColor}]
        [ReplaceValues:{X:255 Y:135 Z:0}]
        [ReplaceKeys:{GPSDistance}]
        [ReplaceValues:2]

        [ReplaceKeys:{Author}]
        [ReplaceValues:Mission Control]
        [ReplaceKeys:{AcceptedMessage}]
        [ReplaceValues:Thanks for accepting this mission!]
        [ReplaceKeys:{AbandonedMessage}]
        [ReplaceValues:Why would you abandon this mission?]
        [ReplaceKeys:{SuccessMessage}]
        [ReplaceValues:You succeeded at this mission!]

        [ReplaceKeys:{InactiveCondition}]
        [ReplaceValues:GFA_ANS_MainPlot_1_PlayerCondition_Eligible]
        [ReplaceKeys:{ActiveCondition}]
        [ReplaceValues:GFA_ANS_MainPlot_1_PlayerCondition_Ineligible]
        [ReplaceKeys:{ActiveTag}]
        [ReplaceValues:GFA_ANS_MainPlot_1_Active]

        [ReplaceKeys:{SuccessBool}]
        [ReplaceValues:GFA_ANS_MainPlot_1_Completed]
      </Description>
    </EntityComponent>

  </EntityComponents>
</Definitions>
```

<!--ContractSubtypeId-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|ContractSubtypeId|
|:----|:----|
|Tag Format:|`[ContractSubtypeId:Value]`|
|Description:|This tag specifies the type of bot that will be spawned.|
|Allowed Values:|The SubtypeId of a contract definition. If `[MissionType:Value]` is Custom, the first icon defined for the contract definition will be the mission icon, and the second icon defined will be the header.|
|Multiple Tag Allowed:|No|

<!--Tags-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Tags|
|:----|:----|
|Tag Format:|`[Tags:Value]`|
|Description:|This tag specifies the type of bot that will be spawned.|
|Allowed Values:|The tags associated with the contract. These are passed to the function defined in `[CustomApiMapping:Value]`.|
|Multiple Tag Allowed:|Yes|

<!--Title-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Title|
|:----|:----|
|Tag Format:|`[Title:Value]`|
|Description:|The title of the contract. Only applicable to `[MissionType:Custom]`.|
|Allowed Values:|Any text.|
|Multiple Tag Allowed:|No|

<!--Description-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Description|
|:----|:----|
|Tag Format:|`[Description:Value]`|
|Description:|The description of the contract.|
|Allowed Values:|Any text.|
|Multiple Tag Allowed:|No|

<!--Reward-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Reward|
|:----|:----|
|Tag Format:|`[Reward:Value]`|
|Description:|The reward of the contract in credits. It is issued to the Lead Player only.|
|Allowed Values:|Any number, can be negative.|
|Multiple Tag Allowed:|No|

<!--Collateral-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Collateral|
|:----|:----|
|Tag Format:|`[Collateral:Value]`|
|Description:|The collateral of the contract in credits.|
|Allowed Values:|Any number, can be negative.|
|Multiple Tag Allowed:|No|

<!--ReputationReward-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|ReputationReward|
|:----|:----|
|Tag Format:|`[ReputationReward:Value]`|
|Description:|The reputation reward of the contract. It is issued to all participating players individually.|
|Allowed Values:|Any positive number.|
|Multiple Tag Allowed:|No|

<!--FailReputationPrice-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|FailReputationPrice|
|:----|:----|
|Tag Format:|`[FailReputationPrice:Value]`|
|Description:|The reputation that is subtracted if the contract is failed.|
|Allowed Values:|Any positive number.|
|Multiple Tag Allowed:|No|

<!--Duration-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Duration|
|:----|:----|
|Tag Format:|`[Duration:Value]`|
|Description:|The duration of the contract in minutes.|
|Allowed Values:|Any positive number.|
|Multiple Tag Allowed:|No|

<!--ReplaceKeys-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|ReplaceKeys|
|:----|:----|
|Tag Format:|`[ReplaceKeys:Value]`|
|Description:|These are pieces of text which are replaced by the cooresponding `[ReplaceValues:Value]` in the contract's TemplateGroup. Recommend using `{Variablename}` syntax.|
|Allowed Values:|Any text|
|Multiple Tag Allowed:|Yes|

<!--ReplaceValues-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|ReplaceValues|
|:----|:----|
|Tag Format:|`[ReplaceValues:Value]`|
|Description:|These define the text that the variable / key defined in the corresponding `[ReplaceKeys:Value]` in the TemplateGroup are replaced by.|
|Allowed Values:|Any text|
|Multiple Tag Allowed:|Yes|

<!--ReplacePairs-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|ReplacePairs|
|:----|:----|
|Tag Format:|`[ReplacePairs:Key,Value]`|
|Description:|These are an alternative, shortened way to represent `[ReplaceKeys:Value]`and `[ReplaceValues]` pairs. They work exactly the same.|
|Allowed Values:|Any text|
|Multiple Tag Allowed:|Yes|

<!--MissionType-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|MissionType|
|:----|:----|
|Tag Format:|`[MissionType:Value]`|
|Description:|The type of the contract. Anything but `Custom` comes with predefined logic.|
|Allowed Values:|`Custom`<br/>`Acquisition`|
|Multiple Tag Allowed:|No|

<!--OverrideFaction-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|OverrideFaction|
|:----|:----|
|Tag Format:|`[OverrideFaction:Value]`|
|Description:|If the contract should not be issued by the faction the contract block belongs to, an override can be defined here.|
|Allowed Values:|Any valid faction tag.|
|Multiple Tag Allowed:|No|

<!--StoreProfileId-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|StoreProfileId|
|:----|:----|
|Tag Format:|`[StoreProfileId:Value]`|
|Description:|The Store Profile SubtypeId defined here supplies the information on the items that a contract asks the player to deliver in `Acquisition`-type contracts.|
|Allowed Values:|A valid Store Profile SubtypeId.|
|Multiple Tag Allowed:|No|

<!--PersistentEventConditionIds-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|PersistentEventConditionIds|
|:----|:----|
|Tag Format:|`[PersistentEventConditionIds:Value]`|
|Description:|The SubtypeId of the Event Condition definition which decides whether the contract can be accepted. Not affected by `[UseAnyPassingEventCondition:Value]`.|
|Allowed Values:|Any Event Condition SubtypeId|
|Multiple Tag Allowed:|Yes|

<!--UseAnyPassingEventCondition-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|UseAnyPassingEventCondition|
|:----|:----|
|Tag Format:|`[UseAnyPassingEventCondition:Value]`|
|Description:|If any of the listed event condition profiles in `[EventConditionIds:Value]` pass, the contract can be accepted.|
|Allowed Values:|`true`<br/>`false`|
|Multiple Tag Allowed:|No|

<!--EventConditionIds-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|EventConditionIds|
|:----|:----|
|Tag Format:|`[EventConditionIds:Value]`|
|Description:|The SubtypeId of the Event Condition definition which decides whether the contract can be accepted / offered. If `[UseAnyPassingEventCondition:true]`, only a single one of the defined Event Condition Ids has to be true for this check to pass. If `[UseAnyPassingEventCondition:false]` (or not defined), all of them have to pass.|
|Allowed Values:|Any Event Condition SubtypeId|
|Multiple Tag Allowed:|Yes|

<!--LeadPlayerConditionIds-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|LeadPlayerConditionIds|
|:----|:----|
|Tag Format:|`[LeadPlayerConditionIds:Value]`|
|Description:|The Player Conditions the player who accepts the contract has to pass for the contract to be come active.|
|Allowed Values:|Any Player Condition SubtypeId|
|Multiple Tag Allowed:|Yes|

<!--PlayerConditionIds-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|PlayerConditionIds|
|:----|:----|
|Tag Format:|`[PlayerConditionIds:Value]`|
|Description:|The Player Conditions that players within 400m, and of the same faction as the Lead Player, have to pass to also be considered as part of the contract.<br/>Note that currently any non-leading player will not see the contract in their active contracts, but will receive the reward if the contract is completed.|
|Allowed Values:|Any Player Condition SubtypeId|
|Multiple Tag Allowed:|Yes|

<!--InstanceEventGroupId-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|InstanceEventGroupId|
|:----|:----|
|Tag Format:|`[InstanceEventGroupId:Value]`|
|Description:|The SubtypeId of the Event Template Group whose logic will be instanced for this contract.|
|Allowed Values:|Any Event Template Group|
|Multiple Tag Allowed:|No|

<!--SoloMission-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|SoloMission|
|:----|:----|
|Tag Format:|`[SoloMission:Value]`|
|Description:|If a player accepts a contract, other players who are in the same faction and within `[SharedMissionPlayerRange:Value]` are also issued this contract - unless SoloMission is set to `false`.|
|Allowed Values:|`true`<br/>`false`|
|Multiple Tag Allowed:|No|

<!--SharedMissionPlayerRange-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|SharedMissionPlayerRange|
|:----|:----|
|Tag Format:|`[SharedMissionPlayerRange:Value]`|
|Description:|If `[SoloMission:false]`, this tag defines how far away (in meters) other players in the same faction as the player accepting the contract can be to also be considered part of the same contract.|
|Allowed Values:|Any positive number, `-1` to match all players of the Lead Player's faction.|
|Default Value(s):|400|
|Multiple Tag Allowed:|No|

<!--Exclusive-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|Exclusive|
|:----|:----|
|Tag Format:|`[Exclusive:Value]`|
|Description:|Only one instance of this contract can be offered in a world at a time. When a new contract with this set is added to a contract block, it is removed from all other contract blocks in the world.|
|Allowed Values:|`true`<br/>`false`|
|Multiple Tag Allowed:|No|

<!--PreventAbandon-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|PreventAbandon|
|:----|:----|
|Tag Format:|`[PreventAbandon:Value]`|
|Description:|Re-issues the contract to the player immediately if they abandon it, effectively preventing it from being abandoned.|
|Allowed Values:|`true`<br/>`false`|
|Multiple Tag Allowed:|No|

<!--CustomApiMapping-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|CustomApiMapping|
|:----|:----|
|Tag Format:|`[CustomApiMapping:Value]`|
|Description:|This allows defining a C# function, which can then be used to add additional Replace Keys and Replace Values.|
|Multiple Tag Allowed:|Yes|

<!--ActivateBooleanNameOnSucces-->
|Tag:&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;|ActivateBooleanNameOnSucces|
|:----|:----|
|Tag Format:|`[ActivateBooleanNameOnSucces:Value]`|
|Description:|The Sandbox Boolean that should be set to `true` if the contract has successfully been completed.|
|Allowed Values:|Any Sandbox Boolean name|
|Multiple Tag Allowed:|No|
