using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using VRageMath;

namespace ModularEncountersSystems.Files
{
    [XmlRoot("Routes")]
    public class RoutesDefinition
    {
        [XmlElement("Route")]
        public List<RouteDefinition> Routes = new List<RouteDefinition>();
    }

    public enum RouteType
    {
        Standard,
        CoordinateTransition
    }

    public class RouteDefinition
    {
        [XmlAttribute("Id")]
        public string RouteId;

        [XmlElement("Active")]
        public bool Active = true;

        [XmlElement("RouteType")]
        public RouteType Type = RouteType.Standard;

        [XmlElement("Bidirectional")]
        public bool Bidirectional;

        [XmlElement("RequiresFlying")]
        public bool RequiresFlying;

        [XmlElement("LaneOffset")]
        public double LaneOffset = 25;

        [XmlElement("LaneRotation")]
        public double LaneRotation;

        [XmlElement("RouteCoordinateTolerance")]
        public double RouteCoordinateTolerance = 10;

        [XmlElement("PlanetName")]
        public string PlanetName = "";

        [XmlArray("PlanetRelativeCoordinates")]
        [XmlArrayItem("PlanetRelativeCoordinate")]
        public List<PlanetRelativeCoordinateDefinition> PlanetRelativeCoordinates = new List<PlanetRelativeCoordinateDefinition>();

        [XmlArray("WorldCoordinates")]
        [XmlArrayItem("WorldCoordinate")]
        public List<WorldCoordinateDefinition> WorldCoordinates = new List<WorldCoordinateDefinition>();

        [XmlArray("Tags")]
        [XmlArrayItem("Tag")]
        public List<string> Tags = new List<string>();
    }

    public class PlanetRelativeCoordinateDefinition
    {
        [XmlAttribute("X")]
        public double X;

        [XmlAttribute("Y")]
        public double Y;

        [XmlAttribute("Z")]
        public double Z;

        [XmlAttribute("Height")]
        public double Height;
    }

    public class WorldCoordinateDefinition
    {
        [XmlAttribute("X")]
        public double X;

        [XmlAttribute("Y")]
        public double Y;

        [XmlAttribute("Z")]
        public double Z;
    }
}