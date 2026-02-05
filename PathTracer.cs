using ILGPU;
using ILGPU.Algorithms;

namespace ilgpu_pathtracer;

public static class PathTracer
{
    public const float MinDistance = 0.001f;
    public const float MaxDistance = 1000f;
    public const int MaxRayBounces = 8;
    public const int RaysPerPixel = 32;

    public static void Kernel(
        Index2D coord,
        Texture2d texture,
        Camera camera,
        ArrayView<Sphere> spheres,
        uint frameIndex
    )
    {
        var rng = CreateRandom((uint)coord.X, (uint)coord.Y, frameIndex);
        var colorSum = new Vector3();
        
        for (var i = 0; i < RaysPerPixel; i++)
        {
            // Small random offset per ray
            var offsetX = NextRandom(ref rng);
            var offsetY = NextRandom(ref rng);
        
            // Camera ray
            var ndcX = (coord.X + offsetX) * camera.InvWidth;
            var ndcY = (coord.Y + offsetY) * camera.InvHeight;
            var viewX = (2f * ndcX - 1f) * camera.TanHalfFovX;
            var viewY = (1f - 2f * ndcY) * camera.TanHalfFovY;
            var direction = Vector3.Normalize(camera.Forward + camera.Right * viewX + camera.Up * viewY);
            var ray = new Ray(camera.Position, direction);
        
            colorSum += TraceScene(ray, spheres, ref rng);
        }
        
        var colorAvg = colorSum / RaysPerPixel;
        AccumulateColor(texture, coord, colorAvg, frameIndex);
    }

    public record struct Camera(
        Vector3 Position,
        Vector3 Right,
        Vector3 Up,
        Vector3 Forward,
        float TanHalfFovX,
        float TanHalfFovY,
        float InvWidth,
        float InvHeight
    );

    public record struct Hit(Vector3 Position, Vector3 Normal, float Distance, Material Material);

    public record struct Ray(Vector3 Origin, Vector3 Direction);

    public readonly record struct Material(Vector3 Color, float Light = 0, float Roughness = 1);

    public readonly record struct Sphere(Vector3 Center, float Radius, Material Material);

    public static Vector3 TraceScene(Ray ray, ArrayView<Sphere> spheres, ref uint rng)
    {
        var radiance = new Vector3();
        var throughput = new Vector3(1);

        for (var numBounces = 0; numBounces < MaxRayBounces; numBounces++)
        {
            // Early exit if throughput is low
            if (numBounces >= MaxRayBounces / 2)
            {
                var p = XMath.Clamp(XMath.Max(throughput.X, XMath.Max(throughput.Y, throughput.Z)), 0.05f, 0.95f);
                if (NextRandom(ref rng) > p) break;

                throughput /= p;
            }

            var hit = new Hit { Distance = MaxDistance };
            if (!HitScene(ray, ref hit, spheres))
            {
                // Sky color
                var t = 0.5f * (ray.Direction.Y + 1.0f);
                var skyColor = new Vector3(1.0f, 1.0f, 1.0f) * (1.0f - t) + new Vector3(0.5f, 0.7f, 1.0f) * t;
                var skyLight = 0.1f;
                radiance += throughput * skyColor * skyLight;
                break;
            }

            radiance += throughput * hit.Material.Light;
            throughput *= hit.Material.Color;

            // Next ray origin (offset slightly with normal)
            var normal = Vector3.Normalize(hit.Normal);
            if (Vector3.Dot(ray.Direction, normal) > 0) normal = -normal;
            ray.Origin = hit.Position + normal * MinDistance;

            // Next ray direction
            var reflectDirection = Vector3.Normalize(Vector3.Reflect(ray.Direction, normal));
            var diffuseDirection = CosineSampleHemisphere(normal, ref rng);
            ray.Direction = Vector3.Lerp(reflectDirection, diffuseDirection, hit.Material.Roughness);
        }

        return radiance;
    }

    public static bool HitScene(Ray ray, ref Hit hit, ArrayView<Sphere> spheres)
    {
        var hitSphere = new Sphere();
        var closest = hit.Distance;
        
        for (var i = 0; i < spheres.Length; i++)
        {
            var sphere = spheres[i];
            var t = IntersectSphere(sphere, ray);

            if (t > MinDistance && t < MaxDistance && t < closest)
            {
                closest = t;
                hitSphere = sphere;
            }
        }

        if (closest >= hit.Distance) return false;

        hit.Distance = closest;
        hit.Position = ray.Origin + ray.Direction * hit.Distance;
        hit.Normal = Vector3.Normalize(hit.Position - hitSphere.Center);
        hit.Material = hitSphere.Material;
        return true;
    }

    public static float IntersectSphere(Sphere sphere, Ray ray)
    {
        var oc = ray.Origin - sphere.Center;
        var b = Vector3.Dot(oc, ray.Direction);
        var c = Vector3.Dot(oc, oc) - (sphere.Radius * sphere.Radius);

        if (b > 0.0f && c > 0.0f) return -1;

        var discriminant = b * b - c;
        if (discriminant < 0.0f) return -1;

        return -XMath.Sqrt(discriminant) - b;
    }

    public static Vector3 CosineSampleHemisphere(Vector3 n, ref uint rng)
    {
        var r1 = 2.0f * XMath.PI * NextRandom(ref rng);
        var r2 = NextRandom(ref rng);
        var r2s = XMath.Sqrt(r2);

        XMath.SinCos(r1, out var s, out var c);
        var x = c * r2s;
        var y = s * r2s;
        var z = XMath.Sqrt(1.0f - r2);

        // Branchless orthonormal basis (Duff's method)
        var sign = n.Z >= 0.0f ? 1.0f : -1.0f;
        var a = -1.0f / (sign + n.Z);
        var b = n.X * n.Y * a;

        var t = new Vector3(1.0f + sign * n.X * n.X * a, sign * b, -sign * n.X);
        var b2 = new Vector3(b, sign + n.Y * n.Y * a, -n.Y);
        return Vector3.Normalize(x * t + y * b2 + z * n);
    }

    public static Vector3 AccumulateColor(Texture2d texture, Index2D coord, Vector3 color, uint frameIndex)
    {
        if (frameIndex == 0)
        {
            texture.Write(coord, color);
            return color;
        }

        var previousColor = texture.Read(coord);
        var weight = (float)frameIndex;
        var accumulatedColor = (previousColor * weight + color) / (weight + 1f);
        texture.Write(coord, accumulatedColor);
        return accumulatedColor;
    }

    public static uint CreateRandom(uint x, uint y, uint z)
    {
        uint seed = x * 1973u + y * 9277u + z * 26699u;
        seed ^= seed >> 16;
        seed *= 0x85ebca6bu;
        seed ^= seed >> 13;
        seed *= 0xc2b2ae35u;
        return seed;
    }

    public static float NextRandom(ref uint rng)
    {
        rng = rng * 1664525u + 1013904223u;
        return (rng & 0x00ffffffu) / 16777216.0f;
    }
}