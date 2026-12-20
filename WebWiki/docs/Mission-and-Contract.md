# Missions & Contracts

MES has support for contract creation through its mission system. Think of missions like an additional layer of information defined in MES logic that is used to extend the capability of vanilla contracts defined in SBC. That being said, the only thing that MES missions use that is not defined in them, is generally the header and mission icon, which are defined as icons in the contract definition.

## General
Missions are used to create contracts. The information defined in them is used once at contract creation - afterwards it is no longer referenced. A contract instance is always restricted to a single player, but multiple matching contracts can be created from the same profile and then assigned to other players - and the result of the mission can be synchronized within MES logic. But it is important to remember that they are separate instances of the same contract - not the same contract.

## Contract Types
Due to limitations in the game's ModAPI, the only two contract types it made sense to directly integrate into MES was Custom - not used in vanilla contracts and essentially leaves logic entirely to the modder - and Acquisition contracts. But even with Acquisition contracts, we have no ability to define custom contract icons or headers, and cannot change the mission title / name. While all of that can be done for Custom contracts, it's not possible to display the item in question on the contracts screen.

## Structure
MES contract logic runs on Events, Event Conditions and Eevent Actions - but special versions of them: Since every created contract is its own instance, the logic also needs to be instanced. As a result, MES contract logic runs on versions of them called Event Template, Event Condition Template, Event Action Template and Event TemplateGroup (Trigger Group equivalents).

### Mission Profile
The mission profile defines all the custom styling and logic hooks for MES logic for a contract. It also contains some general settings on how to treat a contract. It references `[InstanceEventGroupId:EventTemplateGroupId]` which contains all of the contract logic handled within MES. This is the logic that is, as described above, instanced.

* [Mission Profile main page](Mission-Profile.md)

### Event TemplateGroup
These are essentially TriggerGroups but for Event Templates instead of Triggers. All of your instanced logic must be referenced here.
An example:
```xml

<?xml version="1.0"?>
<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
  <EntityComponents>
      <EntityComponent xsi:type="MyObjectBuilder_InventoryComponentDefinition">
      <Id>
        <TypeId>Inventory</TypeId>
        <SubtypeId>GFA_MissionLibrary_GoTo_EventTemplateGroup</SubtypeId>
      </Id>
      <Description>
        [MES Event TemplateGroup]

        [TemplateEventIds:GFA_MissionLibrary_GoTo_EventTemplate_Init]

        [TemplateEventIds:GFA_MissionLibrary_GoTo_EventTemplate_Abandoned]

        [TemplateEventIds:GFA_MissionLibrary_GoTo_EventTemplate_Failed]
        [TemplateEventIds:GFA_MissionLibrary_GoTo_EventTemplate_Failed_FromBool]

        [TemplateEventIds:GFA_MissionLibrary_GoTo_EventTemplate_Success]
      </Description>
    </EntityComponent>

  </EntityComponents>
</Definitions>
```
### Event Template
These support the exact same tags as Events, but use the header `[MES Event Template]`.

* [Event Profile overview](Event.md)

### Event Condition Template
These support the exact same tags as Event Conditions, but use the header `[MES Event Condition Template]`.

* [Event Condition Profile overview](Event-Conditions.md)

### Event Action Template
These support the exact same tags as Event Actions, but use the header `[MES Event Action Template]`.

* [Event Action Profile overview](Event-Action.md)

## Variables

### ReplaceKeys & ReplaceValues
These are a type of variable and value defintion that is only used to transfer data into contract instances. The keys and values defined here cannot be read anywhere outside of the instance of this contract, so their naming can be more generalized without danger of overwriting other such variables. Reference ReplaceKeys inside of TemplateGroups as you would any other variable.

### Instance Variables
The instance variable contains the unique instance identification that the TemplateGroup's logic is running. It can be referenced like so: `{InstanceId}`. Use it within TemplateGroups in order to trigger tags specific to the instance. For example by listing `[Tags:MyTag@{InstanceId}]` in the Event Template. There are two tags which are provided from the side of MES that you can hook logic to: `Abandoned@{InstanceId}` and `Failed@{InstanceId}`. Event Templates hooked to those tags will trigger when the contract has been abandoned or failed by the player.

Additionally, MES will tag players in a contract with `LeadPlayer@{InstanceId}` as well as `@{InstanceId}`, so you can restrict Player Condition checks to players with those tags via `[AddPlayerConditionPlayerTags:true]`and `[AddIncludedPlayerTags:@{InstanceId}]`.

### Others
* `{ContractId}` - Equivalent to `{InstanceId}`.
* `{ContractBlockLocation}` - The world coordinates of the contract block hosting this contract.
* `{ContractBlockFaction}`- The faction tag of the faction the contract block belongs to.
* `{Faction}`- The faction tag of the faction the contract has been issued by.
