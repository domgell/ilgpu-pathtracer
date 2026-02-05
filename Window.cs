using ILGPU;
using ILGPU.Runtime;
using Raylib_cs;

namespace ilgpu_pathtracer;

public class Window : IDisposable
{
    public int Width { get; }
    public int Height { get; }
    private readonly MemoryBuffer1D<float, Stride1D.Dense> _deviceScreenBuffer;
    private readonly float[] _hostScreenBuffer;
    private readonly Texture2D _screenTexture;

    public readonly Texture2d DeviceScreenTexture;
    
    public Window(Accelerator accelerator, int width, int height)
    {
        Raylib.SetTraceLogLevel(TraceLogLevel.Error);
        Raylib.InitWindow(width, height, "");

        Width = width;
        Height = height;

        _hostScreenBuffer = new float[Width * Height * 4];
        var screenImage = Raylib.GenImageColor(width, height, Color.Black);
        Raylib.ImageFormat(ref screenImage, PixelFormat.UncompressedR32G32B32A32);
        _screenTexture = Raylib.LoadTextureFromImage(screenImage);
        Raylib.UnloadImage(screenImage);

        _deviceScreenBuffer = accelerator.Allocate1D<float>(Width * Height * 4);
        DeviceScreenTexture = new Texture2d(_deviceScreenBuffer.View, Width, Height);
    }

    public void Flush()
    {
        // Get GPU screen buffer onto CPU screen buffer
        _deviceScreenBuffer.CopyToCPU(_hostScreenBuffer);

        // Load CPU screen buffer into Raylib texture
        unsafe
        {
            fixed (float* screenBufferPtr = _hostScreenBuffer)
            {
                Raylib.UpdateTexture(_screenTexture, screenBufferPtr);
            }
        }

        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        Raylib.DrawTexture(_screenTexture, 0, 0, Color.White);
        Raylib.DrawFPS(10, 10);
        Raylib.EndDrawing();
    }

    public bool Running => !Raylib.WindowShouldClose();

    public void Dispose()
    {
        _deviceScreenBuffer.Dispose();
        Raylib.UnloadTexture(_screenTexture);
        Raylib.CloseWindow();
    }
}