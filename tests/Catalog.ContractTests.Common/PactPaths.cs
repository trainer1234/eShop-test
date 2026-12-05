namespace eShop.Catalog.ContractTests.Common;

/// <summary>
/// Consumer/provider names and local pact file locations for the Catalog contract demo.
/// </summary>
public static class PactPaths
{
    public const string HttpConsumerName = "WebApp";
    public const string HttpProviderName = "Catalog.API";

    /// <summary>
    /// Separate names for messaging (Pact guidance): HTTP and message contracts stay distinct.
    /// </summary>
    public const string MessageConsumerName = "Webhooks.API";
    public const string MessageProviderName = "Catalog.API.Messaging";

    private static string? _pactDirectory;

    /// <summary>
    /// Demo-only: pact JSON lives next to the consuming test project so consumer + provider share one file on disk.
    /// Override via <see cref="PactDirectory"/> setter when tests run from a different output layout.
    /// </summary>
    /// <remarks>
    /// Prefer <see cref="PactBrokerSettings"/> when a broker is available; real multi-repo setups
    /// do not rely on a repo-local <c>pacts/</c> folder.
    /// </remarks>
    public static string PactDirectory
    {
        get => _pactDirectory ??= Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "pacts"));
        set => _pactDirectory = value;
    }

    public static string HttpPactFilePath => Path.Combine(
        PactDirectory,
        $"{HttpConsumerName}-{HttpProviderName}.json");

    public static string MessagePactFilePath => Path.Combine(
        PactDirectory,
        $"{MessageConsumerName}-{MessageProviderName}.json");

    /// <summary>
    /// Isolated pact folder for OSS broker demos so the file-based clear-once demo cannot wipe it.
    /// </summary>
    public static string BrokerDemoPactDirectory => Path.Combine(PactDirectory, "broker-demo");

    public static string BrokerDemoHttpPactFilePath => Path.Combine(
        BrokerDemoPactDirectory,
        $"{HttpConsumerName}-{HttpProviderName}.json");

    // Back-compat aliases used while migrating call sites.
    public const string ConsumerName = HttpConsumerName;
    public const string ProviderName = HttpProviderName;
    public static string PactFilePath => HttpPactFilePath;
}
