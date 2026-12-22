// src/LocalShot/Capture/DesktopDuplication.cs
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LocalShot.Capture;

/// <summary>
/// Один кадр монітора через DXGI Desktop Duplication. API вбудований у Windows і не втручається в процес гри.
/// COM викликається напряму через vtable, щоб не додавати сторонніх пакетів:
/// їх відсутність є критерієм приватності. Індекси методів узято з порядку оголошень у dxgi.h, dxgi1_2.h і d3d11.h.
/// </summary>
internal static unsafe class DesktopDuplication
{
    private const int DxgiErrorWaitTimeout = unchecked((int)0x887A0027);
    private const int FormatBgra8 = 87;
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(500);

    private static readonly Guid IidFactory1 = new("770aae78-f26f-4dba-a829-253c83d1b387");
    private static readonly Guid IidOutput1 = new("00cddea8-939b-4b83-a340-a685226666cc");
    private static readonly Guid IidTexture2D = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");

    [DllImport("dxgi.dll")]
    private static extern int CreateDXGIFactory1(in Guid iid, out IntPtr factory);

    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(
        IntPtr adapter, int driverType, IntPtr software, uint flags, IntPtr featureLevels, uint featureLevelCount,
        uint sdkVersion, out IntPtr device, IntPtr featureLevel, out IntPtr context);

    /// <summary>Повертає null, якщо DXGI недоступний або кадр не надійшов: тоді викликач бере GDI.</summary>
    public static Bitmap? TryCapture(string deviceName)
    {
        try
        {
            return Capture(deviceName);
        }
        catch (Exception e) when (e is COMException or DllNotFoundException or EntryPointNotFoundException)
        {
            Debug.WriteLine($"Desktop Duplication недоступний: {e.Message}");
            return null;
        }
    }

    private static Bitmap? Capture(string deviceName)
    {
        Check(CreateDXGIFactory1(IidFactory1, out var factoryPtr));
        using var factory = new ComRef(factoryPtr);

        for (uint a = 0; ; a++)
        {
            IntPtr adapterPtr;
            // IDXGIFactory1::EnumAdapters1
            if (((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)factory.Method(12))(factory, a, &adapterPtr) < 0)
            {
                return null;
            }

            using var adapter = new ComRef(adapterPtr);
            for (uint o = 0; ; o++)
            {
                IntPtr outputPtr;
                // IDXGIAdapter::EnumOutputs
                if (((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)adapter.Method(7))(adapter, o, &outputPtr) < 0)
                {
                    break;
                }

                using var output = new ComRef(outputPtr);
                OutputDesc desc;
                // IDXGIOutput::GetDesc
                Check(((delegate* unmanaged[Stdcall]<IntPtr, OutputDesc*, int>)output.Method(7))(output, &desc));
                if (new string(desc.DeviceName) == deviceName)
                {
                    return CaptureOutput(adapter, output, desc.Rotation);
                }
            }
        }
    }

    private static Bitmap? CaptureOutput(ComRef adapter, ComRef output, int rotation)
    {
        // Пристрій має належати тому самому адаптеру, що й монітор, тому тип драйвера D3D_DRIVER_TYPE_UNKNOWN.
        Check(D3D11CreateDevice(adapter, 0, 0, 0x20 /* BGRA_SUPPORT */, 0, 0, 7, out var devicePtr, 0, out var contextPtr));
        using var device = new ComRef(devicePtr);
        using var context = new ComRef(contextPtr);
        using var output1 = output.Query(IidOutput1);

        IntPtr duplicationPtr;
        // IDXGIOutput1::DuplicateOutput
        Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr*, int>)output1.Method(22))(output1, device, &duplicationPtr));
        using var duplication = new ComRef(duplicationPtr);

        Bitmap? latest = null;
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < Timeout)
        {
            FrameInfo info;
            IntPtr resourcePtr;
            // IDXGIOutputDuplication::AcquireNextFrame
            int hr = ((delegate* unmanaged[Stdcall]<IntPtr, uint, FrameInfo*, IntPtr*, int>)duplication.Method(8))(
                duplication, 100, &info, &resourcePtr);
            if (hr == DxgiErrorWaitTimeout)
            {
                // Нерухомий екран нових кадрів не дає, тож уже отриманий кадр і є актуальним.
                if (latest is not null)
                {
                    break;
                }

                continue;
            }

            Check(hr);
            using (var resource = new ComRef(resourcePtr))
            using (var texture = resource.Query(IidTexture2D))
            {
                latest?.Dispose();
                latest = ReadTexture(device, context, texture);
            }

            // IDXGIOutputDuplication::ReleaseFrame
            ((delegate* unmanaged[Stdcall]<IntPtr, int>)duplication.Method(14))(duplication);

            // LastPresentTime == 0 означає лише рух курсора: такий перший кадр може ще не мати зображення.
            if (info.LastPresentTime != 0)
            {
                break;
            }
        }

        // DXGI віддає зображення до повороту монітора.
        latest?.RotateFlip(rotation switch
        {
            2 => RotateFlipType.Rotate90FlipNone,
            3 => RotateFlipType.Rotate180FlipNone,
            4 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone,
        });
        return latest;
    }

    private static Bitmap? ReadTexture(ComRef device, ComRef context, ComRef texture)
    {
        TextureDesc desc;
        // ID3D11Texture2D::GetDesc
        ((delegate* unmanaged[Stdcall]<IntPtr, TextureDesc*, void>)texture.Method(10))(texture, &desc);
        if (desc.Format != FormatBgra8)
        {
            return null;
        }

        // Текстура кадру недоступна для CPU, тому копіюється у проміжну STAGING-текстуру.
        desc.MipLevels = 1;
        desc.ArraySize = 1;
        desc.Usage = 3;
        desc.BindFlags = 0;
        desc.CpuAccessFlags = 0x20000;
        desc.MiscFlags = 0;
        IntPtr stagingPtr;
        // ID3D11Device::CreateTexture2D
        Check(((delegate* unmanaged[Stdcall]<IntPtr, TextureDesc*, IntPtr, IntPtr*, int>)device.Method(5))(
            device, &desc, 0, &stagingPtr));
        using var staging = new ComRef(stagingPtr);

        // ID3D11DeviceContext::CopyResource
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, void>)context.Method(47))(context, staging, texture);

        Mapped mapped;
        // ID3D11DeviceContext::Map
        Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int, uint, Mapped*, int>)context.Method(14))(
            context, staging, 0, 1 /* D3D11_MAP_READ */, 0, &mapped));
        try
        {
            int width = (int)desc.Width, height = (int)desc.Height;
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppRgb);
            var data = bitmap.LockBits(new(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < height; y++)
            {
                new ReadOnlySpan<byte>((byte*)mapped.Data + (long)y * mapped.RowPitch, width * 4)
                    .CopyTo(new Span<byte>((byte*)data.Scan0 + (long)y * data.Stride, width * 4));
            }

            bitmap.UnlockBits(data);
            return bitmap;
        }
        finally
        {
            // ID3D11DeviceContext::Unmap
            ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, void>)context.Method(15))(context, staging, 0);
        }
    }

    /// <summary>
    /// Завжди COMException. Marshal.ThrowExceptionForHR для частини кодів кидає інші типи
    /// (UnauthorizedAccessException, NotImplementedException), і запасний шлях через GDI не спрацював би.
    /// </summary>
    private static void Check(int hr)
    {
        if (hr < 0)
        {
            throw new COMException($"DXGI/D3D11: 0x{hr:X8}", hr);
        }
    }

    /// <summary>Власник одного COM-посилання.</summary>
    private sealed class ComRef(IntPtr pointer) : IDisposable
    {
        public static implicit operator IntPtr(ComRef reference) => reference.Pointer;

        private IntPtr Pointer { get; } = pointer;

        public void* Method(int index) => (*(void***)Pointer)[index];

        public ComRef Query(Guid iid)
        {
            Check(Marshal.QueryInterface(Pointer, in iid, out var result));
            return new ComRef(result);
        }

        public void Dispose() => Marshal.Release(Pointer);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct OutputDesc
    {
        public fixed char DeviceName[32];
        public int Left, Top, Right, Bottom;
        public int AttachedToDesktop;
        public int Rotation;
        public IntPtr Monitor;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FrameInfo
    {
        public long LastPresentTime, LastMouseUpdateTime;
        public uint AccumulatedFrames;
        public int RectsCoalesced, ProtectedContentMaskedOut;
        public int PointerX, PointerY, PointerVisible;
        public uint TotalMetadataBufferSize, PointerShapeBufferSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TextureDesc
    {
        public uint Width, Height, MipLevels, ArraySize;
        public int Format;
        public uint SampleCount, SampleQuality;
        public int Usage;
        public uint BindFlags, CpuAccessFlags, MiscFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Mapped
    {
        public IntPtr Data;
        public uint RowPitch, DepthPitch;
    }
}
