namespace Vexor.Validation;

public sealed class ValidationResult<T>
{
    public bool IsValid => Errors.Count == 0;

    public T? Value { get; init; }

    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static ValidationResult<T> Success(T value)
    {
        return new ValidationResult<T>
        {
            Value = value
        };
    }

    public static ValidationResult<T> Failure(string error)
    {
        return new ValidationResult<T>
        {
            Errors = [error]
        };
    }

    public static ValidationResult<T> Failure(IEnumerable<string> errors)
    {
        return new ValidationResult<T>
        {
            Errors = errors.ToArray()
        };
    }
}
