# Variables
Various MES tags and files support variables that allow you to input various relative information. Some of them are provided by MES itself, others you can define yourself in your MES logic. They are marked by curly brackets: `[DebugMessage:This is my SpawnGroupName: {NPC.SpawnGroupName}]` and can roughly be grouped into two kinds: Variables carrying text (as in the example) and variables carrying other information.

## Variable Types
### Variables as Text
Fundamentally, all variables can be output as text, but some can only carry text, such as `{Pattern.Key}` and `{CustomString.YourStringName}`.

#### TextComponentCollections
TextComponentCollections are XML files that carry lists of text bits MES can randomly choose from. A number of them are contained within MES itself, but mods can also add their own. They must be placed into `Data\TextComponentCollections\` and the name of the file is the key used as a variable. For example, `Data\TextComponentCollections\AnimalNouns.xml` is referenced by using `{Pattern.AnimalNouns}` in your MES logic.

* [TextComponentCollections](TextComponentCollections.md)

### Variables Containing Other Information
These variables can also be used in text, which can be useful when debugging their current value. But their main use is to dynamically change the information supplied to tags. For example, you may want your teleport action to teleport the player to a position defined in a global variable or to change the amount of credits subtracted from the player based on specific circumstances.

**Important:** Depending on where a variable is used, different variable types are available: All types except for SandboxVariables and Patterns can only be used in normal Triggers, Actions, Conditions etc. but not in Events, Event Conditions, Event Actions and so on, as they rely on information saved to the encounter itself. If there is no encounter, that information is consequently not available. Sandbox Variables and Patterns are available in both Event- and normal logic, however.

#### Variables Available Through MES
* **Patterns**
    * {Pattern.AnimalNouns}
    * {Pattern.AurebeshLetter}
    * {Pattern.AuthorityNouns}
    * {Pattern.BadAdjectives}
    * {Pattern.BadNouns}
    * {Pattern.BaddieNouns}
    * {Pattern.BirdNouns}
    * {Pattern.CivilianName}
    * {Pattern.ColorAdjectives}
    * {Pattern.ExplorerNouns}
    * {Pattern.FishNouns}
    * {Pattern.FunnyAdjectives}
    * {Pattern.FunnyNouns}
    * {Pattern.GoodAdjectives}
    * {Pattern.GoodNouns}
    * {Pattern.GreekLetter}
    * {Pattern.HopefulName}
    * {Pattern.InsectNouns}
    * {Pattern.JobNouns}
    * {Pattern.MilitaryNouns}
    * {Pattern.MinerName}
    * {Pattern.NatoLetter}
    * {Pattern.NeutralAdjectives}
    * {Pattern.NeutralNouns}
    * {Pattern.OppressorName}
    * {Pattern.RandomChar}
    * {Pattern.RandomLetter}
    * {Pattern.RandomNumber}
    * {Pattern.Surnames}
* **NPC**
    * {NPC.SpawnGroupName} - The full SpawnGroupName of the encounter.
    * {NPC.SpawnGroupNameTruncated} - The SpawnGroupName of the encounter but without `_SpawnGroup` at the end if it exists in the SpawnGroupName.
    * {NPC.Faction} - The faction tag of the encounter's faction.
    * {NPC.EventInstanceId} - The event instance ID.
    * {NPC.Position} - The current position of the encounter's Remote Control block.
* **Route Navigation**
    * {RouteNav.ClosestNodeId} - The ID of the node closest to the current position of the NPC.
    * {RouteNav.RandomNodeId} - The ID of a random, active node in the network.
    * {RouteNav.DestinationNodeId} - The current destination node ID.
    * {RouteNav.NextDestinationNodeId} - The next destination node ID.

More variables are available in certain contexts.

#### Setting Variables
The value of a variable can be set in Actions and Event Actions. Depending on the variable type, the tags differ.

**Patterns** - {Pattern.YourTextComponentCollection}
Patterns are defined in [TextComponentCollections](TextComponentCollections.md).

**CustomStrings** - {CustomString.YourStringName}

* Actions
    * [SetCustomStrings:bool]
    * [CustomStrings:string, string]
Example:
```
[SetCustomStrings:true]
[CustomStrings:MyCustomString, Hello World!]
```

**CustomCounterVariable** - {CustomCounterVariable.YourCountersVariableName}

* Actions
    * [SetCustomCountersVariables:bool]
    * [CustomCountersVariables:string, int]
Example:
```
[SetCustomCountersVariables:true]
[CustomCountersVariables:MyCustomCounter, 5]
```

**CustomVector3D** - {CustomVector3D.YourVector3DName}

* Actions
    * [SetCustomVector3Ds:bool]
    * [CustomVector3Ds:string, Vector3D]
    * [CustomVector3DsFromVariable:string, string]
Example:
```
[SetCustomVector3Ds:true]
[CustomVector3Ds:MyCustomVector, {X:0 Y:1 Z:5}]
```

**Sandbox Variable** - {SandboxVariable.YourSandboxVariableName}

* Actions
    * [SetSandboxBooleansTrue:bool]
    * [SetSandboxBooleansFalse:bool]
    * [SetSandboxStrings:bool]
    * [SandboxStrings:string, string]
    * [SetSandboxCounters:bool]
    * [SetSandboxCountersValues:string, int]
Example:
```
[SetSandboxBooleansTrue:MySandboxBoolean]
```

* Event Actions
    * [SetSandboxStrings:bool]
    * [SandboxStrings:string, string]
    * [SetSandboxVector3Ds:bool]
    * [SandboxVector3Ds:string, Vector3D]
Example:
```
[SetSandboxStrings:true]
[SandboxStrings:MySandboxString, Hello World!]
```

## Using Variables
There currently is no list or overview over which tags support variables but tags which require numbers or booleans will not support them. In some cases there are variations of those tags that do support variables though.