namespace Vexor.Validation;

public static class TimestampUtility
{
    public static bool TryNormalize(string? value, out string? normalized, out TimeSpan timeSpan)
    {
        normalized = null;
        timeSpan = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Trim().Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var numbers = new int[3];

        switch (parts.Length)
        {
            case 1:
                if (!TryParsePart(parts[0], out numbers[2]))
                {
                    return false;
                }

                timeSpan = TimeSpan.FromSeconds(numbers[2]);
                normalized = $"{(int)timeSpan.TotalHours:00}:{timeSpan.Minutes:00}:{timeSpan.Seconds:00}";
                return true;
            case 2:
                if (!TryParsePart(parts[0], out numbers[1]) ||
                    !TryParsePart(parts[1], out numbers[2]))
                {
                    return false;
                }

                break;
            case 3:
                if (!TryParsePart(parts[0], out numbers[0]) ||
                    !TryParsePart(parts[1], out numbers[1]) ||
                    !TryParsePart(parts[2], out numbers[2]))
                {
                    return false;
                }

                break;
            default:
                return false;
        }

        if (numbers[1] >= 60 || numbers[2] >= 60)
        {
            return false;
        }

        timeSpan = new TimeSpan(numbers[0], numbers[1], numbers[2]);
        normalized = $"{(int)timeSpan.TotalHours:00}:{timeSpan.Minutes:00}:{timeSpan.Seconds:00}";
        return true;
    }

    private static bool TryParsePart(string value, out int number)
    {
        return int.TryParse(value, out number) && number >= 0;
    }
}
