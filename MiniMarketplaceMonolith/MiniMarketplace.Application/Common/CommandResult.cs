namespace MiniMarketplace.Application.Common
{
    public enum ErrorType
    {
        None,
        Validation,
        Conflict,
        Unauthorized,
        ServerError
    }

    public class CommandResult<T>
    {
        public bool Success { get; private set; }
        public T? Value { get; private set; }
        public List<string> Errors { get; private set; } = [];
        public ErrorType ErrorType { get; private set; } = ErrorType.None;

        private CommandResult() { }

        public static CommandResult<T> Ok(T value) => new()
        {
            Success = true,
            Value = value
        };

        public static CommandResult<T> Ok() => new()
        {
            Success = true
        };

        public static CommandResult<T> Fail(List<string> errors, ErrorType errorType = ErrorType.ServerError)
        {
            return new CommandResult<T>
            {
                Success = false,
                Errors = errors,
                ErrorType = errorType
            };
        }
    }
}
