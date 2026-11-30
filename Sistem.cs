using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

// İşletim sisteminden ölçüm okur. Windows ve Linux desteklenir.
static class Sistem
{
    // İşlemcinin açılıştan beri geçirdiği boşta ve toplam süre
    public static (long Bosta, long Toplam) IslemciSayaci()
    {
        if (OperatingSystem.IsWindows())
        {
            GetSystemTimes(out long bosta, out long cekirdek, out long kullanici);
            return (bosta, cekirdek + kullanici); // çekirdek süresi boşta süresini de içerir
        }

        if (OperatingSystem.IsLinux())
        {
            long[] d = File.ReadLines("/proc/stat").First()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Skip(1).Take(8).Select(long.Parse).ToArray();
            return (d[3] + d[4], d.Sum());
        }

        return (0, 0);
    }

    // Bayt cinsinden kullanılan ve toplam bellek
    public static (double Kullanilan, double Toplam) Bellek()
    {
        if (OperatingSystem.IsWindows())
        {
            var m = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            GlobalMemoryStatusEx(ref m);
            return (m.TotalPhys - m.AvailPhys, m.TotalPhys);
        }

        if (OperatingSystem.IsLinux())
        {
            double Oku(string ad) => 1024 * double.Parse(
                File.ReadLines("/proc/meminfo").First(s => s.StartsWith(ad + ":"))
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]);

            double toplam = Oku("MemTotal");
            return (toplam - Oku("MemAvailable"), toplam);
        }

        return (0, 0);
    }

    public static List<(string Ad, double Kullanilan, double Toplam)> Diskler()
    {
        var liste = new List<(string, double, double)>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (!d.IsReady || d.DriveType != DriveType.Fixed || d.TotalSize <= 0) continue;
                if (d.DriveFormat is "squashfs" or "overlayfs") continue;
                liste.Add((d.Name, d.TotalSize - d.TotalFreeSpace, d.TotalSize));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return liste.Take(4).ToList();
    }

    // Tüm ağ kartlarından alınan ve gönderilen toplam bayt
    public static (long Alinan, long Gonderilen) Ag()
    {
        long alinan = 0, gonderilen = 0;
        foreach (var k in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (k.OperationalStatus != OperationalStatus.Up ||
                k.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            try
            {
                var s = k.GetIPStatistics();
                alinan += s.BytesReceived;
                gonderilen += s.BytesSent;
            }
            catch (NetworkInformationException) { }
        }
        return (alinan, gonderilen);
    }

    // Eski Windows konsolunda renk kodlarını etkinleştirir
    public static void RenkleriAc()
    {
        if (!OperatingSystem.IsWindows()) return;
        IntPtr cikis = GetStdHandle(-11);
        if (GetConsoleMode(cikis, out uint mod)) SetConsoleMode(cikis, mod | 0x0004);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus
    {
        public uint Length, MemoryLoad;
        public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile,
                     TotalVirtual, AvailVirtual, AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int handle);
    [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr handle, out uint mode);
    [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr handle, uint mode);
}
