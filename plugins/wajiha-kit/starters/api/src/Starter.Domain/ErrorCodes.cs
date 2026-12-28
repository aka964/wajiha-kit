namespace Starter.Domain;

/// <summary>
/// Every code a client can receive. Codes are a published contract: add, never rename.
/// Each one needs a message in both <c>Messages.resx</c> files of the API (a test checks it).
/// </summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string PayloadTooLarge = "PAYLOAD_TOO_LARGE";
    public const string TooManyRequests = "TOO_MANY_REQUESTS";
    public const string StaleVersion = "STALE_VERSION";
    public const string Unexpected = "UNEXPECTED";

    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";
    public const string WrongCurrentPassword = "WRONG_CURRENT_PASSWORD";

    public const string NotificationNotFound = "NOTIFICATION_NOT_FOUND";

    public const string UserNotFound = "USER_NOT_FOUND";
    public const string UsernameTaken = "USERNAME_TAKEN";
    public const string CannotChangeOwnAccess = "CANNOT_CHANGE_OWN_ACCESS";
    public const string CannotResetOwnPassword = "CANNOT_RESET_OWN_PASSWORD";

    public const string SupplierNotFound = "SUPPLIER_NOT_FOUND";
    public const string SupplierCodeTaken = "SUPPLIER_CODE_TAKEN";
}
