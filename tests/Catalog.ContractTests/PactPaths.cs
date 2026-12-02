namespace eShop.Catalog.ContractTests;

internal static class PactPaths
{
    public const string ConsumerName = "WebApp";
    public const string ProviderName = "Catalog.API";

    /// <summary>
    /// Demo-only: pact JSON lives next to this test project so consumer + provider share one file on disk.
    /// </summary>
    /// <remarks>
    /// ENHANCEMENT: Replace file sharing with <see href="https://pactflow.io">PactFlow</see> /
    /// Pact Broker publish + fetch (and optionally can-i-deploy). Real multi-repo setups do not
    /// rely on a repo-local <c>pacts/</c> folder.
    /// </remarks>
    public static string PactDirectory { get; } = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "pacts"));

    public static string PactFilePath { get; } = Path.Combine(
        PactDirectory,
        $"{ConsumerName}-{ProviderName}.json");
}
