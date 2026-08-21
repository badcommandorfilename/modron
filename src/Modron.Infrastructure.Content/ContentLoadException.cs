namespace Modron.Infrastructure.Content;

/// <summary>Raised when a content file cannot be loaded. Always names the file.</summary>
public sealed class ContentLoadException : Exception
{
    public ContentLoadException(string file, string problem)
        : base($"Content file '{file}' cannot be loaded: {problem}")
    {
        File = file;
        Problem = problem;
    }

    public ContentLoadException(string file, string problem, Exception inner)
        : base($"Content file '{file}' cannot be loaded: {problem}", inner)
    {
        File = file;
        Problem = problem;
    }

    public string File { get; }

    public string Problem { get; }
}
