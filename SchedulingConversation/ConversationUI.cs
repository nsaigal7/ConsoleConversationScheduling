namespace SchedulingConversation;

/// <summary>
/// Renders the IVR conversation to the terminal.
/// IVR speech = cyan; caller responses = white; API results = dark gray; errors/hand-offs = red/yellow.
/// </summary>
public static class ConversationUI
{
    public static void Ivr(string message)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n[IVR] {message}");
        Console.ResetColor();
    }

    public static void ApiCall(string description)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"      → {description}");
        Console.ResetColor();
    }

    public static void ApiResult(string result)
    {
        Console.ForegroundColor = ConsoleColor.DarkGreen;
        Console.WriteLine($"      ✓ {result}");
        Console.ResetColor();
    }

    public static void HandOff(string reason)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n[TRANSFER] Routing to live agent — {reason}");
        Console.ResetColor();
    }

    public static void Error(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n[ERROR] {message}");
        Console.ResetColor();
    }

    public static void Separator()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(new string('─', 60));
        Console.ResetColor();
    }

    public static string Prompt(string label)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($"[Caller] {label}: ");
        Console.ResetColor();
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }

    public static bool YesNo(string question)
    {
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"[Caller] {question} (y/n): ");
            Console.ResetColor();
            var key = Console.ReadLine()?.Trim().ToLower();
            if (key == "y" || key == "yes") return true;
            if (key == "n" || key == "no") return false;
            Console.WriteLine("         Please enter y or n.");
        }
    }

    public static int Menu(string question, string[] options)
    {
        Ivr(question);
        for (int i = 0; i < options.Length; i++)
            Console.WriteLine($"      {i + 1}. {options[i]}");

        while (true)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write("[Caller] Choose (1-" + options.Length + "): ");
            Console.ResetColor();
            if (int.TryParse(Console.ReadLine()?.Trim(), out int choice) && choice >= 1 && choice <= options.Length)
                return choice - 1;
            Console.WriteLine("         Invalid selection, please try again.");
        }
    }
}
