using System.Collections.Generic;
using System.Xml.Serialization;

namespace ModularEncountersSystems.Files
{
    [XmlRoot("Nodes")]
    public class NodesDefinition
    {
        [XmlElement("Node")]
        public List<NodeDefinition> Nodes = new List<NodeDefinition>();
    }

    public class NodeDefinition
    {
        [XmlAttribute("Id")]
        public string NodeId;

        [XmlElement("Active")]
        public bool Active = true;

        [XmlElement("Radius")]
        public double Radius = 100;

        [XmlElement("NodeReservationDistance")]
        public double NodeReservationDistance = 100;

        [XmlElement("PlanetName")]
        public string PlanetName = "";

        [XmlElement("Direction")]
        public DirectionDefinition Direction;

        [XmlElement("Height")]
        public double Height;

        [XmlElement("WorldCoordinate")]
        public WorldCoordinateDefinition WorldCoordinate;

        [XmlArray("IncomingRoutes")]
        [XmlArrayItem("Route")]
        public List<string> IncomingRoutes = new List<string>();

        [XmlArray("OutgoingRoutes")]
        [XmlArrayItem("Route")]
        public List<string> OutgoingRoutes = new List<string>();

        [XmlArray("Tags")]
        [XmlArrayItem("Tag")]
        public List<string> Tags = new List<string>();
    }

    public class DirectionDefinition
    {
        [XmlAttribute("X")]
        public double X;

        [XmlAttribute("Y")]
        public double Y;

        [XmlAttribute("Z")]
        public double Z;
    }
}