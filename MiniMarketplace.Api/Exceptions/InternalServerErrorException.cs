namespace MiniMarketplace.Api.Exceptions
{
    public class InternalServerErrorException(string message) : Exception(message)
    {
    }
}
