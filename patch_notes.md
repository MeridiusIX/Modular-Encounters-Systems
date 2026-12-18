# Update 2.77.01
* Added Bot Interactions. In Bot Spawner Profiles, define BlockInteractionType:Contract/Store/ATM/Services, InteractionBlockId:Type/Subtype & InteractionBlockName:string and / or InteractionCommandId:string to trigger logic when a player interacts with this bot. BlockInteraction opens the screen of the block associated with the bot, Command Interaction sends out a MES command. Players can interact with a bot by targeting them with their mouse to highlight and pressing F.
* Added /MES.Info.GetStaticEncounters command to get an overview of saved (but not currently spawned) Static Encounters.
* Added logic to let any MES encounter despawn voxelmaps in their spawngroups on cleanup. Tied to SpawnCondition RemoveVoxelsIfGridRemoved:bool.
* Improved centralized more player checks to improve logic consistency.
* Fixed [#501](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/501): Grid cleanup issue with voxelmap cleanup. Thanks to Mike Dude for the PR!
* Fixed [#499](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/499): Acquisition contracts could randomly select gas as the target item (not supported). Thanks to Mike Dude for the PR!
* Fixed [#498](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/498): Potential cause for crash on dedicated server when running /MES.GESAP command. Thanks to Mike Dude for the PR!
* Fixed [#497](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/497): Issues with ChangeReputationFactionsFrom and ChangeReputationFactionsTo parsing. Thanks to Mike Dude for the PR!
* Fixed [#496](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/496): Acquisition contracts not supporting random items. Thanks to Mike Dude for the PR!
* Fixed [#492](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/492): Crash on grid split. Thanks to Mike Dude for the PR!
* Fixed [#491](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/491): Inconsistencies with threat score calculation. Thanks to Space Ace for the PR!
* Fixed [#489](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/489): Wildlife bots occasionally spawning on the wrong planets. Thanks to Space Ace for the PR!
* Fixed [#486](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/486): Done encounters ignoring MinDistanceFromOtherEntities. Thanks to Mike Dude for the PR!
* Fixed [#485](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/485): Gravity Cargo ships would in some cases spawn underground. Thanks to Mike Dude for the PR!
* Fixed [#484](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/484): Contract Block Profile MinContracts and MaxContracts was not being respected. Thanks to Mike Dude for the PR!
* Fixed [#483](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/483): Weirdness with commands to create zones & event areas. Thanks to Mike Dude for the PR!
* Fixed [#482](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/482): Autopilot AttackRunMaxTimeTrigger was not read from profile. Thanks to Mike Dude for the PR!
* Fixed [#481](https://github.com/MeridiusIX/Modular-Encounters-Systems/pull/481): Issue with Remote Control never being registered as broken if broken during EMP. Thanks to Mike Dude for the PR!
* Fixed Mission Profile tag PreventAbandon not cleaning up the previous contract properly.

Don't forget that the current MES Wiki is not the GitHub one. Find the udpated one here: https://meridiusix.github.io/Modular-Encounters-Systems/