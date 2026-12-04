using System;
using System.Collections.Generic;

namespace EditorDatabase.Geometry
{
    public enum ColliderFault
    {
        NoPoints,
        NotFinite,
        CircleRadius,
        CapsuleRadius,
        CapsuleTooShort,
        OutlineRadius,
        PointsTooClose,
        SelfIntersection,
        NotDecomposable,
    }

    // One problem of a collider shape. Vertex and Edge are indices into the shape's points, or -1.
    // Edge i runs from point i to point i + 1 (the last edge closes the outline).
    public readonly struct ColliderIssue
    {
        public ColliderIssue(ColliderFault fault, string message, int vertex = -1, int edge = -1, int otherEdge = -1)
        {
            Fault = fault;
            Message = message;
            Vertex = vertex;
            Edge = edge;
            OtherEdge = otherEdge;
        }

        public ColliderFault Fault { get; }
        public string Message { get; }
        public int Vertex { get; }
        public int Edge { get; }
        public int OtherEdge { get; }

        // False for a warning: the game still builds the shape.
        public bool IsError => Fault != ColliderFault.PointsTooClose;

        public override string ToString() => Message;
    }

    // Checks one ColliderShape (points + radius) by the rules of the game's HullShape constructor
    // (CombatSimulation/Core/Scripts/Ships/HullShape.cs). An error means the game logs a warning and skips the shape.
    public static class ColliderValidator
    {
        public static List<ColliderIssue> Validate(IReadOnlyList<Vec2> points, float radius)
        {
            var issues = new List<ColliderIssue>();
            if (points == null || points.Count == 0)
            {
                issues.Add(new ColliderIssue(ColliderFault.NoPoints, "The shape has no points."));
                return issues;
            }

            if (float.IsNaN(radius) || float.IsInfinity(radius))
                issues.Add(new ColliderIssue(ColliderFault.NotFinite, "The radius is not a finite number."));

            for (var i = 0; i < points.Count; ++i)
                if (!points[i].IsFinite)
                    issues.Add(new ColliderIssue(ColliderFault.NotFinite, $"Point {i} is not finite.", vertex: i));

            if (issues.Count > 0) return issues;

            switch (points.Count)
            {
                case 1:
                    if (!(radius > 0f))
                        issues.Add(new ColliderIssue(ColliderFault.CircleRadius, "A circle needs a radius above 0."));
                    break;
                case 2:
                    if (!(radius > 0f))
                        issues.Add(new ColliderIssue(ColliderFault.CapsuleRadius, "A capsule needs a radius above 0."));
                    if (Vec2.DistanceSquared(points[0], points[1]) < Polygon.MinEdgeLength * Polygon.MinEdgeLength)
                        issues.Add(new ColliderIssue(ColliderFault.CapsuleTooShort, "The capsule points are too close; use a circle.", edge: 0));
                    break;
                default:
                    if (radius != 0f)
                        issues.Add(new ColliderIssue(ColliderFault.OutlineRadius, "An outline (3 or more points) must have radius 0."));
                    ValidateOutline(points, issues);
                    break;
            }

            return issues;
        }

        // The decomposer gives the verdict, so the editor and the game agree. The own tests only find the edges
        // and vertices at fault: the decomposer reports indices of its cleaned outline, not of the given points.
        private static void ValidateOutline(IReadOnlyList<Vec2> points, List<ColliderIssue> issues)
        {
            var weld = WeldDistance(points);
            for (var i = 0; i < points.Count; ++i)
            {
                var next = (i + 1) % points.Count;
                if (Vec2.DistanceSquared(points[i], points[next]) <= weld * weld)
                    issues.Add(new ColliderIssue(ColliderFault.PointsTooClose, $"Points {i} and {next} are closer than {weld:G3}; the game merges them.", vertex: next, edge: i));
            }

            try
            {
                ConvexDecomposition.Decompose(points);
            }
            catch (ArgumentException e)
            {
                if (FindIntersection(points, weld, out var edge, out var otherEdge))
                    issues.Add(new ColliderIssue(ColliderFault.SelfIntersection, $"Edge {edge} crosses edge {otherEdge}.", edge: edge, otherEdge: otherEdge));
                else
                    issues.Add(new ColliderIssue(ColliderFault.NotDecomposable, e.Message));
            }
        }

        // First pair of non-adjacent edges that cross or touch. Edges shorter than the weld distance are left out
        // (the game merges their points), so the edges on both sides of one count as adjacent.
        private static bool FindIntersection(IReadOnlyList<Vec2> points, float weld, out int edge, out int otherEdge)
        {
            var n = points.Count;
            var edges = new List<int>(n);
            for (var i = 0; i < n; ++i)
                if (Vec2.DistanceSquared(points[i], points[(i + 1) % n]) > weld * weld)
                    edges.Add(i);

            var m = edges.Count;
            for (var i = 0; i < m; ++i)
            for (var j = i + 2; j < m; ++j)
            {
                if (i == 0 && j == m - 1) continue;

                var e1 = edges[i];
                var e2 = edges[j];
                if (SegmentsTouch(points[e1], points[(e1 + 1) % n], points[e2], points[(e2 + 1) % n]))
                {
                    edge = e1;
                    otherEdge = e2;
                    return true;
                }
            }

            edge = -1;
            otherEdge = -1;
            return false;
        }

        // Same formula as the private ConvexDecomposition.WeldDistance.
        public static float WeldDistance(IReadOnlyList<Vec2> outline)
        {
            var lower = outline[0];
            var upper = outline[0];
            foreach (var point in outline)
            {
                lower = Vec2.Min(lower, point);
                upper = Vec2.Max(upper, point);
            }

            var size = Math.Max(upper.X - lower.X, upper.Y - lower.Y);
            return Math.Max(WeldFraction * size, 2f * Polygon.MinEdgeLength);
        }

        // Same test as the private ConvexDecomposition.SegmentsTouch.
        private static bool SegmentsTouch(Vec2 a, Vec2 b, Vec2 c, Vec2 d)
        {
            var o1 = Math.Sign(Orient(a, b, c));
            var o2 = Math.Sign(Orient(a, b, d));
            var o3 = Math.Sign(Orient(c, d, a));
            var o4 = Math.Sign(Orient(c, d, b));

            if (o1 != o2 && o3 != o4) return true;
            if (o1 == 0 && OnSegment(a, b, c)) return true;
            if (o2 == 0 && OnSegment(a, b, d)) return true;
            if (o3 == 0 && OnSegment(c, d, a)) return true;
            if (o4 == 0 && OnSegment(c, d, b)) return true;
            return false;
        }

        private static bool OnSegment(Vec2 a, Vec2 b, Vec2 p) =>
            Math.Min(a.X, b.X) <= p.X && p.X <= Math.Max(a.X, b.X) && Math.Min(a.Y, b.Y) <= p.Y && p.Y <= Math.Max(a.Y, b.Y);

        private static double Orient(Vec2 a, Vec2 b, Vec2 c) =>
            ((double)b.X - a.X) * ((double)c.Y - a.Y) - ((double)b.Y - a.Y) * ((double)c.X - a.X);

        // ConvexDecomposition.WeldFraction.
        private const float WeldFraction = 1e-4f;
    }
}
