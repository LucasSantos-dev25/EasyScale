namespace EasyScale.Api.Common;

public static class TextNormalization
{
    public static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
