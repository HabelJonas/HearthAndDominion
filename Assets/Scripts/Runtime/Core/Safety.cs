using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearthAndDominion
{
    /// <summary>What the engine (6000.7) gets wrong with Vulkan on Linux, and what the game does about it.</summary>
    static class Safety
    {
        const int Every = 100; const long Page = 4096, Plenty = 3L << 30, Leap = 1L << 30; // milliseconds, then bytes
        static readonly byte[] text = new byte[128];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin()
        {
            if (Application.isEditor || Application.platform != RuntimePlatform.LinuxPlayer) return; var words = Environment.GetCommandLineArgs();
            try { Connections(out bool wayland, out _); if (NeedsOpenGL(SystemInfo.graphicsDeviceType, wayland, words)) StartAgain(words); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { Debug.LogWarning(e.Message); }
            new Thread(Watch) { IsBackground = true, Name = "Guard" }.Start();
        }

        // ---------- a window on Wayland ----------
        /// <summary>The engine puts an OpenGL surface on its window before Vulkan gets it. When the window is on Wayland, with an NVIDIA card, desktops such as Hyprland and sway close the game for that at once ("Surface already has a fifo"). OpenGL works there. The window is on X11 wherever there is one, unless the player has set SDL_VIDEODRIVER=wayland.</summary>
        internal static bool NeedsOpenGL(GraphicsDeviceType system, bool wayland, string[] words) => system == GraphicsDeviceType.Vulkan && wayland && Array.IndexOf(words, "-force-vulkan") < 0;

        /// <summary>The same process becomes a new game, so whoever started it notices nothing. Only comes back if that fails.</summary>
        static void StartAgain(string[] words)
        {
            Debug.Log("The window is on Wayland, so the game starts again with OpenGL."); var again = new string[words.Length + 2]; words.CopyTo(again, 0); again[words.Length] = "-force-glcore"; // the last one stays null
            execv("/proc/self/exe", again); Debug.LogWarning($"Could not start again, error {Marshal.GetLastWin32Error()}");
        }
        [DllImport("libc", SetLastError = true)] static extern int execv(string path, string[] words);

        // ---------- a desktop that goes away ----------
        /// <summary>When the desktop ends or crashes, the engine does not end the game: it hangs for ever, or takes three gigabytes of memory a second. The scripts stand still then, so a thread of its own keeps watch.</summary>
        static void Watch()
        {
            try
            {
                using var file = new FileStream("/proc/self/statm", FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1); var second = new long[1000 / Every]; int cut = 0;
                for (int i = 0; ; i = (i + 1) % second.Length)
                {
                    long now = InUse(file); if (Runaway(second[i], now)) { Debug.LogError($"Memory went from {second[i] >> 20} to {now >> 20} MB within a second. The game ends here, before it takes the whole computer with it."); End(); }
                    if (i == 0) { Connections(out _, out bool dead); cut = dead ? cut + 1 : 0; } if (cut == 4) { Debug.LogWarning("The desktop is gone, and the game with it."); End(); } // it had time to end by itself
                    second[i] = now; Thread.Sleep(Every);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or DllNotFoundException or EntryPointNotFoundException) { Debug.LogWarning($"Nobody keeps watch: {e.Message}"); }
        }
        static void End() => System.Diagnostics.Process.GetCurrentProcess().Kill();

        /// <summary>Goes through the connections of this process. wayland: one of them leads there, which only happens when the window is on Wayland, while the graphics driver opens some to X11 in any case. cut: there are some to a desktop, and all of them are dead.</summary>
        static void Connections(out bool wayland, out bool cut)
        {
            wayland = cut = false; bool alive = false;
            for (int i = 0; i < 1024; i++)
            {
                int n = name.Length; if (getpeername(i, name, ref n) != 0) continue; var to = LeadsTo(name, n); if (to == Desktop.None) continue; wayland |= to == Desktop.Wayland;
                var line = new Line { File = i }; if (poll(ref line, 1, 0) > 0 && (line.Happened & HungUp) != 0) cut = true; else alive = true;
            }
            cut &= !alive;
        }
        internal enum Desktop { None, X11, Wayland }

        /// <summary>The address of a socket: two bytes for its kind, then a path such as /tmp/.X11-unix/X0 or /run/user/1000/wayland-1.</summary>
        internal static Desktop LeadsTo(byte[] address, int length)
        {
            var a = address.AsSpan(0, Mathf.Clamp(length, 0, address.Length)); if (a.Length < 3 || a[0] != 1 || a[1] != 0) return Desktop.None;
            return a.IndexOf(x11Path) > 0 ? Desktop.X11 : a.IndexOf(waylandPath) > 0 ? Desktop.Wayland : Desktop.None;
        }
        static readonly byte[] name = new byte[112], x11Path = Encoding.ASCII.GetBytes(".X11-unix/X"), waylandPath = Encoding.ASCII.GetBytes("/wayland-"); const short HungUp = 0x10;
        [StructLayout(LayoutKind.Sequential)] struct Line { public int File; public short Wanted, Happened; }
        [DllImport("libc")] static extern int getpeername(int file, [Out] byte[] address, ref int length);
        [DllImport("libc")] static extern int poll(ref Line lines, ulong count, int wait);

        /// <summary>The biggest match needs about one gigabyte. One that merely grows slowly is never ended.</summary>
        internal static bool Runaway(long aSecondAgo, long now) => now > Plenty && aSecondAgo > 0 && now - aSecondAgo > Leap;

        /// <summary>The second number in the file: pages in main memory. Read without garbage, ten times a second.</summary>
        static long InUse(FileStream file)
        {
            file.Position = 0; int n = file.Read(text, 0, text.Length), i = Array.IndexOf(text, (byte)' ', 0, n) + 1; long pages = 0;
            for (; i > 0 && i < n && text[i] >= '0' && text[i] <= '9'; i++) pages = pages * 10 + text[i] - '0'; return pages * Page;
        }
    }
}
