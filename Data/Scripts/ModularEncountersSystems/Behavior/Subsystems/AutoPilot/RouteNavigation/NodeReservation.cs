using System;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class NodeReservation
    {
        private const double TimeoutSeconds = 120;

        public readonly Node Node;
        public readonly IBehavior Behavior;
        public readonly bool Priority;

        public DateTime? GrantedTime;
        public DateTime? LeavingTime;
        public bool Arrived;

        // Encounters that are already at the node go first, since nobody else can use it before they leave.
        public int Rank
        {
            get { return Arrived ? 0 : Priority ? 1 : 2; }
        }

        public NodeReservation(Node node, IBehavior behavior, bool priority, bool arrived)
        {
            Node = node;
            Behavior = behavior;
            Priority = priority;
            Arrived = arrived;
        }

        /// <summary>
        /// Encounters lose a node if they take too long to arrive or to leave, but not while they stay there.
        /// </summary>
        public bool HasTimedOut(DateTime now)
        {
            DateTime? start = LeavingTime ?? (Arrived ? null : GrantedTime);
            return start.HasValue && (now - start.Value).TotalSeconds > TimeoutSeconds;
        }
    }
}
