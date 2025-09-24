namespace MiniMarketplace.Application.Common
{
    public class CommandResult
    {
        public bool Success { get; set; }
        public List<string> Errors { get; set; } = [];

        public static CommandResult Ok() => new() { Success = true };
        public static CommandResult Fail(params string[] errors) => new() { Success = false, Errors = [.. errors] };
    }
}
