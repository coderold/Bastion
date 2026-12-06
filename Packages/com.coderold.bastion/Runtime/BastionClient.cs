using System;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Bastion
{
    /// <summary>
    /// The single networking entry point every SDK module goes through.
    /// Injects the X-Api-Key header on all requests and the Bearer token
    /// on authenticated ones. All methods are Task-based and main-thread safe:
    /// continuation runs on Unity's main thread via the operation callback.
    /// </summary>
    public class BastionClient
    {
        private readonly BastionConfig _config;

        /// <summary>Player session token. Set by BastionAuth on login/register/guest.</summary>
        public string AuthToken { get; set; }

        public BastionConfig Config => _config;

        public BastionClient(BastionConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>Does a health check on the server. No API key needed.</summary>
        public async Task<bool> IsServerHealthyAsync()
        {
            var response = await SendAsync("GET", "/health", null, requiresAuth: false);
            return response.IsSuccess;
        }

        /// <summary>Sends the request and returns (success, status code, raw body).</summary>
        public Task<HttpResponse> SendAsync(string method, string path, object body, bool requiresAuth)
        {
            return SendRawAsync(method, path, body, requiresAuth);
        }

        /// <summary>Sends the request and deserializes the JSON body to T on success.</summary>
        public async Task<T> SendForJsonAsync<T>(string method, string path, object body, bool requiresAuth)
        {
            var response = await SendRawAsync(method, path, body, requiresAuth);
            if (!response.IsSuccess)
                throw new BastionException(BastionException.FromHttpStatus(response.StatusCode), response.StatusCode,
                    response.Body);

            try
            {
                return JsonConvert.DeserializeObject<T>(response.Body);
            }
            catch (JsonException e)
            {
                throw new BastionException(BastionErrorType.Parse, response.StatusCode,
                    $"Could not parse server response: {e.Message}");
            }
        }

        private async Task<HttpResponse> SendRawAsync(string method, string path, object body, bool requiresAuth)
        {
            if (string.IsNullOrEmpty(_config.ServerUrl))
                throw new BastionException(BastionErrorType.Parse, 0, "BastionConfig.ServerUrl is not set.");

            using var request = new UnityWebRequest($"{_config.ServerUrl.TrimEnd('/')}{path}", method)
            {
                timeout = Mathf.Max(1, (int)_config.RequestTimeoutSeconds),
                downloadHandler = new DownloadHandlerBuffer()
            };

            request.SetRequestHeader("X-Api-Key", _config.ApiKey);
            request.SetRequestHeader("Accept", "application/json");

            if (requiresAuth)
            {
                if (string.IsNullOrEmpty(AuthToken))
                    throw new BastionException(BastionErrorType.Auth, 0,
                        "Not signed in: call BastionAuth.Register/Login/Guest first.");

                request.SetRequestHeader("Authorization", $"Bearer {AuthToken}");
            }

            if (body is not null)
            {
                var json = body is string s ? s : JsonConvert.SerializeObject(body);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            await SendRequestOnMainThreadAsync(request);

            var isNetworkError = request.result == UnityWebRequest.Result.ConnectionError
                              || request.result == UnityWebRequest.Result.DataProcessingError;
            if (isNetworkError)
                throw new BastionException(BastionErrorType.Network, 0, request.error);

            return new HttpResponse(
                (long)request.responseCode,
                request.downloadHandler?.text ?? string.Empty,
                request.result == UnityWebRequest.Result.Success);
        }

        private static Task SendRequestOnMainThreadAsync(UnityWebRequest request)
        {
            var tcs = new TaskCompletionSource<bool>();

            var operation = request.SendWebRequest();
            operation.completed += _ => tcs.TrySetResult(true);

            return tcs.Task;
        }

        public readonly struct HttpResponse
        {
            public long StatusCode { get; }
            public string Body { get; }
            public bool IsSuccess { get; }

            public HttpResponse(long statusCode, string body, bool isSuccess)
            {
                StatusCode = statusCode;
                Body = body;
                IsSuccess = isSuccess;
            }
        }
    }
}
