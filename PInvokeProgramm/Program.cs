using System.Runtime.InteropServices;
using System.Text;

class Program
{
    // ========================================================================================
    // ЭТАП 1: Объявление нативной структуры PROCESSENTRY32
    // Эта структура является зеркальной копией Win32-структуры PROCESSENTRY32.
    // Она используется функциями Process32First/Process32Next для получения
    // информации о каждом процессе в системном снимке.
    // LayoutKind.Sequential гарантирует, что поля в памяти расположены в том же порядке,
    // что и в оригинальной C-структуре — это критично для корректного маршалинга.
    // ========================================================================================
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESSENTRY32
    {
        public uint dwSize;             // Размер структуры в байтах (нужно задать перед вызовом)
        public uint cntUsage;           // Счётчик ссылок (не используется, всегда 0)
        public uint th32ProcessID;      // Идентификатор процесса (PID)
        public IntPtr th32DefaultHeapID;// Идентификатор кучи по умолчанию (не используется)
        public uint th32ModuleID;       // Идентификатор модуля (не используется)
        public uint cntThreads;         // Количество потоков в процессе
        public uint th32ParentProcessID;// PID родительского процесса
        public int pcPriClassBase;      // Базовый приоритет потоков процесса
        public uint dwFlags;            // Зарезервировано (не используется)

        // Имя исполняемого файла процесса (например, "notepad.exe").
        // SizeConst = 260 соответствует MAX_PATH в Windows.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    // ========================================================================================
    // ЭТАП 2: Объявление констант
    // TH32CS_SNAPPROCESS — флаг, указывающий CreateToolhelp32Snapshot включить
    //   в снимок все процессы системы.
    // INVALID_HANDLE_VALUE — значение, возвращаемое при ошибке создания снимка.
    // ========================================================================================
    const uint TH32CS_SNAPPROCESS = 0x00000002;
    const int INVALID_HANDLE_VALUE = -1;

    // ========================================================================================
    // ЭТАП 3: P/Invoke-объявления функций из kernel32.dll
    // Эти функции работают с системным снимком процессов (Toolhelp32 API).
    //
    // CreateToolhelp32Snapshot — создаёт «снимок» (snapshot) текущего состояния
    //   процессов в системе. Возвращает дескриптор (handle) этого снимка.
    //
    // Process32First — получает информацию о первом процессе в снимке.
    //   Заполняет структуру PROCESSENTRY32 данными первого процесса.
    //
    // Process32Next — переходит к следующему процессу в снимке.
    //   Возвращает false, когда процессы закончились.
    //
    // CloseHandle — освобождает дескриптор снимка после использования,
    //   чтобы не было утечки ресурсов ядра.
    // ========================================================================================
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr hObject);

    // ========================================================================================
    // ЭТАП 4: P/Invoke-объявления функций из user32.dll
    // Эти функции работают с окнами и позволяют определить активное приложение.
    //
    // GetForegroundWindow — возвращает дескриптор (HWND) окна, которое сейчас
    //   находится на переднем плане (то есть активного окна, с которым работает пользователь).
    //
    // GetWindowText — извлекает текст заголовка окна по его дескриптору.
    //   Результат записывается в StringBuilder.
    //
    // GetWindowThreadProcessId — по дескриптору окна определяет PID процесса,
    //   которому это окно принадлежит. Это позволяет связать окно с процессом.
    // ========================================================================================
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    // ========================================================================================
    // ЭТАП 5: Метод получения списка всех запущенных процессов
    // Алгоритм:
    //   1. Создаём снимок всех процессов через CreateToolhelp32Snapshot.
    //   2. Инициализируем структуру PROCESSENTRY32, задавая её размер в поле dwSize
    //      (это обязательное требование WinAPI — без этого функция вернёт ошибку).
    //   3. Вызываем Process32First для получения первого процесса.
    //   4. В цикле вызываем Process32Next, пока есть процессы.
    //   5. Каждый процесс добавляем в список как пару (PID, имя exe-файла).
    //   6. В блоке finally закрываем дескриптор снимка через CloseHandle.
    // ========================================================================================
    static List<(uint pid, string name)> GetRunningProcesses()
    {
        var processes = new List<(uint, string)>();

        // Шаг 1: создаём снимок всех процессов в системе
        IntPtr snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snapshot == (IntPtr)INVALID_HANDLE_VALUE)
            return processes; // Не удалось создать снимок — возвращаем пустой список

        try
        {
            // Шаг 2: инициализируем структуру, обязательно указываем размер
            var entry = new PROCESSENTRY32();
            entry.dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>();

            // Шаг 3: получаем первый процесс из снимка
            if (Process32First(snapshot, ref entry))
            {
                do
                {
                    // Шаг 4: сохраняем PID и имя каждого процесса
                    processes.Add((entry.th32ProcessID, entry.szExeFile));

                // Шаг 5: переходим к следующему процессу, пока они есть
                } while (Process32Next(snapshot, ref entry));
            }
        }
        finally
        {
            // Шаг 6: освобождаем дескриптор снимка, чтобы не было утечки ресурсов
            CloseHandle(snapshot);
        }

        return processes;
    }

    // ========================================================================================
    // ЭТАП 6: Метод определения активного (переднего) окна
    // Алгоритм:
    //   1. Получаем дескриптор (HWND) окна на переднем плане через GetForegroundWindow.
    //   2. Если дескриптор нулевой — ни одно окно не активно, возвращаем заглушку.
    //   3. Читаем заголовок окна через GetWindowText в StringBuilder.
    //   4. Определяем PID процесса-владельца окна через GetWindowThreadProcessId.
    //   5. Возвращаем заголовок и PID как кортеж.
    // ========================================================================================
    static (string title, uint pid) GetActiveWindow()
    {
        // Шаг 1: получаем дескриптор активного окна
        IntPtr hwnd = GetForegroundWindow();

        // Шаг 2: если нет активного окна — возвращаем заглушку
        if (hwnd == IntPtr.Zero)
            return ("(нет)", 0);

        // Шаг 3: читаем заголовок окна (до 256 символов)
        var sb = new StringBuilder(256);
        GetWindowText(hwnd, sb, sb.Capacity);

        // Шаг 4: узнаём PID процесса, которому принадлежит это окно
        GetWindowThreadProcessId(hwnd, out uint pid);

        // Шаг 5: формируем результат
        string title = sb.Length > 0 ? sb.ToString() : "(без заголовка)";
        return (title, pid);
    }

    // ========================================================================================
    // ЭТАП 7: Главный цикл мониторинга (точка входа)
    // Алгоритм:
    //   1. Делаем начальный снимок процессов и сохраняем все PID в множество knownPids.
    //   2. Запускаем бесконечный цикл с интервалом 1 секунда.
    //   3. На каждой итерации:
    //      a) Получаем свежий список процессов.
    //      b) Сравниваем с предыдущим снимком — выявляем новые и завершённые процессы.
    //      c) Проверяем, сменилось ли активное окно.
    //      d) Обновляем множество известных PID для следующей итерации.
    // ========================================================================================
    static void Main()
    {
        // Устанавливаем кодировку для корректного отображения кириллицы в консоли
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("=== Мониторинг процессов (P/Invoke) ===");
        Console.WriteLine("Нажмите Ctrl+C для выхода.\n");

        // Множество PID, известных на предыдущей итерации (для сравнения)
        var knownPids = new HashSet<uint>();
        // Заголовок последнего активного окна (для отслеживания смены фокуса)
        string lastActiveTitle = "";

        // --- Начальный снимок: запоминаем все процессы, которые уже запущены ---
        foreach (var (pid, name) in GetRunningProcesses())
            knownPids.Add(pid);

        Console.WriteLine($"Обнаружено {knownPids.Count} процессов при старте.\n");

        // --- Основной цикл мониторинга ---
        while (true)
        {
            // Шаг A: получаем актуальный список процессов
            var currentProcesses = GetRunningProcesses();
            var currentPids = new HashSet<uint>();

            // Шаг B.1: ищем НОВЫЕ процессы (есть в текущем снимке, но нет в предыдущем)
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

            // Шаг B.2: ищем ЗАВЕРШЁННЫЕ процессы (были в предыдущем снимке, нет в текущем)
            foreach (uint pid in knownPids)
            {
                if (!currentPids.Contains(pid))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[-] Процесс завершён (PID: {pid})");
                    Console.ResetColor();
                }
            }

            // Шаг D: обновляем множество известных PID для следующей итерации
            knownPids = currentPids;

            // Шаг C: проверяем, сменилось ли активное окно
            var (title, activePid) = GetActiveWindow();
            if (title != lastActiveTitle)
            {
                // Находим имя процесса по PID активного окна в текущем списке процессов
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

            // Пауза 1 секунда перед следующей итерацией
            Thread.Sleep(1000);
        }
    }
}
