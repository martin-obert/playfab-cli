using PlayFab;

namespace PlayFab.Cli.Infrastructure;

public sealed class PlayFabCallException : Exception
{
    public PlayFabErrorCode ErrorCode { get; }
    public string Operation { get; }
    public string Target { get; }

    public PlayFabCallException(PlayFabErrorCode errorCode, string operation, string target, string message)
        : base(message)
    {
        ErrorCode = errorCode;
        Operation = operation;
        Target = target;
    }

    public static PlayFabCallException FromError(PlayFabError error, string operation, string target)
    {
        var message = PlayFabErrorMessages.GetMessage(error.Error, operation, target)
                      ?? $"{operation} failed for '{target}': {error.ErrorMessage}";
        return new PlayFabCallException(error.Error, operation, target, message);
    }
}
