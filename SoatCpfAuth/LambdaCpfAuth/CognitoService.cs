using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;

namespace LambdaCpfAuth
{
    public class CognitoService
    {
        private readonly IAmazonCognitoIdentityProvider _cognito;
        private readonly string _userPoolId;

        public CognitoService(IAmazonCognitoIdentityProvider cognito, string userPoolId)
        {
            _cognito = cognito;
            _userPoolId = userPoolId;
        }

        public async Task<(bool exists, string? name, string? email)> EnsureUserAsync(string cpf, string? name, string? email)
        {
            var list = await _cognito.ListUsersAsync(new ListUsersRequest
            {
                UserPoolId = _userPoolId,
                Filter = $"custom:cpf = \"{cpf}\"",
                Limit = 1
            });

            if (list.Users.Any())
            {
                var u = list.Users[0];
                var n = u.Attributes.FirstOrDefault(a => a.Name=="name")?.Value ?? name;
                var e = u.Attributes.FirstOrDefault(a => a.Name=="email")?.Value ?? email;
                return (true, n, e);
            }

            var attrs = new List<AttributeType> {
            new AttributeType { Name = "custom:cpf", Value = cpf }
        };
            if (!string.IsNullOrWhiteSpace(name)) attrs.Add(new AttributeType { Name = "name", Value = name! });
            if (!string.IsNullOrWhiteSpace(email)) attrs.Add(new AttributeType { Name = "email", Value = email! });

            await _cognito.AdminCreateUserAsync(new AdminCreateUserRequest
            {
                UserPoolId = _userPoolId,
                Username = cpf,
                UserAttributes = attrs,
                MessageAction = "SUPPRESS"
            });

            return (false, name, email);
        }
    }
}
