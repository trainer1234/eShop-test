using eShop.Catalog.API;
using eShop.Catalog.API.Infrastructure.Repositories;
using eShop.Catalog.API.IntegrationEvents;
using eShop.Catalog.API.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// Hosts the real Catalog minimal APIs on a TCP port (required by PactNet's native verifier).
/// </summary>
internal sealed class CatalogProviderHost : IAsyncDisposable
{
    private WebApplication? _app;
    private readonly InMemoryCatalogRepository _repository = new();

    public Uri ServerUri { get; private set; } = null!;

    public async Task StartAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
        });

        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        builder.Services.AddApiVersioning(options =>
        {
            options.ReportApiVersions = true;
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.DefaultApiVersion = new Asp.Versioning.ApiVersion(2, 0);
        });

        builder.Services.AddSingleton(_repository);
        builder.Services.AddSingleton<ICatalogRepository>(_repository);
        builder.Services.AddSingleton<ICatalogAI, FakeCatalogAI>();
        builder.Services.AddSingleton<ICatalogIntegrationEventService, NoOpCatalogIntegrationEventService>();
        builder.Services.AddSingleton(Options.Create(new CatalogOptions()));
        builder.Services.AddScoped(sp => new CatalogServices(
            sp.GetRequiredService<ICatalogRepository>(),
            sp.GetRequiredService<ICatalogAI>(),
            sp.GetRequiredService<IOptions<CatalogOptions>>(),
            sp.GetRequiredService<ILogger<CatalogServices>>(),
            sp.GetRequiredService<ICatalogIntegrationEventService>()));

        var app = builder.Build();

        app.MapPost("/provider-states", (ProviderState state) =>
        {
            ApplyProviderState(state);
            return Results.Ok();
        });

        app.MapCatalogApi();
        await app.StartAsync();

        var addresses = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()
            ?.Addresses
            ?? throw new InvalidOperationException("Provider host has no listening addresses.");

        ServerUri = new Uri(addresses.Single());
        _app = app;
    }

    private void ApplyProviderState(ProviderState state)
    {
        switch (state.State)
        {
            case CatalogPactGlossary.States.CatalogItemExists:
            case CatalogPactGlossary.States.CatalogItemWithId1Exists:
            {
                var id = int.TryParse(state.GetParam(CatalogPactGlossary.StateParams.Id), out var parsed) ? parsed : 1;
                _repository.SeedItem(id);
                break;
            }
            case CatalogPactGlossary.States.CatalogItemDoesNotExist:
                _repository.SeedEmpty();
                break;
            case CatalogPactGlossary.States.CatalogItemsExistForBrand:
            {
                var brandId = int.TryParse(state.GetParam(CatalogPactGlossary.StateParams.BrandId), out var parsed) ? parsed : 1;
                _repository.SeedItemsForBrand(brandId);
                break;
            }
            case CatalogPactGlossary.States.CatalogItemsExistForIds:
            {
                var rawIds = state.GetParam(CatalogPactGlossary.StateParams.Ids);
                var ids = rawIds is not null
                    ? rawIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(int.Parse)
                    : [1, 2];
                _repository.SeedItemsForIds(ids);
                break;
            }
            case CatalogPactGlossary.States.CatalogBrandsExist:
                _repository.SeedBrands();
                break;
            case CatalogPactGlossary.States.NoCatalogBrandsExist:
                _repository.SeedEmpty();
                break;
            default:
                _repository.Reset();
                break;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
