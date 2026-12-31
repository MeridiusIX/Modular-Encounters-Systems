using System;
using System.Collections.Generic;
using ModularEncountersSystems.Entities;
using VRageMath;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class LanePoint
    {
        public Vector3D Position;
        public int CoordinateIndex = -1; // -1 for the points where a lane leaves / enters the area around a node.

        public Vector3D SurfacePosition;
        public Vector3D Direction;
        public double Altitude;
    }

    public static class LaneBuilder
    {
        private const double MaxBendFactor = 1.5;

        /// <summary>
        /// Creates the points an encounter travels along on a route, in order of travel and without the nodes themselves.
        /// Coordinates inside the radius of a node stay on the center line, since encounters converge on the node there.
        /// </summary>
        public static List<LanePoint> Build(Route route, bool reverse)
        {
            var lane = new List<LanePoint>();

            if (route.StartNode == null || route.EndNode == null)
                return lane;

            var points = new List<Vector3D>();
            points.Add(route.StartNode.Position);
            points.AddRange(route.Coordinates);
            points.Add(route.EndNode.Position);

            int segmentCount = points.Count - 1;
            var segments = new Vector3D[segmentCount];
            var distances = new double[points.Count]; // Distance of each point from the start node along the route

            for (int i = 0; i < segmentCount; i++)
            {
                Vector3D segment = points[i + 1] - points[i];
                double length = segment.Length();

                distances[i + 1] = distances[i] + length;
                segments[i] = length > 0.01 ? segment / length : (i > 0 ? segments[i - 1] : Vector3D.Zero);
            }

            for (int i = segmentCount - 2; i >= 0; i--)
                if (segments[i] == Vector3D.Zero)
                    segments[i] = segments[i + 1];

            double totalDistance = distances[segmentCount];
            if (totalDistance < 1)
                return lane;

            PlanetEntity planet = route.PlanetRelative ? PlanetManager.GetPlanetWithName(route.PlanetName) : null;
            Vector3D[] sides = GetSides(route, planet, points, segments);

            // Reversing the direction of travel also swaps the side.
            double offset = route.Bidirectional ? route.LaneOffset : 0;
            if (reverse == RouteNavigationSystem.TravelOnRightSide)
                offset = -offset;

            double exitDistance = Math.Min(route.StartNode.Radius + route.StartNode.NodeReservationDistance, totalDistance / 2);
            double entryDistance = totalDistance - Math.Min(route.EndNode.Radius + route.EndNode.NodeReservationDistance, totalDistance / 2);

            bool exitAdded = entryDistance - exitDistance < 1; // On short routes both points are the same
            bool entryAdded = false;

            for (int i = 0; i < segmentCount; i++)
            {
                if (i > 0)
                {
                    bool insideNode = Vector3D.Distance(points[i], route.StartNode.Position) <= route.StartNode.Radius || Vector3D.Distance(points[i], route.EndNode.Position) <= route.EndNode.Radius;
                    Vector3D coordinateOffset = insideNode ? Vector3D.Zero : GetBendSide(sides[i - 1], sides[i]) * offset;
                    lane.Add(CreatePoint(planet, points[i], coordinateOffset, GetAltitude(planet, points[i]), i - 1));
                }

                if (!exitAdded && exitDistance <= distances[i + 1])
                {
                    exitAdded = true;
                    lane.Add(CreatePointOnSegment(planet, points, segments, distances, i, exitDistance, sides[i] * offset));
                }

                if (!entryAdded && entryDistance <= distances[i + 1])
                {
                    entryAdded = true;
                    lane.Add(CreatePointOnSegment(planet, points, segments, distances, i, entryDistance, sides[i] * offset));
                }
            }

            if (reverse)
                lane.Reverse();

            return lane;
        }

        private static double GetAltitude(PlanetEntity planet, Vector3D position)
        {
            return planet != null ? planet.AltitudeAtPosition(position) : 0;
        }

        private static LanePoint CreatePointOnSegment(PlanetEntity planet, List<Vector3D> points, Vector3D[] segments, double[] distances, int segment, double distance, Vector3D offset)
        {
            double distanceOnSegment = distance - distances[segment];
            double altitude = 0;

            if (planet != null)
                altitude = MathHelper.Lerp(GetAltitude(planet, points[segment]), GetAltitude(planet, points[segment + 1]), distanceOnSegment / (distances[segment + 1] - distances[segment]));

            return CreatePoint(planet, points[segment] + segments[segment] * distanceOnSegment, offset, altitude, -1);
        }

        private static LanePoint CreatePoint(PlanetEntity planet, Vector3D center, Vector3D offset, double altitude, int coordinateIndex)
        {
            var point = new LanePoint()
            {
                Position = center + offset,
                CoordinateIndex = coordinateIndex
            };

            if (planet == null)
                return point;

            // Keeps the altitude of the center line, since the terrain below the lane can be higher or lower.
            point.Direction = planet.UpAtPosition(point.Position);
            point.SurfacePosition = planet.SurfaceCoordsAtPosition(planet.Center() + point.Direction);
            point.Altitude = altitude;
            point.Position = point.SurfacePosition + point.Direction * altitude;

            return point;
        }

        /// <summary>
        /// Determines which way is right for every segment of the route, as seen when traveling from the start node to the end node.
        /// </summary>
        private static Vector3D[] GetSides(Route route, PlanetEntity planet, List<Vector3D> points, Vector3D[] segments)
        {
            var sides = new Vector3D[segments.Length];
            int first = -1;

            if (planet != null)
            {
                for (int i = 0; i < segments.Length; i++)
                {
                    Vector3D side = Vector3D.Cross(segments[i], planet.UpAtPosition((points[i] + points[i + 1]) / 2));

                    // Segments that go almost straight up or down take over the side of the segment before or after them.
                    if (side.Length() < 0.2)
                        continue;

                    sides[i] = Vector3D.Normalize(side);

                    if (first == -1)
                        first = i;
                }
            }

            if (first == -1)
            {
                first = 0;
                Vector3D up = Math.Abs(segments[0].Y) < 0.98 ? Vector3D.UnitY : Vector3D.UnitZ;
                sides[0] = Vector3D.Normalize(Vector3D.Cross(segments[0], up));

                if (planet == null)
                    sides[0] = Vector3D.TransformNormal(sides[0], MatrixD.CreateFromAxisAngle(segments[0], MathHelper.ToRadians(route.LaneRotation)));
            }

            for (int i = first - 1; i >= 0; i--)
                sides[i] = FollowBend(sides[i + 1], segments[i + 1], segments[i]);

            for (int i = first + 1; i < segments.Length; i++)
                if (sides[i] == Vector3D.Zero)
                    sides[i] = FollowBend(sides[i - 1], segments[i - 1], segments[i]);

            return sides;
        }

        /// <summary>
        /// Rotates the side along with the route, so that lanes don't twist around each other.
        /// </summary>
        private static Vector3D FollowBend(Vector3D side, Vector3D fromSegment, Vector3D toSegment)
        {
            Vector3D axis = Vector3D.Cross(fromSegment, toSegment);
            double length = axis.Length();

            if (length < 0.000001)
                return side;

            return Vector3D.TransformNormal(side, MatrixD.CreateFromAxisAngle(axis / length, Math.Atan2(length, Vector3D.Dot(fromSegment, toSegment))));
        }

        /// <summary>
        /// Side at a coordinate between two segments. It is longer than 1 in bends to keep the distance to both segments.
        /// </summary>
        private static Vector3D GetBendSide(Vector3D sideBefore, Vector3D sideAfter)
        {
            Vector3D side = sideBefore + sideAfter;

            if (side.Length() < 0.01)
                return sideAfter;

            side = Vector3D.Normalize(side);
            return side * Math.Min(MaxBendFactor, 1 / Math.Max(Vector3D.Dot(side, sideAfter), 0.01));
        }
    }
}
