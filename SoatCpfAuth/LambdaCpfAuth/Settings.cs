namespace LambdaCpfAuth
{
    public sealed class Settings
    {
        public string UserPoolId { get; }
        public string JwtSecretName { get; }
        public string JwtIssuer { get; }
        public string JwtAudience { get; }
        public int TtlCustomerSec { get; }
        public int TtlGuestSec { get; }

        public Settings()
        {
            UserPoolId     = Env("USER_POOL_ID", required: true);
            JwtSecretName  = Env("JWT_SECRET_NAME", "soat/jwt-secret");
            JwtIssuer      = Env("JWT_ISSUER", "soat-auth");
            JwtAudience    = Env("JWT_AUDIENCE", "soat-clients");
            TtlCustomerSec = EnvInt("JWT_TTL_CUSTOMER_SECONDS", 900);
            TtlGuestSec    = EnvInt("JWT_TTL_GUEST_SECONDS", 900);
        }

        private static string Env(string name, string? fallback = null, bool required = false)
        {
            var v = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(v)) return v!;
            if (required) throw new Exception($"{name} vazio");
            return fallback ?? string.Empty;
        }

        private static int EnvInt(string name, int fallback)
            => int.TryParse(Environment.GetEnvironmentVariable(name), out var v) ? v : fallback;
    }
}
