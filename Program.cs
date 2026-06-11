using System.Text;

Console.OutputEncoding = Encoding.UTF8;

DrawHeader();

// ─── Ввод ─────────────────────────────────────────────────────────────────────
string folderPath = Ask("Путь к папке").Trim('"', '\'');
if (!Directory.Exists(folderPath)) { Fail("Папка не найдена."); return; }

string keyword = Ask("Ключевое буквосочетание");
if (string.IsNullOrWhiteSpace(keyword)) { Fail("Ключ не может быть пустым."); return; }

string ctxRaw = Ask("Строк контекста [2]");
int ctxLines = int.TryParse(ctxRaw, out int ctxN) && ctxN >= 0 ? ctxN : 2;

string defOut = Path.Combine(folderPath, "results.txt");
string outRaw = Ask($"Файл результатов [{defOut}]").Trim('"', '\'');
string outputPath = string.IsNullOrWhiteSpace(outRaw) ? defOut : outRaw;

Console.WriteLine();

// ─── Перечисление файлов ───────────────────────────────────────────────────────
List<string> files = Directory
    .EnumerateFiles(folderPath, "*", SearchOption.AllDirectories)
    .Where(f => !string.Equals(f, outputPath, StringComparison.OrdinalIgnoreCase))
    .OrderBy(f => f)
    .ToList();

PrintLine(ConsoleColor.DarkGray, $"Файлов для поиска: {files.Count}");
Console.WriteLine();
Console.Write("  Нажмите любую клавишу для начала...");
Console.ReadKey(true);

// ─── Поиск и интерактивный выбор ──────────────────────────────────────────────
var selected = new Dictionary<string, SortedSet<int>>(StringComparer.OrdinalIgnoreCase);
bool quit = false;
int fileIdx = 0;
int totalMatches = 0;
int totalSelected = 0;

foreach (string filePath in files)
{
    if (quit) break;
    fileIdx++;

    string[] lines;
    try
    {
        if (IsBinaryFile(filePath)) continue;
        lines = File.ReadAllLines(filePath);
    }
    catch { continue; }

    bool skipFile = false;

    for (int i = 0; i < lines.Length && !skipFile && !quit; i++)
    {
        if (!lines[i].Contains(keyword, StringComparison.OrdinalIgnoreCase)) continue;

        totalMatches++;
        ClearScreen();
        DrawHeader();
        PrintStatus(fileIdx, files.Count, totalMatches, totalSelected, selected.Count);

        int w = ConsoleWidth();
        PrintLine(ConsoleColor.Cyan, new string('═', w));
        PrintLine(ConsoleColor.Cyan, $"  {filePath}");
        PrintLine(ConsoleColor.Cyan, new string('═', w));

        int from = Math.Max(0, i - ctxLines);
        int to   = Math.Min(lines.Length - 1, i + ctxLines);
        Console.WriteLine();

        for (int j = from; j <= to; j++)
        {
            if (j == i)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.Write($"►{j + 1,5} │ ");
                Console.ResetColor();
                PrintHighlighted(lines[j], keyword);
                Console.WriteLine();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"  {j + 1,5} │ {lines[j]}");
                Console.ResetColor();
            }
        }

        Console.WriteLine();
        PrintLine(ConsoleColor.Yellow,
            "  [Y / Enter] добавить   [N / Пробел] дальше   [S] след.файл   [Q / Esc] завершить");
        Console.Write("  > ");

        char action = ReadAction();
        Console.ForegroundColor = ConsoleColor.DarkGray;

        switch (action)
        {
            case 'Y':
                Console.WriteLine("[Y]");
                Console.ResetColor();
                if (!selected.TryGetValue(filePath, out SortedSet<int>? lineSet))
                    selected[filePath] = lineSet = new SortedSet<int>();
                lineSet.Add(i + 1);
                totalSelected++;
                PrintLine(ConsoleColor.Green, "  ✓ Строка добавлена");
                Thread.Sleep(400);
                break;
            case 'S':
                Console.WriteLine("[S]");
                Console.ResetColor();
                skipFile = true;
                break;
            case 'Q':
                Console.WriteLine("[Q]");
                Console.ResetColor();
                quit = true;
                break;
            default:
                Console.WriteLine("[N]");
                Console.ResetColor();
                break;
        }
    }
}

// ─── Запись результатов ────────────────────────────────────────────────────────
ClearScreen();
DrawHeader();
Console.WriteLine();

if (selected.Count == 0)
{
    PrintLine(ConsoleColor.Yellow, "Ничего не выбрано — файл результатов не создан.");
    return;
}

string? outDir = Path.GetDirectoryName(outputPath);
if (!string.IsNullOrEmpty(outDir))
    Directory.CreateDirectory(outDir);

using (var writer = new StreamWriter(outputPath, append: false, Encoding.UTF8, bufferSize: 65536))
{
    foreach (var (path, lineNums) in selected.OrderBy(x => x.Key))
        writer.WriteLine($"{path} {string.Join(",", lineNums)}");
}

PrintLine(ConsoleColor.Green, $"✓ Результаты сохранены: {outputPath}");
PrintLine(ConsoleColor.Green, $"  Файлов: {selected.Count}   Строк: {totalSelected}");

// ─── Вспомогательные функции ──────────────────────────────────────────────────

static void DrawHeader()
{
    PrintLine(ConsoleColor.Cyan, "┌──────────────────────────────────┐");
    PrintLine(ConsoleColor.Cyan, "│         TextScaner  v1.0         │");
    PrintLine(ConsoleColor.Cyan, "│  Поиск по файлам с выбором строк │");
    PrintLine(ConsoleColor.Cyan, "└──────────────────────────────────┘");
    Console.WriteLine();
}

static void PrintStatus(int fileIdx, int totalFiles, int matches, int selectedLines, int selectedFiles)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine(
        $"  Файл {fileIdx}/{totalFiles}  │  Совпадений: {matches}  │  Выбрано: {selectedLines} строк в {selectedFiles} файлах");
    Console.ResetColor();
    Console.WriteLine();
}

static void ClearScreen()
{
    try { Console.Clear(); } catch { }
}

static int ConsoleWidth()
{
    try { return Math.Min(Console.WindowWidth - 1, 100); } catch { return 79; }
}

static char ReadAction()
{
    while (true)
    {
        ConsoleKeyInfo k = Console.ReadKey(intercept: true);
        if (k.Key == ConsoleKey.Enter)    return 'Y';
        if (k.Key == ConsoleKey.Spacebar) return 'N';
        if (k.Key == ConsoleKey.Escape)   return 'Q';
        char ch = char.ToUpper(k.KeyChar);
        if (ch is 'Y' or 'N' or 'S' or 'Q') return ch;
    }
}

static void PrintHighlighted(string line, string keyword)
{
    int pos = 0;
    while (pos < line.Length)
    {
        int idx = line.IndexOf(keyword, pos, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
        {
            Console.Write(line[pos..]);
            break;
        }
        if (idx > pos) Console.Write(line[pos..idx]);
        Console.BackgroundColor = ConsoleColor.DarkYellow;
        Console.ForegroundColor = ConsoleColor.Black;
        Console.Write(line[idx..(idx + keyword.Length)]);
        Console.ResetColor();
        pos = idx + keyword.Length;
    }
}

static bool IsBinaryFile(string path)
{
    Span<byte> buf = stackalloc byte[512];
    try
    {
        using FileStream fs = File.OpenRead(path);
        int read = fs.Read(buf);
        for (int i = 0; i < read; i++)
            if (buf[i] == 0) return true;
        return false;
    }
    catch { return true; }
}

static string Ask(string prompt)
{
    Console.ForegroundColor = ConsoleColor.White;
    Console.Write($"  {prompt}: ");
    Console.ResetColor();
    return Console.ReadLine() ?? string.Empty;
}

static void PrintLine(ConsoleColor color, string text)
{
    Console.ForegroundColor = color;
    Console.WriteLine(text);
    Console.ResetColor();
}

static void Fail(string msg) =>
    PrintLine(ConsoleColor.Red, $"  ✗ {msg}");