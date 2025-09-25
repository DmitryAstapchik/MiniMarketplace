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

    public class CommandResult
    {
        public bool Success { get; private set; }
        public List<string> Errors { get; private set; } = [];
        public ErrorType ErrorType { get; private set; } = ErrorType.None;

        private CommandResult() { }

        public static CommandResult Ok() => new() { Success = true };

        public static CommandResult Fail(List<string> errors, ErrorType errorType = ErrorType.ServerError)
        {
            return new CommandResult
            {
                Success = false,
                Errors = errors,
                ErrorType = errorType
            };
        }
    }
}
