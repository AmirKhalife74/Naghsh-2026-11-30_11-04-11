using System;
namespace Naghsh.Engine
{
    public static class InteractionMath
    {
        public static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        public static float NormalizeAngle(float angle) { var value = angle % 360; return value < 0 ? value + 360 : value; }
        public static float DeltaAngle(float from, float to)
        { var delta = NormalizeAngle(to - from); return delta > 180 ? delta - 360 : delta; }
        public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
        public static float SnapAngle(float angle, float increment) => increment <= 0 ? NormalizeAngle(angle) : NormalizeAngle((float)Math.Floor(NormalizeAngle(angle) / increment + .5) * increment);
        public static float ConstrainAngle(float angle, RotationCapability config, bool snap = false)
        {
            var value = NormalizeAngle(angle);
            if (config.Constrained)
            {
                // Project an outside angle to the nearest end of the allowed arc.
                if (value < config.MinAngle || value > config.MaxAngle)
                    value = Math.Abs(DeltaAngle(value, config.MinAngle)) <= Math.Abs(DeltaAngle(value, config.MaxAngle)) ? config.MinAngle : config.MaxAngle;
                if (snap && config.SnapIncrement > 0)
                    value = config.MinAngle + (float)Math.Floor((value - config.MinAngle) / config.SnapIncrement + .5) * config.SnapIncrement;
                return NormalizeAngle(Clamp(value, config.MinAngle, config.MaxAngle));
            }
            return snap ? SnapAngle(value, config.SnapIncrement) : value;
        }
        public static float Distance(float x, float y, float otherX, float otherY)
        { var dx = x - otherX; var dy = y - otherY; return (float)Math.Sqrt(dx * dx + dy * dy); }
        public static float PointerAngle(float x, float y, float pivotX, float pivotY) => (float)(Math.Atan2(y - pivotY, x - pivotX) * 180 / Math.PI);
        // Intersection area / smaller rotated AABB area; positive intersection is required even at threshold zero.
        public static float OverlapRatio(EntityDefinition a, EntityState sa, EntityDefinition b, EntityState sb)
        {
            Extents(a, sa, out var ax, out var ay); Extents(b, sb, out var bx, out var by);
            var width = Math.Max(0, Math.Min(sa.X + ax, sb.X + bx) - Math.Max(sa.X - ax, sb.X - bx));
            var height = Math.Max(0, Math.Min(sa.Y + ay, sb.Y + by) - Math.Max(sa.Y - ay, sb.Y - by));
            return width * height / Math.Min(4 * ax * ay, 4 * bx * by);
        }
        private static void Extents(EntityDefinition d, EntityState s, out float x, out float y)
        {
            var radians = s.Rotation * Math.PI / 180;
            var c = Math.Abs(Math.Cos(radians)); var sin = Math.Abs(Math.Sin(radians));
            x = (float)(d.Width * c + d.Height * sin) / 2; y = (float)(d.Width * sin + d.Height * c) / 2;
        }
    }
}
