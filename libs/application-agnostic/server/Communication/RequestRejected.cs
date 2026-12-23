namespace Oasis.Server.Communication;

public sealed class RequestRejected(string reason) : Exception(reason)
{
    public static RequestRejected From(ArgumentException invalid) => new(Reason(invalid));

    /// <summary>
    /// ArgumentException appends " (Parameter 'x')" to whatever message it was handed.
    /// A service answering over HTTP reports the parameter separately and so loses that
    /// suffix on the way back, which would make the very same rejection read differently
    /// depending on where the service happens to be running. Strip it on both paths.
    /// </summary>
    public static string Reason(ArgumentException invalid) =>
        invalid.ParamName is null
            ? invalid.Message
            : invalid.Message.Replace($" (Parameter '{invalid.ParamName}')", string.Empty);
}
