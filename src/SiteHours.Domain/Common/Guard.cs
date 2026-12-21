namespace SiteHours.Domain.Common;

internal static class Guard
{
    public static string Required(string value, string paramName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{paramName} can't be longer than {maxLength} characters.", paramName);
        return trimmed;
    }
}
