namespace Amiki.Application.Assistant;

/// <summary>The model couldn't answer. <see cref="Message"/> is safe to show to you.</summary>
/// <param name="RateLimited">The free tier's limit was hit; trying again later will work.</param>
/// <param name="busy">This model is overloaded or doesn't answer; another one may.</param>
public sealed class LanguageModelException(string message, bool rateLimited = false, bool busy = false) : Exception(message)
{
    public bool RateLimited { get; } = rateLimited;
    public bool Busy { get; } = busy;
}
