using eShop.Catalog.API.IntegrationEvents;
using eShop.EventBus.Events;

namespace eShop.Catalog.ContractTests.Provider;

internal sealed class NoOpCatalogIntegrationEventService : ICatalogIntegrationEventService
{
    public Task PublishThroughEventBusAsync(IntegrationEvent evt) => Task.CompletedTask;

    public Task SaveEventAndCatalogContextChangesAsync(IntegrationEvent evt) => Task.CompletedTask;
}
