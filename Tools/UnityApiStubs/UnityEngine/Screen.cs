using System;

namespace UnityEngine
{
    public struct Rect : IEquatable<Rect>
    {
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }

        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public float xMin => x;
        public float xMax => x + width;
        public float yMin => y;
        public float yMax => y + height;

        public bool Equals(Rect other)
        {
            return x == other.x && y == other.y && width == other.width && height == other.height;
        }

        public override bool Equals(object obj)
        {
            return obj is Rect other && Equals(other);
        }

        public override int GetHashCode()
        {
            return x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (width.GetHashCode() >> 2) ^ (height.GetHashCode() >> 1);
        }

        public static bool operator ==(Rect left, Rect right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(Rect left, Rect right)
        {
            return !left.Equals(right);
        }
    }

    public static class Screen
    {
        public static int width { get; set; } = 1920;

        public static int height { get; set; } = 1080;

        public static Rect safeArea { get; set; } = new Rect(0f, 0f, 1920f, 1080f);
    }
}
