using System.Numerics;
using ILGPU;
using ILGPU.Algorithms;
using ILGPU.Runtime;

namespace ilgpu_pathtracer;

public readonly record struct Texture2d(ArrayView1D<float, Stride1D.Dense> View, int Width, int Height)
{
    public void Write(Index2D coord, Vector3 color)
    {
        if (coord.X < 0 || coord.X >= Width || coord.Y < 0 || coord.Y >= Height) return;

        var offset = (coord.Y * Width + coord.X) * 4;
        View[offset + 0] = XMath.Clamp(color.X, 0, 1);
        View[offset + 1] = XMath.Clamp(color.Y, 0, 1);
        View[offset + 2] = XMath.Clamp(color.Z, 0, 1);
        View[offset + 3] = 1;
    }

    public Vector3 Read(Index2D coord)
    {
        if (coord.X < 0 || coord.X >= Width || coord.Y < 0 || coord.Y >= Height) return new Vector3();

        var offset = (coord.Y * Width + coord.X) * 4;
        return new Vector3(
            View[offset + 0],
            View[offset + 1],
            View[offset + 2]
        );
    }
}