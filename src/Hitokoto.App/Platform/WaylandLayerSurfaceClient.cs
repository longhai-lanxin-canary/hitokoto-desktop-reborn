using System.Diagnostics;
using System.Text;

namespace Hitokoto.App.Platform;

/// <summary>
/// Drives platform/linux/layer-shell-helper: a native Wayland process that renders
/// the sentence into a zwlr_layer_shell_v1 background surface. Avalonia's own
/// Wayland backend cannot create layer surfaces, so desktop-widget mode on
/// wlroots/KWin compositors is delegated to this companion process.
/// </summary>
internal sealed class WaylandLayerSurfaceClient : IDisposable
{
    private readonly object _gate = new();
    private Process? _process;
    private StreamWriter? _writer;

    public bool IsActive => _process is { HasExited: false } && _writer is not null;

    public static WaylandLayerSurfaceClient? TryStart()
    {
        var path = FindHelper();
        if (path is null)
        {
            return null;
        }

        try
        {
            var info = new ProcessStartInfo(path)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            var process = Process.Start(info);
            if (process is null)
            {
                return null;
            }

            // The helper prints READY once the layer-shell global is bound and the
            // first commit succeeded. Compositors without the protocol exit with 2.
            var ready = process.StandardOutput.ReadLineAsync();
            if (Task.WaitAny(new Task[] { ready }, 900) != 0 || ready.Result != "READY")
            {
                TryKill(process);
                return null;
            }

            return new WaylandLayerSurfaceClient
            {
                _process = process,
                _writer = new StreamWriter(process.StandardInput.BaseStream, new UTF8Encoding(false))
                {
                    AutoFlush = true,
                },
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void SetContent(string text, int fontSize, double opacity, int width, int height)
    {
        var safe = text.Replace('\r', ' ').Replace('\n', ' ');
        Send($"SIZE {Math.Max(200, width)} {Math.Max(40, height)}");
        Send($"FONT {Math.Clamp(fontSize, 8, 200)}");
        Send($"OPACITY {Math.Clamp(opacity, 0.0, 1.0):F2}");
        Send($"TEXT {safe}");
    }

    public void Show() => Send("SHOW");

    public void Hide() => Send("HIDE");

    private void Send(string line)
    {
        lock (_gate)
        {
            if (!IsActive)
            {
                return;
            }
            try
            {
                _writer!.WriteLine(line);
            }
            catch (Exception)
            {
                Stop();
            }
        }
    }

    private void Stop()
    {
        lock (_gate)
        {
            var process = _process;
            _process = null;
            _writer = null;
            if (process is null)
            {
                return;
            }
            try
            {
                if (!process.HasExited)
                {
                    process.StandardInput.BaseStream.Flush();
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (Exception)
            {
                // Best effort only; the companion process is not critical.
            }
            finally
            {
                process.Dispose();
            }
        }
    }

    public void Dispose() => Stop();

    private static string? FindHelper()
    {
        var candidates = new List<string>();
        var fromEnv = Environment.GetEnvironmentVariable("HITOKOTO_LAYER_HELPER");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            candidates.Add(fromEnv);
        }
        candidates.Add(Path.Combine(AppContext.BaseDirectory, "hitokoto-layer-helper"));
        candidates.Add("/usr/local/bin/hitokoto-layer-helper");
        candidates.Add("/usr/bin/hitokoto-layer-helper");
        return candidates.FirstOrDefault(File.Exists);
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception)
        {
            // ignore
        }
        finally
        {
            process.Dispose();
        }
    }
}
