namespace RemoteDesk.Extensions.Abstractions.Contributions;

public interface ILocaleContribution
{
    string ModuleName { get; }

    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LanguageBundles { get; }
}
