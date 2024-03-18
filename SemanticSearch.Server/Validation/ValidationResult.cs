namespace SemanticSearch.Server.Validation
{
    /// <summary>
    /// A class desribing the result of a validation.
    /// </summary>
    public class ValidationResult
    {
        public static readonly ValidationResult Success = new ValidationResult(true, null);

        public ValidationResult(bool isValid, string? errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public bool IsValid { get; }
        public string? ErrorMessage { get; }
    }
}
