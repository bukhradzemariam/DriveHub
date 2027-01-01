
namespace DriveHub.Common.Helpers;

internal static class ConsoleHelpers
{
    public static string GetData(string name)
    {
        Console.Write($"Enter {name}: ");
        string? value = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(value))
            throw new Exception($"{name} is required.");

        return value.Trim();
    }

    public static int GetInt(string name)
    {
        string value = GetData(name);

        if (!int.TryParse(value, out int result))
            throw new Exception($"{name} must be a valid integer.");

        return result;
    }

    public static decimal GetDecimal(string name)
    {
        string value = GetData(name);

        if (!decimal.TryParse(
            value,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out decimal result))
        {
            throw new Exception($"{name} must be a valid number.");
        }

        return result;
    }

    public static DateTime GetDate(string name)
    {
        string value = GetData($"{name} (yyyy-MM-dd)");

        if (!DateTime.TryParseExact(
            value,
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out DateTime result))
        {
            throw new Exception($"{name} must use yyyy-MM-dd format.");
        }

        return result;
    }

    public static void ShowError(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"ERROR: {msg}");
        Console.ResetColor();
        Console.WriteLine();
    }

    public static void ShowSuccess(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"SUCCESS: {msg}");
        Console.ResetColor();
        Console.WriteLine();
    }

    public static void Pause()
    {
        Console.WriteLine("Press any key to continue...");
        Console.ReadKey();
    }
}
