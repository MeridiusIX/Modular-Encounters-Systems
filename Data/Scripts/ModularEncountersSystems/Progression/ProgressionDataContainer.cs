using ModularEncountersSystems.Configuration;
using ProtoBuf;
using Sandbox.Game;
using System;
using System.Collections.Generic;
using System.Text;

namespace ModularEncountersSystems.Progression
{
    //Not Synced, unlike ProgressionContainer
    [ProtoContract]
    public class ProgressionDataContainer
    {
        //Identity Info
        [ProtoMember(1)] public ulong SteamId;
        [ProtoMember(2)] public long IdentityId;
        [ProtoMember(3)] public string LastRespawnShipName;
        [ProtoMember(4)] public List<string> Tags;
        [ProtoMember(5)] public RouteNavVisualization RouteNavVisualization;

        public ProgressionDataContainer()
        {
            IdentityId = 0;
            SteamId = 0;
            LastRespawnShipName = "";
            Tags = new List<string>();

            RouteNavVisualization = new RouteNavVisualization();
        }
    }

    [ProtoContract]
    public class RouteNavVisualization
    {
        [ProtoMember(1)] public bool RouteNavNodesVisualized = false;
        [ProtoMember(2)] public Dictionary<string, string> Nodes = new Dictionary<string, string>();
        [ProtoMember(3)] public bool RouteNavRoutesVisualized = false;
        [ProtoMember(4)] public Dictionary<string, List<string>> Routes = new Dictionary<string, List<string>>();
    }
}