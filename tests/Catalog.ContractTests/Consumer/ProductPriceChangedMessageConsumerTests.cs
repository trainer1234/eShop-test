using System.Text.Json;
using eShop.Catalog.API.IntegrationEvents.Events;
using PactNet;
using PactNet.Matchers;

namespace eShop.Catalog.ContractTests.Consumer;

/// <summary>
/// Message contract: Webhooks.API expects Catalog to publish <see cref="ProductPriceChangedIntegrationEvent"/>.
/// Uses a separate consumer/provider name pair from the HTTP pact (Pact messaging guidance).
/// </summary>
public sealed class ProductPriceChangedMessageConsumerTests
{
    private readonly IMessagePactBuilderV4 _messagePact;
    private static readonly JsonSerializerOptions CamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ProductPriceChangedMessageConsumerTests()
    {
        Directory.CreateDirectory(PactPaths.PactDirectory);

        var config = new PactConfig
        {
            PactDir = PactPaths.PactDirectory,
            DefaultJsonSettings = CamelCase,
            Outputters = [new ConsolePactOutput()],
            LogLevel = PactLogLevel.Information
        };

        _messagePact = Pact
            .V4(PactPaths.MessageConsumerName, PactPaths.MessageProviderName, config)
            .WithMessageInteractions();
    }

    [Fact]
    public void Receives_ProductPriceChanged_Message()
    {
        // No Given()/provider-state here: message-only verification does not host /provider-states.
        _messagePact
            .ExpectsToReceive(CatalogPactGlossary.Messages.ProductPriceChanged)
            .WithMetadata("contentType", "application/json")
            .WithJsonContent(new
            {
                productId = Match.Integer(1),
                newPrice = Match.Decimal(24.99m),
                oldPrice = Match.Decimal(19.50m),
                id = Match.Regex(
                    "11111111-1111-1111-1111-111111111111",
                    "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$"),
                creationDate = Match.Type("2026-01-15T10:00:00Z")
            })
            .Verify<ProductPriceChangedIntegrationEvent>(message =>
            {
                // Stand-in for Webhooks.API's ProductPriceChangedIntegrationEventHandler.
                Assert.Equal(1, message.ProductId);
                Assert.Equal(24.99m, message.NewPrice);
                Assert.Equal(19.5m, message.OldPrice);
                Assert.NotEqual(Guid.Empty, message.Id);
            });
    }
}
