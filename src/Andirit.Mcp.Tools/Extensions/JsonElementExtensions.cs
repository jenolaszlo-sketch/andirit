namespace Andirit.Mcp.Tools.Extensions;

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

/// <summary>
/// Extension methods for JsonElement.
/// </summary>
public static class JsonElementExtensions
{
    /// <summary>
    /// Gets a property value or returns a default if not present.
    /// </summary>
#pragma warning disable CS8603 // Possible null reference return - generic method returns default(T) which can be null for reference types
    public static T GetPropertyOrDefault<T>(this JsonElement element, string propertyName, [AllowNull] T defaultValue)
    {
        if (element.ValueKind == JsonValueKind.Undefined || element.ValueKind == JsonValueKind.Null)
        {
            return defaultValue;
        }

        if (element.TryGetProperty(propertyName, out var property))
        {
            if (property.ValueKind == JsonValueKind.Null)
            {
                return defaultValue;
            }

            try
            {
                if (typeof(T) == typeof(string))
                {
                    var str = property.GetString();
                    return (T)(object)(str ?? (defaultValue as string) ?? string.Empty);
                }
                if (typeof(T) == typeof(int))
                {
                    return (T)(object)property.GetInt32();
                }
                if (typeof(T) == typeof(bool))
                {
                    return (T)(object)property.GetBoolean();
                }
                if (typeof(T).IsEnum)
                {
                    var str = property.GetString();
                    if (Enum.TryParse(typeof(T), str, true, out var enumValue))
                    {
                        return (T)enumValue;
                    }
                    return defaultValue;
                }
                return JsonSerializer.Deserialize<T>(property.GetRawText()) ?? defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }

        return defaultValue;
    }
#pragma warning restore CS8603

    /// <summary>
    /// Gets a string property value or returns a default if not present.
    /// Guarantees non-null return when a non-null default is provided.
    /// </summary>
    [return: NotNull]
    public static string GetPropertyOrDefault(this JsonElement element, string propertyName, [AllowNull] string defaultValue)
    {
        if (element.ValueKind == JsonValueKind.Undefined || element.ValueKind == JsonValueKind.Null)
        {
            return defaultValue ?? string.Empty;
        }

        if (element.TryGetProperty(propertyName, out var property))
        {
            if (property.ValueKind == JsonValueKind.Null)
            {
                return defaultValue ?? string.Empty;
            }
            return property.GetString() ?? defaultValue ?? string.Empty;
        }

        return defaultValue ?? string.Empty;
    }

    /// <summary>
    /// Gets a property value as nullable string or returns default if not present.
    /// </summary>
    public static string? GetPropertyOrDefaultNullable(this JsonElement element, string propertyName, string? defaultValue = null)
    {
        if (element.ValueKind == JsonValueKind.Undefined || element.ValueKind == JsonValueKind.Null)
        {
            return defaultValue;
        }

        if (element.TryGetProperty(propertyName, out var property))
        {
            if (property.ValueKind == JsonValueKind.Null)
            {
                return defaultValue;
            }
            return property.GetString() ?? defaultValue;
        }

        return defaultValue;
    }
}
