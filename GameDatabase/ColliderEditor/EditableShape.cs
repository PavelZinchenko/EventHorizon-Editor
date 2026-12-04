using EditorDatabase.DataModel;
using EditorDatabase.Model;

namespace GameDatabase.ColliderEditor
{
    // The dialog's working copy of one ColliderShape. Points are in game units: x forward, y to the left.
    public sealed class EditableShape
    {
        public EditableShape(IEnumerable<Vector2> points, float radius)
        {
            Points = new List<Vector2>(points);
            Radius = radius;
        }

        public List<Vector2> Points { get; }
        public float Radius { get; set; }

        public bool IsCircle => Points.Count == 1;
        public bool IsCapsule => Points.Count == 2;
        public bool IsOutline => Points.Count >= 3;
        public bool HasRadius => IsCircle || IsCapsule;

        public string Description => Points.Count switch
        {
            0 => "empty",
            1 => "circle",
            2 => "capsule",
            _ => $"outline, {Points.Count} points",
        };

        public EditableShape Clone() => new EditableShape(Points, Radius);

        public bool SameAs(EditableShape other) =>
            Radius.Equals(other.Radius) && Points.Count == other.Points.Count &&
            Points.Zip(other.Points).All(pair => pair.First.x.Equals(pair.Second.x) && pair.First.y.Equals(pair.Second.y));

        public static EditableShape From(ColliderShape shape) =>
            new EditableShape(shape.Points?.Select(item => item.Value) ?? Enumerable.Empty<Vector2>(), shape.Radius.Value);

        public ColliderShape ToColliderShape()
        {
            // A new ColliderShape keeps the schema range of Radius; the setter clamps to it.
            var shape = new ColliderShape();
            shape.Points = Points.Select(point => new ValueWrapper<Vector2> { Value = point }).ToArray();
            shape.Radius.Value = Radius;
            return shape;
        }
    }
}
