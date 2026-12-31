using System.Security.Cryptography.X509Certificates;
using ProtoBuf;
using VRageMath;

namespace ModularEncountersSystems.Sync
{
    public enum SignalMode
    {
        RouteNavigation,
    }

    [ProtoContract]
    public class DebugVisualizationSignal
    {
        [ProtoMember(1)] public SignalMode Mode;
        [ProtoMember(2)] public bool Enabled;

        public DebugVisualizationSignal()
        {
            Mode = SignalMode.RouteNavigation;
            Enabled = false;
        }
    }

}
