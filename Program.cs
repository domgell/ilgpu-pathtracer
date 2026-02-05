using ilgpu_pathtracer;
using ILGPU;
using ILGPU.Algorithms;
using ILGPU.Runtime;
using Raylib_cs;
using static ilgpu_pathtracer.PathTracer;
using Material = ilgpu_pathtracer.PathTracer.Material;
using Vector3 = System.Numerics.Vector3;

// Initialize ILGPU
using var context = Context.CreateDefault();
using var accelerator = context.GetPreferredDevice(preferCPU: false).CreateAccelerator(context);

// Initialize Raylib window
const int width = 800;
const int height = 600;
using var window = new Window(accelerator, width, height);

// Pathtracing kernel
var kernel = accelerator.LoadAutoGroupedKernel<
    Index2D, Texture2d, Camera, ArrayView<Sphere>, uint
>(Kernel);

using var spheresBuffer = accelerator.Allocate1D([
    // Red diffuse
    new Sphere(Center: new(-2, 0, 2), Radius: 1, new Material(Color: new(0.95f, 0.25f, 0.25f))),
    // Reflective
    new Sphere(Center: new(0, 0, 4), Radius: 1, new Material(Color: new(1), Roughness: 0f)),
    // Emissive
    new Sphere(Center: new(2, 0.5f, 2), Radius: 0.9f, new Material(Color: new(0.95f, 0.85f, 0.75f), Light: 0.75f)),
    // Sun
    new Sphere(Center: new(-20, 40, -20), Radius: 10, new Material(Color: new(0.9f, 0.1f, 0), Light: 20)),
    // Ground
    new Sphere(Center: new(0, -101, 0), Radius: 100, new Material(Color: new(0.65f)))
]);

var raylibCamera = new Camera3D(
    position: new Vector3(0, 2.5f, -3.5f),
    fovY: 60f,
    target: new Vector3(0, 0.75f, 0),
    up: Vector3.UnitY,
    projection: CameraProjection.Perspective
);

var frameIndex = 0u;
while (window.Running)
{
    // Update raylib camera with input
    if (Raylib.IsMouseButtonDown(MouseButton.Left))
    {
        Raylib.HideCursor();
        Raylib.UpdateCamera(ref raylibCamera, CameraMode.Free);

        // Reset pathtracer accumulation when moving camera
        frameIndex = 0;
    }
    else
    {
        Raylib.ShowCursor();
    }

    // Update camera state
    var kernelCamera = new Camera();
    kernelCamera.Forward = Raylib.GetCameraForward(ref raylibCamera);
    kernelCamera.Right = Raylib.GetCameraRight(ref raylibCamera);
    kernelCamera.Up = -Vector3.Cross(kernelCamera.Forward, kernelCamera.Right);
    kernelCamera.Position = raylibCamera.Position;
    kernelCamera.TanHalfFovY = XMath.Tan(XMath.DegToRad(raylibCamera.FovY) * 0.5f);
    kernelCamera.TanHalfFovX = kernelCamera.TanHalfFovY * ((float)width / height);
    kernelCamera.InvWidth = 1f / width;
    kernelCamera.InvHeight = 1f / height;

    // Run kernel
    var coord = new Index2D(width, height);
    kernel(accelerator.DefaultStream, coord, window.DeviceScreenTexture, kernelCamera, spheresBuffer.View, frameIndex);
    frameIndex++;
    accelerator.Synchronize();

    // Draw to window
    window.Flush();
}