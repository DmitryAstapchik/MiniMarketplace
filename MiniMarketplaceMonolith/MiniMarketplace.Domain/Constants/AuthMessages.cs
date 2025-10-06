namespace MiniMarketplace.Domain.Constants
{
    public static class AuthMessages
    {
        public const string RegistrationSuccess = "Registration successful.";
        public const string UserNotFound = "User not found.";
        public const string LoginFailed = "Login failed. Incorrect email or password.";
        public const string EmailAlreadyTaken = "Email is already taken.";
        public const string EmailInvalid = "Invalid email format.";
        public const string EmailRequired = "Email is required.";
        public const string PasswordRequired = "Password is required.";
        public const string NameRequired = "Name is required.";
        public const string PasswordTooShort = "Password must be at least 6 characters.";
        public const string NameTooLong = "Name cannot exceed 100 characters.";
        public const string TokenInvalid = "Invalid token.";
        public const string ValidationFailed = "Validation failed.";
        public const string ConflictOccurred = "Conflict occurred";
        public const string Unauthorized = "Unauthorized";
        public const string InternalServerError = "Internal server error";
    }
}
