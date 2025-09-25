using Amazon.CognitoIdentityProvider;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.SecretsManager;
using LambdaCpfAuth.Models;
using System.Net;
using System.Text.Json;

namespace LambdaCpfAuth
{
    public class Handler
    {
        private readonly CognitoService _cognito;
        private readonly JwtService _jwt;

        public Handler()
        {
            var userPoolId = Environment.GetEnvironmentVariable("USER_POOL_ID")
                             ?? throw new Exception("USER_POOL_ID vazio");
            var secretName = Environment.GetEnvironmentVariable("JWT_SECRET_NAME") ?? "soat/jwt-secret";
            var issuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "soat-auth";
            var audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "soat-clients";

            _cognito = new CognitoService(new AmazonCognitoIdentityProviderClient(), userPoolId);
            _jwt     = new JwtService(new AmazonSecretsManagerClient(), secretName, issuer, audience);
        }

        public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
        {
            try
            {
                var method = (request.HttpMethod ?? "").ToUpperInvariant();
                var path = (request.Path ?? request.Resource ?? "").ToLowerInvariant();

                if (method == "POST" && path.EndsWith("/auth/cpf"))
                    return await HandleCpfAsync(request, context);

                if (method == "POST" && path.EndsWith("/auth/guest"))
                    return await HandleGuestAsync(request, context);

                return Resp(HttpStatusCode.NotFound, new { error = "route_not_found" });
            }
            catch (Exception ex)
            {
                context.Logger.LogError(ex.ToString());
                return Resp(HttpStatusCode.InternalServerError, new { error = "internal_error" });
            }
        }

        private async Task<APIGatewayProxyResponse> HandleCpfAsync(APIGatewayProxyRequest request, ILambdaContext context)
        {
            var body = JsonSerializer.Deserialize<AuthRequest>(request.Body ?? "{}");
            var cpf = CpfValidator.Normalize(body?.cpf ?? "");

            if (!CpfValidator.IsValid(cpf))
                return Resp(HttpStatusCode.BadRequest, new { error = "CPF inválido" });

            var (_, name, email) = await _cognito.EnsureUserAsync(cpf, body?.name, body?.email);

            var (token, expires) = await _jwt.IssueAsync(
                cpf: cpf,
                name: name ?? body?.name,
                role: "customer",
                ttlSeconds: 900
            );

            return Resp(HttpStatusCode.OK, new AuthResponse(
                token_type: "Bearer",
                expires_in: expires,
                access_token: token,
                user: new { cpf, name = name ?? body?.name, role = "customer" }
            ));
        }

        private async Task<APIGatewayProxyResponse> HandleGuestAsync(APIGatewayProxyRequest request, ILambdaContext context)
        {
            var guestId = $"guest:{Guid.NewGuid():N}";

            var (token, expires) = await _jwt.IssueAsync(
                cpf: guestId,
                name: null,
                role: "guest",
                ttlSeconds: 900
            );

            return Resp(HttpStatusCode.OK, new AuthResponse(
                token_type: "Bearer",
                expires_in: expires,
                access_token: token,
                user: new { id = guestId, role = "guest" }
            ));
        }

        private static APIGatewayProxyResponse Resp(HttpStatusCode code, object payload) =>
            new()
            {
                StatusCode = (int)code,
                Body = JsonSerializer.Serialize(payload),
                Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" }
            };
    }
}
