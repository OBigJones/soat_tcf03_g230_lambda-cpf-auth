namespace LambdaCpfAuth.Models
{
    public record AuthResponse(string token_type, int expires_in, string access_token, object user);
}
