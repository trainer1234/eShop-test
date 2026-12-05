using System.Text.Json;
using eShop.Catalog.API.IntegrationEvents.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PactNet;
using PactNet.Infrastructure.Outputters;
using PactNet.Verifier;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// Verifies Catalog's published <see cref="ProductPriceChangedIntegrationEvent"/> shape
/// against the Webhooks.API message pact.
/// </summary>
/// <remarks>
/// PactNet 5.0.1 requires <c>WithHttpEndpoint</c> before <c>WithMessages</c> as a workaround for
/// <see href="https://github.com/pact-foundation/pact-net/issues/530">pact-net#530</see>
/// (<c>message://</c> URL builder error when messaging is the only transport).
/// </remarks>
public sealed class VerifyCatalogMessagingProviderTests : IAsyncLifetime
{
    private WebApplication? _dummyHttpHost;
    private Uri _dummyHttpUri = null!;
    private PactVerifier? _verifier;

    private static readonly JsonSerializerOptions CamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async ValueTask InitializeAsync()
    {
        // Bind 127.0.0.1:0 (Kestrel forbids localhost:0), then advertise as localhost so
        // PactNet's message transport host matches its internal message server.
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _dummyHttpHost = builder.Build();
        _dummyHttpHost.MapGet("/", () => Results.Ok());
        await _dummyHttpHost.StartAsync();

        var addresses = _dummyHttpHost.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()
            ?.Addresses
            ?? throw new InvalidOperationException("Dummy HTTP host has no listening address.");

        var bound = new Uri(addresses.Single());
        _dummyHttpUri = new UriBuilder(bound) { Host = "localhost" }.Uri;

        var config = new PactVerifierConfig
        {
            Outputters = new List<IOutput>
            {
                new ConsolePactOutput()
            },
            LogLevel = PactLogLevel.Information
        };

        _verifier = new PactVerifier(PactPaths.MessageProviderName, config);
    }

    public async ValueTask DisposeAsync()
    {
        _verifier?.Dispose();
        if (_dummyHttpHost is not null)
        {
            await _dummyHttpHost.StopAsync();
            await _dummyHttpHost.DisposeAsync();
        }
    }

    [Fact]
    public void CatalogMessaging_Honours_Pact_With_Webhooks()
    {
        if (!File.Exists(PactPaths.MessagePactFilePath))
        {
            Assert.Skip($"Missing pact file at '{PactPaths.MessagePactFilePath}'. Run consumer tests first.");
        }

        _verifier!
            .WithHttpEndpoint(_dummyHttpUri) // required workaround for PactNet 5.0.1 message-only verify
            .WithMessages(scenarios =>
            {
                scenarios.Add(CatalogPactGlossary.Messages.ProductPriceChanged, () =>
                {
                    return new ProductPriceChangedIntegrationEvent(
                        ProductId: 1,
                        NewPrice: 24.99m,
                        OldPrice: 19.5m)
                    {
                        Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        CreationDate = DateTime.Parse("2026-01-15T10:00:00Z").ToUniversalTime()
                    };
                });
            }, CamelCase)
            .WithFileSource(new FileInfo(PactPaths.MessagePactFilePath))
            .Verify();
    }
}
