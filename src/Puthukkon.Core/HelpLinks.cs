namespace Puthukkon.Core;

/// <summary>Builds the documentation link shown next to each diagnostic.</summary>
public static class HelpLinks
{
    private const string BaseUrl = "https://github.com/SamuraiKenshin/Puthukkon/blob/main/docs/rules/";

    /// <summary>Returns the rule page URL for <paramref name="ruleId"/>.</summary>
    public static string For(string ruleId) => BaseUrl + ruleId + ".md";
}
