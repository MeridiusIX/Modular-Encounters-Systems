using System;
using System.Collections.Generic;

namespace ModularEncountersSystems.Behavior
{
    public class ShortestPath
    {
        public Node Endpoint;

        public bool Valid = true;
        public string CacheKey;
        public long GraphRevision;

        public List<Route> RoutesToTake = new List<Route>();

        public Node CacheNode;

        private HashSet<Node> _nodes = new HashSet<Node>();

        private HashSet<Route> _routes = new HashSet<Route>();

        public ShortestPath(Node cacheNode, Node endpoint, List<Route> routes, List<Node> nodes, long graphRevision, string cacheKey)
        {
            CacheNode = cacheNode;
            Endpoint = endpoint;
            RoutesToTake = routes;
            GraphRevision = graphRevision;
            CacheKey = cacheKey;

            foreach (var node in nodes)
            {
                if (node == null || !_nodes.Add(node))
                    continue;

                node.RegisterPath(this);
            }

            foreach (var route in routes)
            {
                if (route == null || !_routes.Add(route))
                    continue;

                route.RegisterPath(this);
            }
        }

        public void Invalidate()
        {
            if (!Valid)
                return;

            Valid = false;

            foreach (var node in _nodes)
                node.UnregisterPath(this);

            foreach (var route in _routes)
                route.UnregisterPath(this);

            _nodes.Clear();
            _routes.Clear();

            if (CacheNode != null && Endpoint != null)
                CacheNode.RemoveCachedPath(this);
        }
    }
}