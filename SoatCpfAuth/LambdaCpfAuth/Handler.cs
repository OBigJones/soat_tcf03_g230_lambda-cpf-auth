using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using LambdaCpfAuth.Models;
using System.Net;
using System.Text.Json;

namespace LambdaCpfAuth
{
    public class Handler
    {
        private readonly CognitoService _cognito;
        private readonly IAmazonCognitoIdentityProvider _idp;
        private readonly string _userPoolId;
        private readonly string _appClientId;

        public Handler()
        {
            _userPoolId  = Environment.GetEnvironmentVariable("USER_POOL_ID")  ?? throw new Exception("USER_POOL_ID vazio");
            _appClientId = Environment.GetEnvironmentVariable("APP_CLIENT_ID") ?? throw new Exception("APP_CLIENT_ID vazio");

            _idp     = new AmazonCognitoIdentityProviderClient();
            _cognito = new CognitoService(_idp, _userPoolId);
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

        private async Task<APIGatewayProxyResponse> HandleCpfAsync(APIGatewayProxyRequest request, ILambdaContext ctx)
        {
            var body = JsonSerializer.Deserialize<AuthRequest>(request.Body ?? "{}");
            var cpf = CpfValidator.Normalize(body?.cpf ?? "");

            if (!CpfValidator.IsValid(cpf))
                return Resp(HttpStatusCode.BadRequest, new { error = "CPF inválido" });

            var (_, name, email) = await _cognito.EnsureUserAsync(cpf, body?.name, body?.email);

            var init = await _idp.InitiateAuthAsync(new InitiateAuthRequest
            {
                AuthFlow = AuthFlowType.CUSTOM_AUTH,
                ClientId = _appClientId,
                AuthParameters = new Dictionary<string, string>
                {
                    ["USERNAME"] = cpf
                }
            });

            if (init.ChallengeName == ChallengeNameType.CUSTOM_CHALLENGE)
            {
                var resp = await _idp.RespondToAuthChallengeAsync(new RespondToAuthChallengeRequest
                {
                    ChallengeName = ChallengeNameType.CUSTOM_CHALLENGE,
                    ClientId      = _appClientId,
                    Session       = init.Session,
                    ChallengeResponses = new Dictionary<string, string>
                    {
                        ["USERNAME"] = cpf,
                        ["ANSWER"]   = cpf
                    }
                });

                if (resp.AuthenticationResult == null)
                    return Resp(HttpStatusCode.Unauthorized, new { error = "auth_failed" });

                return Resp(HttpStatusCode.OK, new
                {
                    token_type = "Bearer",
                    expires_in = resp.AuthenticationResult.ExpiresIn,
                    id_token = resp.AuthenticationResult.IdToken,
                    access_token = resp.AuthenticationResult.AccessToken,
                    refresh_token = resp.AuthenticationResult.RefreshToken,
                    user = new { cpf, name = name ?? body?.name, role = "customer" }
                });
            }

            if (init.AuthenticationResult != null)
            {
                return Resp(HttpStatusCode.OK, new
                {
                    token_type = "Bearer",
                    expires_in = init.AuthenticationResult.ExpiresIn,
                    id_token = init.AuthenticationResult.IdToken,
                    access_token = init.AuthenticationResult.AccessToken,
                    refresh_token = init.AuthenticationResult.RefreshToken,
                    user = new { cpf, name = name ?? body?.name, role = "customer" }
                });
            }

            return Resp(HttpStatusCode.BadRequest, new { error = "unexpected_flow" });
        }

        private async Task<APIGatewayProxyResponse> HandleGuestAsync(APIGatewayProxyRequest request, ILambdaContext context)
        {
            var guestId = $"guest:{Guid.NewGuid():N}";

            try
            {
                await _idp.AdminCreateUserAsync(new AdminCreateUserRequest
                {
                    UserPoolId = _userPoolId,
                    Username   = guestId,
                    MessageAction = MessageActionType.SUPPRESS,
                    UserAttributes = new List<AttributeType>
            {
                new AttributeType { Name = "custom:guest", Value = "true" }
            }
                });
            }
            catch (UsernameExistsException)
            {
                guestId = $"guest:{Guid.NewGuid():N}";
                await _idp.AdminCreateUserAsync(new AdminCreateUserRequest
                {
                    UserPoolId = _userPoolId,
                    Username   = guestId,
                    MessageAction = MessageActionType.SUPPRESS,
                    UserAttributes = new List<AttributeType>
            {
                new AttributeType { Name = "custom:guest", Value = "true" }
            }
                });
            }

            var init = await _idp.InitiateAuthAsync(new InitiateAuthRequest
            {
                AuthFlow = AuthFlowType.CUSTOM_AUTH,
                ClientId = _appClientId,
                AuthParameters = new Dictionary<string, string>
                {
                    ["USERNAME"] = guestId
                }
            });

            if (init.ChallengeName == ChallengeNameType.CUSTOM_CHALLENGE)
            {
                var resp = await _idp.RespondToAuthChallengeAsync(new RespondToAuthChallengeRequest
                {
                    ChallengeName = ChallengeNameType.CUSTOM_CHALLENGE,
                    ClientId      = _appClientId,
                    Session       = init.Session,
                    ChallengeResponses = new Dictionary<string, string>
                    {
                        ["USERNAME"] = guestId,
                        ["ANSWER"]   = guestId
                    }
                });

                if (resp.AuthenticationResult == null)
                    return Resp(HttpStatusCode.Unauthorized, new { error = "auth_failed" });

                return Resp(HttpStatusCode.OK, new
                {
                    token_type = "Bearer",
                    expires_in = resp.AuthenticationResult.ExpiresIn,
                    id_token = resp.AuthenticationResult.IdToken,
                    access_token = resp.AuthenticationResult.AccessToken,
                    refresh_token = resp.AuthenticationResult.RefreshToken,
                    user = new { id = guestId, role = "guest" }
                });
            }

            if (init.AuthenticationResult != null)
            {
                return Resp(HttpStatusCode.OK, new
                {
                    token_type = "Bearer",
                    expires_in = init.AuthenticationResult.ExpiresIn,
                    id_token = init.AuthenticationResult.IdToken,
                    access_token = init.AuthenticationResult.AccessToken,
                    refresh_token = init.AuthenticationResult.RefreshToken,
                    user = new { id = guestId, role = "guest" }
                });
            }

            return Resp(HttpStatusCode.BadRequest, new { error = "unexpected_flow" });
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
