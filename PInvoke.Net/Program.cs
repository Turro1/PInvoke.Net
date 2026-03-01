using System.Runtime.InteropServices;
using System.Text;

class Program
{
    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    delegate bool EnumWindowProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    static extern IntPtr GetParent(IntPtr hWnd);

    static readonly List<IntPtr> _childWindows = new();

    static bool EnumCallback(IntPtr hWnd, IntPtr lParam)
    {
        _childWindows.Add(hWnd);
        return true;
    }

    static string GetClass(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    static string GetText(IntPtr hWnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    static int GetDepth(IntPtr hWnd, IntPtr root)
    {
        int depth = 0;
        IntPtr current = hWnd;
        while (current != IntPtr.Zero && current != root)
        {
            current = GetParent(current);
            depth++;
        }
        return depth;
    }

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== Инспектор элементов окна PInvokeWPF (P/Invoke) ===\n");

        IntPtr targetWindow = IntPtr.Zero;

        for (int i = 5; i <= 15; i++)
        {
            targetWindow = FindWindow(null, $"PInvokeWPF — Тестовое окно ({i} элементов)");
            if (targetWindow != IntPtr.Zero)
                break;
        }

        if (targetWindow == IntPtr.Zero)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Окно PInvokeWPF не найдено!");
            Console.WriteLine("Убедитесь, что приложение PInvokeWpf запущено.");
            Console.ResetColor();
            return;
        }

        string windowTitle = GetText(targetWindow);
        string windowClass = GetClass(targetWindow);
        GetWindowRect(targetWindow, out RECT windowRect);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Окно найдено!");
        Console.ResetColor();
        Console.WriteLine($"  Заголовок : {windowTitle}");
        Console.WriteLine($"  Класс     : {windowClass}");
        Console.WriteLine($"  Позиция   : ({windowRect.Left}, {windowRect.Top})");
        Console.WriteLine($"  Размер    : {windowRect.Right - windowRect.Left} x {windowRect.Bottom - windowRect.Top}");
        Console.WriteLine();

        Console.WriteLine("Дочерние элементы окна:");
        Console.WriteLine(new string('─', 80));

        _childWindows.Clear();
        EnumChildWindows(targetWindow, EnumCallback, IntPtr.Zero);

        if (_childWindows.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  (дочерних элементов не найдено)");
            Console.ResetColor();
        }
        else
        {
            Console.WriteLine($"  Найдено дочерних элементов: {_childWindows.Count}\n");

            int index = 1;
            foreach (IntPtr child in _childWindows)
            {
                string className = GetClass(child);
                string text = GetText(child);
                bool visible = IsWindowVisible(child);
                GetWindowRect(child, out RECT rect);
                int depth = GetDepth(child, targetWindow);

                string indent = new string(' ', depth * 2);

                Console.ForegroundColor = visible ? ConsoleColor.White : ConsoleColor.DarkGray;
                Console.Write($"  {indent}[{index}] ");

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write(className);

                if (!string.IsNullOrEmpty(text))
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.Write($" \"{text}\"");
                }

                Console.ForegroundColor = ConsoleColor.DarkGray;
                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;
                Console.Write($"  [{rect.Left},{rect.Top} {width}x{height}]");

                if (!visible)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.Write(" (скрыт)");
                }

                Console.ResetColor();
                Console.WriteLine();
                index++;
            }
        }

        Console.WriteLine(new string('─', 80));
        Console.WriteLine("\nГотово.");
    }
}
