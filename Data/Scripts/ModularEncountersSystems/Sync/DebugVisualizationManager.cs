using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Tasks;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using System.Collections.Generic;
using System.Linq;
using VRage.Game;
using VRage.Game.Entity;
using VRage.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.Sync
{
    public static class DebugVisualizationManager
    {
        public static void SendSignal(SignalMode type, bool enabled, PlayerEntity player)
        {
            var signal = new DebugVisualizationSignal()
            {
                Mode = type,
                Enabled = enabled,
            };

            var syncData = new SyncContainer(signal);
            SyncManager.SendSyncMesage(syncData, player.Player.SteamUserId);
        }

        public static void ClientReceiveSignal(DebugVisualizationSignal signal)
        {
            var player = PlayerManager.GetPlayerWithIdentityId(MyAPIGateway.Session.Player.IdentityId);

            if (signal.Mode == SignalMode.RouteNavigation)
            {
                if (!TaskProcessor.Tasks.Any(t => t is RouteNavigationVisualizer && t.Valid()))
                    TaskProcessor.Tasks.Add(new RouteNavigationVisualizer(player));
            }
        }
    }
}
