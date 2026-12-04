using System;
using System.Collections.Generic;

namespace EditorDatabase.Geometry
{
    // Collider outlines from a sprite mask, for the collider editor's "Build from sprite". Close to the game's
    // CoreHullBuilder.FromSprite, not identical: the game reads Unity's physics shape, which uses its own tracer.
    //
    // 1. Marching squares on the pixel centres. Diagonal solid pixels are joined. Every path has the solid side on
    //    the same hand, so outer paths and holes have opposite windings.
    // 2. Straight runs of the pixel grid are merged, then Douglas–Peucker removes points within the tolerance.
    // 3. Paths under 3 points and holes are dropped (ConvexDecomposition.IsHole, as the game does).
    public static class SpriteOutline
    {
        // 'solid' is width × height, row by row. 'toGame' maps a point in pixel units (x right, y down; pixel
        // (i, j) spans i..i+1, j..j+1) to game units. Returns the outlines, counter-clockwise, largest first.
        public static List<Vec2[]> Build(bool[] solid, int width, int height, Func<Vec2, Vec2> toGame, float tolerance)
        {
            if (solid == null) throw new ArgumentNullException(nameof(solid));
            if (solid.Length != width * height) throw new ArgumentException("The mask size does not match.", nameof(solid));

            var paths = new List<Vec2[]>();
            foreach (var loop in Trace(solid, width, height))
            {
                var points = new List<Vec2>(loop.Count);
                foreach (var point in loop) points.Add(toGame(point));

                var reduced = DouglasPeucker(points, tolerance);
                if (reduced.Count >= 3) paths.Add(reduced.ToArray());
            }

            if (paths.Count == 0) return paths;

            // The largest path is an outer one; give outer paths the counter-clockwise winding that IsHole expects.
            paths.Sort((a, b) => Math.Abs(ConvexDecomposition.Area(b)).CompareTo(Math.Abs(ConvexDecomposition.Area(a))));
            if (ConvexDecomposition.Area(paths[0]) < 0f)
                foreach (var path in paths)
                    Array.Reverse(path);

            var result = new List<Vec2[]>();
            for (var i = 0; i < paths.Count; ++i)
                if (!ConvexDecomposition.IsHole(paths, i))
                    result.Add(paths[i]);

            return result;
        }

        // Closed boundary paths in pixel units, without the points inside straight runs.
        public static List<List<Vec2>> Trace(bool[] solid, int width, int height)
        {
            bool Solid(int i, int j) => i >= 0 && j >= 0 && i < width && j < height && solid[j * width + i];

            // Segments from one edge crossing to the next, with the solid side on the left (cross product > 0 in
            // pixel units). Cells run one sample past the mask on each side, so every path closes.
            var next = new Dictionary<Crossing, Crossing>();
            var corner = new bool[4];
            var corners = new (int X, int Y)[4];
            for (var j = -1; j < height; ++j)
            for (var i = -1; i < width; ++i)
            {
                corners[0] = (i, j);
                corners[1] = (i + 1, j);
                corners[2] = (i + 1, j + 1);
                corners[3] = (i, j + 1);
                var count = 0;
                for (var k = 0; k < 4; ++k)
                {
                    corner[k] = Solid(corners[k].X, corners[k].Y);
                    if (corner[k]) ++count;
                }

                if (count == 0 || count == 4) continue;

                if (count == 2 && corner[0] == corner[2])
                {
                    // Saddle: cut off each empty corner, so the solid diagonal stays joined.
                    for (var k = 0; k < 4; ++k)
                        if (!corner[k])
                            AddSegment(next, EdgeCrossing(corners, (k + 3) % 4), EdgeCrossing(corners, k), corners[k], false);
                    continue;
                }

                var first = -1;
                var second = -1;
                for (var k = 0; k < 4; ++k)
                {
                    if (corner[k] == corner[(k + 1) % 4]) continue;
                    if (first < 0) first = k;
                    else second = k;
                }

                var solidCorner = corners[Array.IndexOf(corner, true)];
                AddSegment(next, EdgeCrossing(corners, first), EdgeCrossing(corners, second), solidCorner, true);
            }

            var loops = new List<List<Vec2>>();
            var visited = new HashSet<Crossing>();
            foreach (var start in next.Keys)
            {
                if (visited.Contains(start)) continue;

                var loop = new List<Vec2>();
                for (var crossing = start; visited.Add(crossing); crossing = next[crossing])
                    loop.Add(crossing.Point);

                loops.Add(RemoveStraight(loop));
            }

            return loops;
        }

        // Port of the game's ShapeOptimizationHelper.DouglasPeuckerReduction (Assets/Modules/BattleSimulator/Plugins/
        // Collider2D Optimization), which CoreHullBuilder.FromSprite runs on each open path.
        public static List<Vec2> DouglasPeucker(List<Vec2> points, double tolerance)
        {
            if (points == null || points.Count < 3) return points;

            var firstPoint = 0;
            var lastPoint = points.Count - 1;
            var keep = new List<int> { firstPoint, lastPoint };

            // The first and the last point cannot be the same.
            while (points[firstPoint].Equals(points[lastPoint]))
                lastPoint--;

            DouglasPeuckerRecursive(points, firstPoint, lastPoint, tolerance, keep);

            keep.Sort();
            var result = new List<Vec2>(keep.Count);
            foreach (var index in keep)
                result.Add(points[index]);
            return result;
        }

        private static void DouglasPeuckerRecursive(List<Vec2> points, int firstPoint, int lastPoint, double tolerance, List<int> keep)
        {
            var maxDistance = 0.0;
            var indexFarthest = 0;

            for (var index = firstPoint; index < lastPoint; index++)
            {
                var distance = PerpendicularDistance(points[firstPoint], points[lastPoint], points[index]);
                if (distance > maxDistance)
                {
                    maxDistance = distance;
                    indexFarthest = index;
                }
            }

            if (maxDistance > tolerance && indexFarthest != 0)
            {
                keep.Add(indexFarthest);
                DouglasPeuckerRecursive(points, firstPoint, indexFarthest, tolerance, keep);
                DouglasPeuckerRecursive(points, indexFarthest, lastPoint, tolerance, keep);
            }
        }

        private static double PerpendicularDistance(Vec2 point1, Vec2 point2, Vec2 point)
        {
            double area = Math.Abs(.5f * (point1.X * point2.Y + point2.X * point.Y + point.X * point1.Y - point2.X * point1.Y - point.X * point2.Y - point1.X * point.Y));
            double bottom = Math.Sqrt(Math.Pow(point1.X - point2.X, 2f) + Math.Pow(point1.Y - point2.Y, 2f));
            return area / bottom * 2f;
        }

        private static void AddSegment(Dictionary<Crossing, Crossing> next, Crossing a, Crossing b, (int X, int Y) reference, bool referenceOnLeft)
        {
            var d = b.Point - a.Point;
            var r = new Vec2(reference.X + 0.5f, reference.Y + 0.5f) - a.Point;
            if (Vec2.Cross(d, r) > 0f != referenceOnLeft) (a, b) = (b, a);
            next[a] = b;
        }

        // The crossing on cell edge k: from corner k to corner k + 1.
        private static Crossing EdgeCrossing((int X, int Y)[] corners, int k)
        {
            var a = corners[k];
            var b = corners[(k + 1) % 4];
            return a.Y == b.Y ? new Crossing(true, Math.Min(a.X, b.X), a.Y) : new Crossing(false, a.X, Math.Min(a.Y, b.Y));
        }

        private static List<Vec2> RemoveStraight(List<Vec2> loop)
        {
            var result = new List<Vec2>(loop.Count);
            for (var i = 0; i < loop.Count; ++i)
            {
                var prev = loop[(i + loop.Count - 1) % loop.Count];
                var next = loop[(i + 1) % loop.Count];
                if (Vec2.Cross(loop[i] - prev, next - loop[i]) != 0f) result.Add(loop[i]);
            }

            return result;
        }

        // The middle of the edge between two neighbouring pixel centres: (i, j) and (i + 1, j) when horizontal,
        // (i, j) and (i, j + 1) when vertical.
        private readonly struct Crossing : IEquatable<Crossing>
        {
            public Crossing(bool horizontal, int i, int j)
            {
                Horizontal = horizontal;
                I = i;
                J = j;
            }

            public bool Horizontal { get; }
            public int I { get; }
            public int J { get; }

            public Vec2 Point => Horizontal ? new Vec2(I + 1f, J + 0.5f) : new Vec2(I + 0.5f, J + 1f);

            public bool Equals(Crossing other) => Horizontal == other.Horizontal && I == other.I && J == other.J;
            public override bool Equals(object obj) => obj is Crossing other && Equals(other);
            public override int GetHashCode() => (I * 397 ^ J) * 2 + (Horizontal ? 1 : 0);
        }
    }
}
