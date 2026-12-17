using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Naghsh.Presentation
{
    // Production optical rendering: committed light paths, source glows and the projected umbra of
    // opaque surfaces. Shadow geometry is derived from the same authored surfaces and poses the
    // solver samples, so what the player sees cannot disagree with the declarative shadow logic.
    public sealed class ProductionOpticalGraphic : MaskableGraphic
    {
        private GameSession session;
        private OpticalSolver solver;
        private long revision = long.MinValue;
        private readonly List<OpticalVector> local = new List<OpticalVector>(24);
        private readonly List<OpticalVector> world = new List<OpticalVector>(24);
        private readonly List<OpticalVector> hullInput = new List<OpticalVector>(48);
        private readonly List<OpticalVector> hull = new List<OpticalVector>(48);
        private static readonly Color Ink = new Color(0.16f, 0.21f, 0.20f, 0.92f);
        private static readonly Color Umbra = new Color(0.06f, 0.08f, 0.10f, 0.55f);

        public void Bind(GameSession value)
        {
            session = value; raycastTarget = false; color = Color.white;
            rectTransform.sizeDelta = new Vector2(720, 700);
            Refresh();
        }

        public void Refresh()
        {
            if (session?.State == null) return;
            if (solver != session.Optics || revision != session.Optics.Revision)
            { solver = session.Optics; revision = solver.Revision; SetVerticesDirty(); }
        }

        private static Color Display(OpticalColor energy, float alpha)
        {
            var chromaticity = energy.Chromaticity;
            return new Color((float)chromaticity.R, (float)chromaticity.G, (float)chromaticity.B,
                alpha * Mathf.Clamp01((float)energy.Intensity));
        }

        private static Vector2 V(OpticalVector p) => new Vector2((float)p.X, (float)p.Y);

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, float halfWidth, Color c)
        {
            var direction = b - a;
            if (direction.sqrMagnitude < 1e-6f) return;
            var normal = new Vector2(-direction.y, direction.x).normalized * halfWidth;
            var index = vh.currentVertCount;
            vh.AddVert(a - normal, c, Vector2.zero); vh.AddVert(a + normal, c, Vector2.zero);
            vh.AddVert(b + normal, c, Vector2.zero); vh.AddVert(b - normal, c, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2); vh.AddTriangle(index, index + 2, index + 3);
        }

        private void Fill(VertexHelper vh, List<OpticalVector> points, Color c)
        {
            if (points.Count < 3) return;
            var centre = Vector2.zero;
            for (var i = 0; i < points.Count; i++) centre += V(points[i]);
            centre /= points.Count;
            var start = vh.currentVertCount;
            vh.AddVert(centre, c, Vector2.zero);
            for (var i = 0; i < points.Count; i++) vh.AddVert(V(points[i]), c, Vector2.zero);
            for (var i = 0; i < points.Count; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Count);
        }

        private void Disc(VertexHelper vh, Vector2 centre, float radius, Color c, int segments = 20)
        {
            var start = vh.currentVertCount;
            vh.AddVert(centre, c, Vector2.zero);
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                vh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, c, Vector2.zero);
            }
            for (var i = 0; i < segments; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }

        private static int Orientation(OpticalVector a, OpticalVector b, OpticalVector c)
        {
            var value = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            return value > 1e-9 ? 1 : value < -1e-9 ? -1 : 0;
        }

        // Convex hull of the occluder and its radial projection away from the light is exactly the
        // umbra of a convex surface lit by a point source.
        private void ProjectShadow(OpticalVector light, double far)
        {
            hullInput.Clear();
            for (var i = 0; i < world.Count; i++) hullInput.Add(world[i]);
            for (var i = 0; i < world.Count; i++)
            {
                var offset = world[i] - light;
                var distance = offset.Length;
                if (distance < 1e-6) continue;
                hullInput.Add(light + offset * ((distance + far) / distance));
            }
            hullInput.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            hull.Clear();
            foreach (var point in hullInput)
            {
                while (hull.Count >= 2 && Orientation(hull[hull.Count - 2], hull[hull.Count - 1], point) <= 0) hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }
            var lower = hull.Count + 1;
            for (var i = hullInput.Count - 2; i >= 0; i--)
            {
                var point = hullInput[i];
                while (hull.Count >= lower && Orientation(hull[hull.Count - 2], hull[hull.Count - 1], point) <= 0) hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }
            if (hull.Count > 1) hull.RemoveAt(hull.Count - 1);
        }

        private bool BuildLocal(OpticalSurfaceDefinition surface, float angle)
        {
            local.Clear();
            world.Clear();
            var width = surface.Width; var height = surface.Height; var radius = surface.Radius;
            var centre = solver.WorldPosition(surface.Position, surface.OwnerId);
            var offset = default(OpticalVector);
            if (surface.ReuseColliderId != null && session.State.PhysicsBodies.TryGetValue(surface.OwnerId ?? string.Empty, out var body))
                foreach (var collider in session.Definition.Entities)
                {
                    if (collider.Id != surface.OwnerId || collider.Physics == null) continue;
                    foreach (var shape in collider.Physics.Colliders)
                        if (shape.Id == surface.ReuseColliderId) { width = shape.Width; height = shape.Height; radius = shape.Radius; }
                }
            switch (surface.Shape)
            {
                case OpticalShape.Segment:
                    local.Add(new OpticalVector(-width / 2, 0)); local.Add(new OpticalVector(width / 2, 0)); break;
                case OpticalShape.Box:
                    local.Add(new OpticalVector(-width / 2, -height / 2)); local.Add(new OpticalVector(width / 2, -height / 2));
                    local.Add(new OpticalVector(width / 2, height / 2)); local.Add(new OpticalVector(-width / 2, height / 2)); break;
                case OpticalShape.Circle:
                    for (var i = 0; i < 24; i++) local.Add(OpticalVector.Direction(i * 15) * radius); break;
                default:
                    for (var i = 0; i < surface.Points.Count; i++) local.Add(surface.Points[i]); break;
            }
            for (var i = 0; i < local.Count; i++) world.Add(centre + (local[i] + offset).Rotated(angle));
            return world.Count >= 2;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (session?.State == null || solver == null || session.State.Status == LevelStatus.Completed) return;
            var optics = session.Definition.Optics;

            // Soft ambient pool under each enabled source.
            for (var i = 0; i < optics.Sources.Count; i++)
            {
                var source = optics.Sources[i];
                if (!solver.SourcePose(source.Id, out var position, out _)) continue;
                var state = solver.Sources[source.Id];
                Disc(vh, V(position), 46f, Display(state.Color * state.Intensity, 0.07f));
                Disc(vh, V(position), 24f, Display(state.Color * state.Intensity, 0.11f));
                Disc(vh, V(position), 9f, Display(state.Color * state.Intensity, 0.5f));
            }

            // Projected umbrae, drawn behind authored objects by sibling order.
            for (var i = 0; i < optics.Surfaces.Count; i++)
            {
                var surface = optics.Surfaces[i];
                if (!surface.CastsShadow || !solver.SurfaceEnabled(surface.Id)) continue;
                if (!solver.Materials.TryGetValue(surface.MaterialId, out var material) || material.Kind != OpticalMaterialKind.Opaque) continue;
                if (surface.OwnerId != null && !session.State.Entities[surface.OwnerId].Visible) continue;
                var angle = surface.Angle + (surface.OwnerId == null ? 0 : session.State.Entities[surface.OwnerId].Rotation);
                if (!BuildLocal(surface, angle)) continue;
                for (var s = 0; s < optics.Sources.Count; s++)
                {
                    if (!solver.SourcePose(optics.Sources[s].Id, out var light, out _)) continue;
                    var energy = solver.Sources[optics.Sources[s].Id];
                    if (energy.Color.Intensity * energy.Intensity < optics.MinimumIntensity) continue;
                    ProjectShadow(light, 1600);
                    Fill(vh, hull, Umbra);
                }
                for (var p = 0; p < world.Count; p++)
                    Quad(vh, V(world[p]), V(world[(p + 1) % world.Count]), 1.6f, Ink);
            }

            // Committed light paths.
            var shown = 0;
            foreach (var path in solver.Paths)
            {
                if (++shown > 2048) break;
                var colour = Display(path.Energy, path.Reflections > 0 ? 0.56f : 0.47f);
                Quad(vh, V(path.Start), V(path.End), path.Reflections > 0 ? 2.4f : 1.6f, colour);
            }
            if (solver.Paths.Count > 0)
                foreach (var path in solver.Paths)
                {
                    var colour = Display(path.Energy, 0.14f);
                    Quad(vh, V(path.Start), V(path.End), 7f, colour);
                }

            // Illuminated receivers answer in their own color.
            for (var i = 0; i < optics.Receivers.Count; i++)
            {
                var receiver = optics.Receivers[i];
                if (receiver.OwnerId != null && !session.State.Entities[receiver.OwnerId].Visible) continue;
                var state = solver.Receivers[receiver.Id];
                if (!state.Illuminated) continue;
                var centre = V(solver.WorldPosition(receiver.Position, receiver.OwnerId));
                Disc(vh, centre, receiver.Radius * 1.6f, Display(state.Energy, state.Activated ? 0.16f : 0.09f));
                Disc(vh, centre, receiver.Radius * 0.8f, Display(state.Energy, 0.23f));
            }
        }
    }
}
