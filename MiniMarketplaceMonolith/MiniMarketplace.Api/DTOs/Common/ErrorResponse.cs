namespace MiniMarketplace.Api.DTOs.Common
{
    public class ErrorResponse
    {
        public string? Message { get; set; }
        public List<string>? Errors { get; set; }
    }
}
