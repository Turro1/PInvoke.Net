using System.Runtime.InteropServices;
using System.Text;

class Program
{
    // ========================================================================================
    // ЭТАП 1: Структура RECT для получения координат и размеров окна/элемента.
    // Содержит координаты левого верхнего и правого нижнего углов в пикселях экрана.
    // ========================================================================================
    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    // ========================================================================================
    // ЭТАП 2: Делегат для callback-функции, вызываемой EnumChildWindows
    // для каждого найденного дочернего окна. Возвращает true, чтобы продолжить перечисление.
    // ========================================================================================
    delegate bool EnumWindowProc(IntPtr hWnd, IntPtr lParam);

    // ========================================================================================
    // ЭТАП 3: P/Invoke-объявления функций из user32.dll
    //
    // FindWindow — ищет окно верхнего уровня по имени класса и/или заголовку.
    //   Возвращает дескриптор (HWND) найденного окна или IntPtr.Zero.
    //
    // EnumChildWindows — перечисляет все дочерние окна указанного родительского окна.
    //   Для каждого дочернего окна вызывает callback-функцию (делегат EnumWindowProc).
    //
    // GetClassName — получает имя Win32-класса окна (например, "Button", "TextBox").
    //   WPF использует свои классы, но Win32 всё равно видит иерархию HWND.
    //
    // GetWindowText — извлекает текст/заголовок окна или элемента управления.
    //
    // GetWindowRect — получает экранные координаты окна (структура RECT).
    //
    // IsWindowVisible — проверяет, видим ли элемент на экране.
    //
    // GetParent — возвращает дескриптор родительского окна.
    //   Используется для построения дерева вложенности элементов.
    // ========================================================================================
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

    // ========================================================================================
    // ЭТАП 4: Хранилище найденных элементов
    // Список дескрипторов всех дочерних окон, найденных через EnumChildWindows.
    // ========================================================================================
    static readonly List<IntPtr> _childWindows = new();

    // ========================================================================================
    // ЭТАП 5: Callback-функция для EnumChildWindows
    // Вызывается системой для каждого дочернего окна. Мы просто добавляем
    // дескриптор в список и возвращаем true, чтобы перечисление продолжалось.
    // ========================================================================================
    static bool EnumCallback(IntPtr hWnd, IntPtr lParam)
    {
        _childWindows.Add(hWnd);
        return true; // продолжить перечисление
    }

    // ========================================================================================
    // ЭТАП 6: Вспомогательные методы для получения информации об элементе
    // ========================================================================================

    // Получает имя Win32-класса элемента (например, "Button", "TextBox")
    static string GetClass(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    // Получает текст/заголовок элемента
    static string GetText(IntPtr hWnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    // ========================================================================================
    // ЭТАП 7: Вычисление глубины вложенности элемента
    // Поднимаемся по цепочке GetParent от элемента до корневого окна,
    // считая количество уровней. Это нужно для отступов при выводе дерева.
    // ========================================================================================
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

    // ========================================================================================
    // ЭТАП 8: Главная точка входа
    // Алгоритм:
    //   1. Ищем окно PInvokeWPF по частичному совпадению заголовка через FindWindow.
    //   2. Если окно не найдено — выводим сообщение и завершаем работу.
    //   3. Перечисляем все дочерние элементы окна через EnumChildWindows.
    //   4. Для каждого элемента получаем: класс, текст, координаты, видимость, глубину.
    //   5. Выводим дерево элементов с отступами по глубине вложенности.
    // ========================================================================================
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== Инспектор элементов окна PInvokeWPF (P/Invoke) ===\n");

        // --- Шаг 1: Ищем окно PInvokeWPF ---
        // FindWindow ищет точное совпадение заголовка, поэтому перебираем варианты
        // с разным количеством элементов в заголовке
        IntPtr targetWindow = IntPtr.Zero;

        for (int i = 5; i <= 15; i++)
        {
            targetWindow = FindWindow(null, $"PInvokeWPF — Тестовое окно ({i} элементов)");
            if (targetWindow != IntPtr.Zero)
                break;
        }

        // --- Шаг 2: Проверяем, найдено ли окно ---
        if (targetWindow == IntPtr.Zero)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Окно PInvokeWPF не найдено!");
            Console.WriteLine("Убедитесь, что приложение PInvokeWpf запущено.");
            Console.ResetColor();
            return;
        }

        // Выводим информацию о найденном окне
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

        // --- Шаг 3: Перечисляем все дочерние элементы ---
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
            // --- Шаг 4–5: Для каждого элемента выводим информацию с отступами ---
            Console.WriteLine($"  Найдено дочерних элементов: {_childWindows.Count}\n");

            int index = 1;
            foreach (IntPtr child in _childWindows)
            {
                string className = GetClass(child);
                string text = GetText(child);
                bool visible = IsWindowVisible(child);
                GetWindowRect(child, out RECT rect);
                int depth = GetDepth(child, targetWindow);

                // Формируем отступ по глубине вложенности
                string indent = new string(' ', depth * 2);

                // Выводим элемент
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
