using System.Globalization;

namespace SistemaTurnos.Api.Common;

/// <summary>
/// Lee claims temporales de un JWT (<c>iat</c>, <c>exp</c>). Según el handler de turno
/// el valor puede venir como epoch en segundos o como fecha ISO 8601.
/// </summary>
public static class ClaimTimes
{
    public static DateTimeOffset? Parse(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unix))
            return DateTimeOffset.FromUnixTimeSeconds(unix);

        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal, out var dto))
            return dto;

        return null;
    }
}
