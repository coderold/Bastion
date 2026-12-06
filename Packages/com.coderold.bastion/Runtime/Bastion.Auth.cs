using System;
using System.Threading.Tasks;

namespace Bastion
{
    /// <summary>Auth flows. Successful calls store the token on the client automatically.</summary>
    public static class BastionAuth
    {
        public sealed class AuthResult
        {
            public string Token { get; }
            public Guid UserId { get; }
            public AuthResult(string token, Guid userId) { Token = token; UserId = userId; }
        }

        private sealed class RegisterRequest
        {
            public string Email { get; }
            public string Password { get; }
            public string DisplayName { get; }
            public RegisterRequest(string email, string password, string displayName) { Email = email; Password = password; DisplayName = displayName; }
        }

        private sealed class LoginRequest
        {
            public string Email { get; }
            public string Password { get; }
            public LoginRequest(string email, string password) { Email = email; Password = password; }
        }

        private sealed class GuestRequest
        {
            public string DeviceId { get; }
            public GuestRequest(string deviceId) { DeviceId = deviceId; }
        }

        private sealed class AuthResponse
        {
            public string Token { get; }
            public Guid UserId { get; }
            public AuthResponse(string token, Guid userId) { Token = token; UserId = userId; }
        }

        public static Task<AuthResult> RegisterAsync(this BastionClient client,
            string email, string password, string displayName = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required.", nameof(email));
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new ArgumentException("Password must be at least 8 characters.", nameof(password));

            return SignAsync(client, "/api/auth/register", new RegisterRequest(email, password, displayName));
        }

        public static Task<AuthResult> LoginAsync(this BastionClient client, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required.", nameof(email));
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password is required.", nameof(password));

            return SignAsync(client, "/api/auth/login", new LoginRequest(email, password));
        }

        /// <summary>Signs in (or silently creates) a guest account tied to this device.</summary>
        public static Task<AuthResult> GuestAsync(this BastionClient client, string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                throw new ArgumentException("DeviceId is required.", nameof(deviceId));

            return SignAsync(client, "/api/auth/guest", new GuestRequest(deviceId));
        }

        private static async Task<AuthResult> SignAsync(BastionClient client, string path, object body)
        {
            var response = await client.SendForJsonAsync<AuthResponse>("POST", path, body, requiresAuth: false);

            client.AuthToken = response.Token;
            return new AuthResult(response.Token, response.UserId);
        }

        /// <summary>Gets a stable anonymous device id (guid persisted in PlayerPrefs).</summary>
        public static string GetDeviceId()
        {
            const string key = "bastion.device.id";
            var id = UnityEngine.PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                UnityEngine.PlayerPrefs.SetString(key, id);
                UnityEngine.PlayerPrefs.Save();
            }
            return id;
        }
    }
}
