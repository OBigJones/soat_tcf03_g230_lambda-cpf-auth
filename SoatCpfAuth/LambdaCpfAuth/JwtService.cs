using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LambdaCpfAuth
{
    public class JwtService
    {
        private readonly IAmazonSecretsManager _secrets;
        private readonly string _secretName;
        private readonly string _issuer;
        private readonly string _audience;
        private static string? _cachedSecret;

        public JwtService(IAmazonSecretsManager secrets, string secretName, string issuer, string audience)
        {
            _secrets = secrets;
            _secretName = secretName;
            _issuer = issuer;
            _audience = audience;
        }

        private async Task<string> GetSecretAsync()
        {
            if (!string.IsNullOrEmpty(_cachedSecret)) return _cachedSecret!;
            var resp = await _secrets.GetSecretValueAsync(new GetSecretValueRequest { SecretId = _secretName });
            _cachedSecret = resp.SecretString ?? throw new Exception("Secret vazio");
            return _cachedSecret!;
        }

        public async Task<(string token, int expiresIn)> IssueAsync(string cpf, string? name, string role = "customer", int ttlSeconds = 900)
        {
            var secret = await GetSecretAsync();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var now = DateTimeOffset.UtcNow;
            var claims = new List<Claim> {
            new(JwtRegisteredClaimNames.Sub, cpf),
            new("role", role)
        };
            if (!string.IsNullOrWhiteSpace(name))
                claims.Add(new Claim("name", name!));

            var token = new JwtSecurityToken(
                issuer: _issuer,
                audience: _audience,
                claims: claims,
                notBefore: now.UtcDateTime,
                expires: now.AddSeconds(ttlSeconds).UtcDateTime,
                signingCredentials: creds
            );

            var handler = new JwtSecurityTokenHandler();
            return (handler.WriteToken(token), ttlSeconds);
        }
    }
}
