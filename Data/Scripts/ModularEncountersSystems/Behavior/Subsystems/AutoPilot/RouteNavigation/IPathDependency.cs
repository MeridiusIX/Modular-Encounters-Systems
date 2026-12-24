namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public interface IPathDependency
    {
        void RegisterPath(ShortestPath path);
        void UnregisterPath(ShortestPath path);
    }
}