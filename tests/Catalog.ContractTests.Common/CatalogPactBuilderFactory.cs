using PactNet;

namespace eShop.Catalog.ContractTests.Common;

/// <summary>Shared Pact builder setup for Catalog HTTP / messaging consumers.</summary>
public static class CatalogPactBuilderFactory
{
    public static PactConfig CreateConfig() => new()
    {
        PactDir = PactPaths.PactDirectory,
        Outputters = [new ConsolePactOutput()],
        LogLevel = PactLogLevel.Information
    };

    public static IPactBuilderV4 CreateHttpConsumer()
    {
        Directory.CreateDirectory(PactPaths.PactDirectory);

        return Pact
            .V4(PactPaths.HttpConsumerName, PactPaths.HttpProviderName, CreateConfig())
            .WithHttpInteractions();
    }

    public static IMessagePactBuilderV4 CreateMessageConsumer()
    {
        Directory.CreateDirectory(PactPaths.PactDirectory);

        return Pact
            .V4(PactPaths.MessageConsumerName, PactPaths.MessageProviderName, CreateConfig())
            .WithMessageInteractions();
    }
}
