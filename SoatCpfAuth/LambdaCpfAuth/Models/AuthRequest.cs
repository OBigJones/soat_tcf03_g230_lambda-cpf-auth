namespace LambdaCpfAuth.Models
{
    public record AuthRequest(string cpf, string? name = null, string? email = null);
}
