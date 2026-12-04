// Copy of event-horizon-modules CombatSimulation/Physics/Scripts/Shapes/MassData.cs at 01fc435. Only the namespace differs.
// The editor runs outside Unity and outside the game assemblies. Keep it in sync: Tests~/EditorGeometry checks the drift.

namespace EditorDatabase.Geometry
{
    // Area, centroid and rotational inertia of a shape for density 1.
    // Inertia is about the body origin, not about the centroid.
    public readonly struct MassData
    {
        public readonly float Area;
        public readonly Vec2 Centroid;
        public readonly float InertiaAboutOrigin;

        public MassData(float area, Vec2 centroid, float inertiaAboutOrigin)
        {
            Area = area;
            Centroid = centroid;
            InertiaAboutOrigin = inertiaAboutOrigin;
        }
    }
}
