using System.Runtime.InteropServices;
using LibVLCSharp.Shared;
using Player = LibVLCSharp.Shared.MediaPlayer;

namespace Asmr;

// Pixel copies keep subtitles and the mini player on the same WPF visual tree.
public sealed class Engine : IDisposable
{
    readonly LibVLC vlc;
    readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
    public Player Player
    {
        get;
    }
    Media? media;
    public string FileName = "";
    int generation;
    IntPtr pixels;
    int width, height, stride;
    readonly object gate = new();
    int queued;
    byte[] snapshot = [];
    WriteableBitmap? frame;
    public event Action<BitmapSource?>? Frame;
    public event Action? Ended, Failed, Ready;
    public Engine(bool silent = false)
    {
        Core.Initialize(Path.Combine(AppContext.BaseDirectory, "libvlc", "win-x64"));
        var args = new List<string> { "--no-metadata-network-access", "--no-video-title-show", "--no-sub-autodetect-file", "--no-spu", "--no-osd", "--no-stats", "--quiet", "--no-plugins-cache" };
        if (silent)
            args.Add("--aout=dummy");
        vlc = new LibVLC(args.ToArray());
        Player = new Player(vlc);
        Player.SetVideoFormatCallbacks(Setup, Cleanup);
        Player.SetVideoCallbacks(Lock, Unlock, Display);
        Player.EndReached += (_, _) => Later(() => Ended?.Invoke());
        Player.EncounteredError += (_, _) => Later(() => Failed?.Invoke());
        Player.Playing += (_, _) => Later(() => Ready?.Invoke());
    }
    void Later(Action action)
    {
        var gen = generation;
        ui.BeginInvoke(() => { if (gen == generation && media != null) action(); });
    }
    public void Open(string path, bool video)
    {
        Stop();
        FileName = path;
        media = new Media(vlc, path, FromType.FromPath);
        if (!video)
            media.AddOption(":no-video");
        media.AddOption(":no-spu");
        if (!Player.Play(media))
            Later(() => Failed?.Invoke());
    }
    public void Stop()
    {
        if (media != null)
        {
            Player.Stop();
            media.Dispose();
            media = null;
        }
        generation++;
        FileName = "";
        frame = null;
        Frame?.Invoke(null);
    }
    uint Setup(ref IntPtr opaque, IntPtr chroma, ref uint w, ref uint h, ref uint pitches, ref uint lines)
    {
        if (w == 0 || h == 0)
            return 0;
        double scale = Math.Min(1, Math.Min(1920d / w, 1080d / h));
        lock (gate)
        {
            width = (int)(w = Math.Max(1, (uint)(w * scale)));
            height = (int)(h = Math.Max(1, (uint)(h * scale)));
            stride = (int)(pitches = (w * 4 + 31) & ~31u);
            lines = (h + 31) & ~31u;
            Marshal.Copy(Encoding.ASCII.GetBytes("RV32"), 0, chroma, 4);
            if (pixels != IntPtr.Zero)
                Marshal.FreeHGlobal(pixels);
            pixels = Marshal.AllocHGlobal(stride * (int)lines);
        }
        return 1;
    }
    IntPtr Lock(IntPtr opaque, IntPtr planes)
    {
        Marshal.WriteIntPtr(planes, pixels);
        return IntPtr.Zero;
    }
    void Unlock(IntPtr opaque, IntPtr picture, IntPtr planes)
    {
    }
    void Display(IntPtr opaque, IntPtr picture)
    {
        if (Interlocked.Exchange(ref queued, 1) != 0)
            return;
        var gen = generation;
        lock (gate)
        {
            if (pixels == IntPtr.Zero)
            {
                Interlocked.Exchange(ref queued, 0);
                return;
            }
            if (snapshot.Length != stride * height)
                snapshot = new byte[stride * height];
            Marshal.Copy(pixels, snapshot, 0, snapshot.Length);
        }
        ui.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            try
            {
                lock (gate)
                {
                    if (gen != generation || pixels == IntPtr.Zero || snapshot.Length != stride * height)
                        return;
                    bool fresh = frame == null || frame.PixelWidth != width || frame.PixelHeight != height;
                    if (fresh)
                        frame = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr32, null);
                    frame!.WritePixels(new Int32Rect(0, 0, width, height), snapshot, stride, 0);
                    if (fresh)
                        Frame?.Invoke(frame);
                }
            }
            finally { Interlocked.Exchange(ref queued, 0); }
        }));
    }
    void Cleanup(ref IntPtr opaque)
    {
        lock (gate)
        {
            if (pixels != IntPtr.Zero)
                Marshal.FreeHGlobal(pixels);
            pixels = IntPtr.Zero;
        }
    }
    public void Dispose()
    {
        Stop();
        Player.Dispose();
        vlc.Dispose();
        IntPtr ptr = IntPtr.Zero;
        Cleanup(ref ptr);
    }
}
