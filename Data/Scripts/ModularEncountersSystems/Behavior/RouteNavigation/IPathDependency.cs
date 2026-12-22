namespace ModularEncountersSystems.Behavior
{
    public interface IPathDependency
    {
        void RegisterPath(ShortestPath path);
        void UnregisterPath(ShortestPath path);
    }
}