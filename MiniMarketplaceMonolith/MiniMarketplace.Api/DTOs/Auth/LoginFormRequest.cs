namespace MiniMarketplace.Api.DTOs.Auth
{
    public class LoginFormRequest
    {
        public required string Username { get; set; } // Swagger password flow
        public required string Password { get; set; }
    }
}
