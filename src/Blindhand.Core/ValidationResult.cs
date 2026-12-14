namespace Blindhand.Core;

public sealed record ValidationResult(bool IsValid, string? Reason)
{
    public static ValidationResult Ok() => new(true, null);
    public static ValidationResult Fail(string reason) => new(false, reason);
}
