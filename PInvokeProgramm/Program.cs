using System.Runtime.InteropServices;
using System.Text;

class Program
{
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESSENTRY32
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    const uint TH32CS_SNAPPROCESS = 0x00000002;
    const int INVALID_HANDLE_VALUE = -1;

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr hObject);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    static List<(uint pid, string name)> GetRunningProcesses()
    {
        var processes = new List<(uint, string)>();

        IntPtr snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snapshot == (IntPtr)INVALID_HANDLE_VALUE)
            return processes;

        try
        {
            var entry = new PROCESSENTRY32();
            entry.dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>();

            if (Process32First(snapshot, ref entry))
            {
                do
                {
                    processes.Add((entry.th32ProcessID, entry.szExeFile));
                } while (Process32Next(snapshot, ref entry));
            }
        }
        finally
        {
            CloseHandle(snapshot);
        }

        return processes;
    }

    static (string title, uint pid) GetActiveWindow()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return ("(нет)", 0);

        var sb = new StringBuilder(256);
        GetWindowText(hwnd, sb, sb.Capacity);

        GetWindowThreadProcessId(hwnd, out uint pid);

        string title = sb.Length > 0 ? sb.ToString() : "(без заголовка)";
        return (title, pid);
    }

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== Мониторинг процессов (P/Invoke) ===");
        Console.WriteLine("Нажмите Ctrl+C для выхода.\n");

        var knownPids = new HashSet<uint>();
        string lastActiveTitle = "";

        foreach (var (pid, name) in GetRunningProcesses())
            knownPids.Add(pid);

        Console.WriteLine($"Обнаружено {knownPids.Count} процессов при старте.\n");

        while (true)
        {
            var currentProcesses = GetRunningProcesses();
            var currentPids = new HashSet<uint>();

            foreach (var (pid, name) in currentProcesses)
            {
                currentPids.Add(pid);
                if (!knownPids.Contains(pid))
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[+] Новый процесс: {name} (PID: {pid})");
                    Console.ResetColor();
                }
            }

            foreach (uint pid in knownPids)
            {
                if (!currentPids.Contains(pid))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[-] Процесс завершён (PID: {pid})");
                    Console.ResetColor();
                }
            }

            knownPids = currentPids;

            var (title, activePid) = GetActiveWindow();
            if (title != lastActiveTitle)
            {
                string processName = "unknown";
                foreach (var (pid, name) in currentProcesses)
                {
                    if (pid == activePid)
                    {
                        processName = name;
                        break;
                    }
                }

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"[*] Активное окно: \"{title}\" — {processName} (PID: {activePid})");
                Console.ResetColor();
                lastActiveTitle = title;
            }

            Thread.Sleep(1000);
        }
    }
}
