namespace Puthukkon.Cli;

/// <summary>Process exit codes, as documented in <c>docs/04-cli-spec.md</c>.</summary>
internal static class ExitCodes
{
    public const int Success = 0;
    public const int GateFailed = 1;
    public const int InvalidArguments = 2;
    public const int LoadFailure = 3;
    public const int FixRolledBack = 4;
    public const int Unexpected = 99;
}

/// <summary>An expected failure: the message is shown without a stack trace and the process ends with the given code.</summary>
internal sealed class CliException(int exitCode, string message) : Exception(message)
{
    public int ExitCode { get; } = exitCode;

    public static CliException Invalid(string message) => new(ExitCodes.InvalidArguments, message);

    public static CliException Load(string message) => new(ExitCodes.LoadFailure, message);
}
