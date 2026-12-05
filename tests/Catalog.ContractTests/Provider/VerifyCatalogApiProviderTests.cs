using PactNet;
using PactNet.Infrastructure.Outputters;
using PactNet.Verifier;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// Replays the WebApp→Catalog.API HTTP pact against a live Catalog provider host.
/// Class name is prefixed with Verify so it sorts after Consumer* when the assembly is single-threaded.
/// </summary>
public sealed class VerifyCatalogApiProviderTests : IAsyncLifetime
{
    private readonly CatalogProviderHost _host = new();

    public async ValueTask InitializeAsync()
    {
        await _host.StartAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public void CatalogApi_Honours_Http_Pact_With_WebApp()
    {
        if (!File.Exists(PactPaths.HttpPactFilePath))
        {
            Assert.Skip($"Missing pact file at '{PactPaths.HttpPactFilePath}'. Run consumer tests first.");
        }

        var config = new PactVerifierConfig
        {
            Outputters = new List<IOutput>
            {
                new ConsolePactOutput()
            },
            LogLevel = PactLogLevel.Information
        };

        using var verifier = new PactVerifier(PactPaths.HttpProviderName, config);

        // File-based demo. OSS broker publish+verify lives in CatalogOssBrokerEndToEndTests.
        verifier
            .WithHttpEndpoint(_host.ServerUri)
            .WithFileSource(new FileInfo(PactPaths.HttpPactFilePath))
            .WithProviderStateUrl(new Uri(_host.ServerUri, "/provider-states"))
            .Verify();
    }
}
