using System;
using System.Collections.Generic;
using ModularEncountersSystems.Core;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Tasks;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Components;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character.Components;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Input;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;
using CollisionLayers = Sandbox.Engine.Physics.MyPhysics.CollisionLayers;

namespace ModularEncountersSystems.Watchers
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate, -5000)]
    public class BeforeHighlightsSave : MySessionComponentBase
    {
        public static event Action Triggered;

        public override MyObjectBuilder_SessionComponent GetObjectBuilder()
        {
            Triggered?.Invoke();
            return base.GetObjectBuilder();
        }
    }

    public static class BotInteractionWatcher
    {
        static BotEntity CurrentTarget;
        static List<IHitInfo> TmpHits = new List<IHitInfo>();
        static List<MyLineSegmentOverlapResult<MyEntity>> TmpLineEntities = new List<MyLineSegmentOverlapResult<MyEntity>>();

        public static void Setup()
        {
            if (MyAPIGateway.Utilities.IsDedicated)
                return;

            BeforeHighlightsSave.Triggered += BeforeHighlightsSave_Triggered;
            TaskProcessor.Tick1.Tasks += Update;
            MES_SessionCore.UnloadActions += Unload;
        }

        public static void Unload()
        {
            CurrentTarget = null;
            TmpHits = null;
            TmpLineEntities = null;
        }

        static void BeforeHighlightsSave_Triggered()
        {
            // HACK: highlights are saved to Sandbox.sbc, turn them off before they're saved, then restore them next tick.

            if (CurrentTarget != null)
                SetHighlight(CurrentTarget.Bot, false);

            MyAPIGateway.Utilities.InvokeOnGameThread(() =>
            {
                if (CurrentTarget != null)
                    SetHighlight(CurrentTarget.Bot);
            });
        }

        static void Update()
        {
            var target = FindNPCTarget();

            if (CurrentTarget != target)
            {
                if (CurrentTarget != null)
                    SetHighlight(CurrentTarget.Bot, false);

                CurrentTarget = target;

                if (CurrentTarget != null)
                    SetHighlight(CurrentTarget.Bot);
            }

            if (target != null)
            {
                var localChar = MyAPIGateway.Session.Player.Character;
                var ctrl = MyAPIGateway.Session.ControlledObject as Sandbox.Game.Entities.IMyControllableEntity; // Cannot be simplified because it would be ambiguous to SE

                bool interactOnce = MyAPIGateway.Input.IsControl(ctrl.ControlContext, MyControlsSpace.USE, MyControlStateType.NEW_PRESSED);
                if (!interactOnce && localChar.EquippedTool == null)
                    interactOnce = MyAPIGateway.Input.IsControl(ctrl.ControlContext, MyControlsSpace.PRIMARY_TOOL_ACTION, MyControlStateType.NEW_PRESSED);

                if (interactOnce)
                {
                    if (CurrentTarget.BlockInteraction != null)
                    {
                        if (!CurrentTarget.BlockInteraction.Activate(localChar.GetPosition(), 50, localChar))
                            MyAPIGateway.Utilities.ShowNotification("Failed to trigger bot block interaction.", 3000, MyFontEnum.Red);
                    }

                    if (CurrentTarget.CommandInteraction != null)
                    {
                        if (!CurrentTarget.CommandInteraction.Activate(CurrentTarget.LinkedNpc.Grid))
                            MyAPIGateway.Utilities.ShowNotification("Failed to trigger bot command interaction.", 3000, MyFontEnum.Red);
                    }

                    if (CurrentTarget.CustomFunctionInteraction != null)
                    {
                        if (!CurrentTarget.CustomFunctionInteraction.Activate())
                            MyAPIGateway.Utilities.ShowNotification("Failed to trigger bot custom function interaction.", 3000, MyFontEnum.Red);
                    }

                    if (CurrentTarget.DialogueInteraction != null)
                    {
                        if (!CurrentTarget.DialogueInteraction.Activate(CurrentTarget, CurrentTarget.LinkedNpc.Grid, CurrentTarget.LinkedNpc.Grid.Behavior?.Broadcast))
                            MyAPIGateway.Utilities.ShowNotification("Failed to trigger bot dialogue interaction.", 3000, MyFontEnum.Red);
                    }
                }
            }
        }

        static BotEntity ShouldAimAtCharacter(IMyCharacter chr)
        {
            if (chr == MyAPIGateway.Session.ControlledObject)
                return null;

            foreach (var bot in BotManager.Bots)
                if (bot.Bot == chr && bot.InteractionAvailable)
                    return bot;

            return null;
        }

        static BotEntity FindNPCTarget(double maxDistance = 2.5)
        {
            var localChar = MyAPIGateway.Session.ControlledObject as IMyCharacter; // only works when controlling said character
            if (localChar == null)
                return null;

            MyCharacterDetectorComponent gameAim;
            if (localChar.Components.TryGet(out gameAim) && gameAim.UseObject != null)
            {
                var logic = gameAim.Entity?.GameLogic?.GetAs<ReplaceUseObjectCockpit>();
                if (logic == null || !logic.ReplacedUseObject)
                {
                    // ignore blocks without replacer logic or logic that haven't replaced the useobject yet
                    return null;
                }
            }

            var headWM = localChar.GetHeadMatrix(true, true);
            Vector3D from = headWM.Translation;
            Vector3D to = from + headWM.Forward * maxDistance;

            TmpHits.Clear();
            MyAPIGateway.Physics.CastRay(from, to, TmpHits, CollisionLayers.DefaultCollisionLayer);

            double closestDist = double.MaxValue;
            BotEntity targetedBot = null;

            double closestDistAny = double.MaxValue; // used for detecting closest physical hit to not select through walls in the MyGamePruningStructure way

            foreach (var hit in TmpHits)
            {
                var ent = hit.HitEntity;
                if (ent == null || ent == localChar)
                    continue;

                closestDistAny = Math.Min(closestDistAny, hit.Fraction);

                var chr = ent as IMyCharacter;
                if (chr != null && closestDist > hit.Fraction)
                {
                    targetedBot = ShouldAimAtCharacter(chr);
                    if (targetedBot != null)
                    {
                        closestDist = hit.Fraction;
                    }
                }
            }

            TmpHits.Clear();

            if (targetedBot != null)
                return targetedBot;

            // nothing direct found, search for nearby seated characters

            closestDist = double.MaxValue;
            closestDistAny *= maxDistance; // it was fraction, change to meters
            var line = new LineD(from, to);

            TmpLineEntities.Clear();
            MyGamePruningStructure.Instance.GetTopMostEntities(ref line, TmpLineEntities, MyEntityQueryType.Both);

            foreach (var res in TmpLineEntities)
            {
                var grid = res.Element as MyCubeGrid;
                if (grid == null)
                    continue;

                foreach (var seat in grid.OccupiedBlocks)
                {
                    BotEntity pilot = ShouldAimAtCharacter(seat.Pilot);
                    if (pilot == null || pilot == null)
                        continue;

                    // not accurate at all for some reason, also reflected in the HUD marker
                    //var localBB = pilot.LocalAABB;
                    //var wm = pilot.WorldMatrix;

                    var localBB = seat.PositionComp.LocalAABB;
                    localBB.Inflate(0.1f);
                    localBB.Max.Y += 0.25f;
                    var wm = seat.PositionComp.WorldMatrixRef;

                    var obb = new MyOrientedBoundingBoxD(localBB, wm);
                    double? distToBB = obb.IntersectsOrContains(ref line);

                    if (!distToBB.HasValue)
                        continue;

                    if (distToBB.Value > closestDistAny)
                        continue;

                    if (closestDist > distToBB.Value)
                    {
                        closestDist = (float)distToBB.Value;
                        targetedBot = pilot;
                    }
                }
            }

            TmpLineEntities.Clear();

            return targetedBot;
        }

        static void SetHighlight(IMyEntity ent, bool on = true)
        {
            if (!on)
            {
                MyVisualScriptLogicProvider.SetHighlightLocal(ent.Name, thickness: -1);
                return;
            }

            var envDef = MyDefinitionManager.Static.EnvironmentDefinition;
            const int PulseTimeTicks = 120;
            MyVisualScriptLogicProvider.SetHighlightLocal(ent.Name, (int)envDef.ContourHighlightThickness, PulseTimeTicks, envDef.ContourHighlightColor);
        }
    }

    [MyEntityComponentDescriptor(typeof(MyObjectBuilder_Cockpit), false)]
    public class ReplaceUseObjectCockpit : MyGameLogicComponent
    {
        const string ReplaceUseobjectName = "cockpit";

        IMyCockpit Seat;
        MyUseObjectsComponent UseObjectsComp;

        public bool ReplacedUseObject { get; private set; } = false;
        uint DetectorId = uint.MaxValue;
        MyUseObjectsComponent.DetectorData OriginalData;

        public override void Init(MyObjectBuilder_EntityBase objectBuilder)
        {
            NeedsUpdate = MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
        }

        public override void UpdateOnceBeforeFrame()
        {
            Seat = Entity as IMyCockpit;
            if (Seat?.CubeGrid?.Physics == null)
                return;

            UseObjectsComp = Seat.Components.Get<MyUseObjectsComponentBase>() as MyUseObjectsComponent;
            if (UseObjectsComp == null)
                return;

            var internalBlock = (MyCubeBlock)Entity;
            internalBlock.OnBlockModelChange += BlockModelChanged;
            Seat.IsOccupiedChanged += OccupiedChanged;

            BlockModelChanged(null);
        }

        void BlockModelChanged(MyEntity _)
        {
            ReplacedUseObject = false;
            DetectorId = uint.MaxValue;

            if (FindDetector())
                RefreshReplace();
        }

        void OccupiedChanged(IMyCockpit _)
        {
            RefreshReplace();
        }

        bool FindDetector()
        {
            foreach (var kv in UseObjectsComp.DetectorInteractiveObjects)
            {
                if (kv.Value.DetectorName == ReplaceUseobjectName)
                {
                    DetectorId = kv.Key;
                    OriginalData = kv.Value;
                    return true;
                }
            }

            return false;
        }

        public void RefreshReplace()
        {
            if (DetectorId == uint.MaxValue && !FindDetector())
                return;

            bool replace = false;

            if (Seat.Pilot != null)
            {
                replace = true;
            }

            if (ReplacedUseObject != replace)
            {
                ReplacedUseObject = replace;
                if (replace)
                {
                    var m = Matrix.CreateTranslation(new Vector3(1e9f));
                    UseObjectsComp.DetectorInteractiveObjects[DetectorId] = new MyUseObjectsComponent.DetectorData(OriginalData.UseObject, m, OriginalData.DetectorName);
                }
                else
                {
                    UseObjectsComp.DetectorInteractiveObjects[DetectorId] = OriginalData;
                }
            }
        }
    }
}
