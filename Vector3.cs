using ILGPU.Algorithms;

namespace ilgpu_pathtracer;

public struct Vector3(float x, float y, float z)
{
    public float X = x;
    public float Y = y;
    public float Z = z;

    public Vector3(float f) : this(f, f, f)
    {
    }

    public static implicit operator System.Numerics.Vector3(Vector3 v) => new(v.X, v.Y, v.Z);

    public static implicit operator Vector3(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    
    public static Vector3 operator -(Vector3 v) => new(-v.X, -v.Y, -v.Z);
    
    public static Vector3 operator *(Vector3 v, float s) => new(v.X * s, v.Y * s, v.Z * s);
    
    public static Vector3 operator *(float s, Vector3 v) => new(v.X * s, v.Y * s, v.Z * s);
    
    public static Vector3 operator *(Vector3 a, Vector3 b) => new(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
    
    public static Vector3 operator /(Vector3 v, float s) => new(v.X / s, v.Y / s, v.Z / s);
    
    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    
    public float Length() => XMath.Sqrt(X * X + Y * Y + Z * Z);
    
    public static Vector3 Normalize(Vector3 a)
    {
        var length = a.Length();
        return length > 0 ? a * (1 / length) : new Vector3();
    }
    
    public static Vector3 Reflect(Vector3 v, Vector3 n) => v - n * Dot(v, n) * 2;
    
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a * (1 - t) + b * t;
}