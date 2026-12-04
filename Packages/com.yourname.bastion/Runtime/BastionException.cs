using System;

namespace Bastion
{
    public enum BastionErrorType
    {
        Network,     // request never reached the server / timed out
        Auth,        // 401: bad API key, bad credentials or expired token
        Forbidden,   // 403
        NotFound,    // 404
        Conflict,    // 409
        PayloadTooLarge, // 413
        Server,      // 5xx
        Parse       // unexpected response body
    }

    /// <summary>Everything the SDK throws on failure. Inspect <see cref="Type"/> to react.</summary>
    public class BastionException : Exception
    {
        public BastionErrorType Type { get; }
        public long HttpStatusCode { get; }

        public BastionException(BastionErrorType type, long httpStatusCode, string message)
            : base(message)
        {
            Type = type;
            HttpStatusCode = httpStatusCode;
        }

        public static BastionErrorType FromHttpStatus(long code) => code switch
        {
            401 => BastionErrorType.Auth,
            403 => BastionErrorType.Forbidden,
            404 => BastionErrorType.NotFound,
            409 => BastionErrorType.Conflict,
            413 => BastionErrorType.PayloadTooLarge,
            >= 500 => BastionErrorType.Server,
            _ => BastionErrorType.Server
        };
    }
}
