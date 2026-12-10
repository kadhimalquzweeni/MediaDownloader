namespace MediaDownloader.Services;

public sealed class YtDlpException : Exception
{
    public YtDlpException(string message, int? exitCode = null, string? standardError = null)
        : base(message)
    {
        ExitCode = exitCode;
        StandardError = standardError;
    }

    public int? ExitCode { get; }

    public string? StandardError { get; }
}
