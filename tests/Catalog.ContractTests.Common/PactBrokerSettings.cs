using System.Net.Http.Headers;
using System.Text;
using PactNet.Verifier;

namespace eShop.Catalog.ContractTests.Common;

/// <summary>
/// Env-based OSS Pact Broker configuration (prefer self-hosted broker over PactFlow).
/// Local file demos use <see cref="PactPaths"/>; broker demos use this type + Docker Compose under
/// <c>tests/Catalog.ContractTests/broker</c>.
/// </summary>
/// <remarks>
/// Suggested vars:
/// <list type="bullet">
/// <item><c>PACT_BROKER_BASE_URI</c> — e.g. http://localhost:9292 (defaults to that for broker demos)</item>
/// <item><c>PACT_BROKER_TOKEN</c> — bearer token (optional)</item>
/// <item><c>PACT_BROKER_USERNAME</c> / <c>PACT_BROKER_PASSWORD</c> — basic auth (optional)</item>
/// <item><c>PACT_BROKER_CONSUMER_VERSION</c> — defaults to <c>demo</c></item>
/// <item><c>PACT_BROKER_PROVIDER_VERSION</c> — defaults to <c>demo</c></item>
/// <item><c>PACT_BROKER_BRANCH</c> — defaults to <c>main</c></item>
/// </list>
/// </remarks>
public static class PactBrokerSettings
{
    public const string BaseUriEnvironmentVariable = "PACT_BROKER_BASE_URI";
    public const string TokenEnvironmentVariable = "PACT_BROKER_TOKEN";
    public const string UsernameEnvironmentVariable = "PACT_BROKER_USERNAME";
    public const string PasswordEnvironmentVariable = "PACT_BROKER_PASSWORD";
    public const string ConsumerVersionEnvironmentVariable = "PACT_BROKER_CONSUMER_VERSION";
    public const string ProviderVersionEnvironmentVariable = "PACT_BROKER_PROVIDER_VERSION";
    public const string BranchEnvironmentVariable = "PACT_BROKER_BRANCH";

    /// <summary>Default local OSS broker from <c>broker/docker-compose.yml</c>.</summary>
    public static Uri DefaultDemoBaseUri { get; } = new("http://localhost:9292/");

    public static Uri? BaseUriFromEnvironment
    {
        get
        {
            var raw = Environment.GetEnvironmentVariable(BaseUriEnvironmentVariable);
            return Uri.TryCreate(raw, UriKind.Absolute, out var uri) ? EnsureTrailingSlash(uri) : null;
        }
    }

    /// <summary>Env URI when set; otherwise the local Docker Compose demo URI.</summary>
    public static Uri EffectiveBaseUri => BaseUriFromEnvironment ?? DefaultDemoBaseUri;

    /// <summary>True only when <c>PACT_BROKER_BASE_URI</c> is explicitly set.</summary>
    public static bool IsConfigured => BaseUriFromEnvironment is not null;

    public static string? Token => Environment.GetEnvironmentVariable(TokenEnvironmentVariable);

    public static string? Username => Environment.GetEnvironmentVariable(UsernameEnvironmentVariable);

    public static string? Password => Environment.GetEnvironmentVariable(PasswordEnvironmentVariable);

    public static string ConsumerVersion =>
        Environment.GetEnvironmentVariable(ConsumerVersionEnvironmentVariable) is { Length: > 0 } v
            ? v
            : "demo";

    public static string ProviderVersion =>
        Environment.GetEnvironmentVariable(ProviderVersionEnvironmentVariable) is { Length: > 0 } v
            ? v
            : "demo";

    public static string Branch =>
        Environment.GetEnvironmentVariable(BranchEnvironmentVariable) is { Length: > 0 } v
            ? v
            : "main";

    /// <summary>
    /// When a broker URI is configured via env, wire <see cref="IPactVerifier.WithPactBrokerSource"/>;
    /// otherwise keep the local file source used by the file-based demo.
    /// </summary>
    public static IPactVerifierSource ConfigureSource(IPactVerifier verifier, FileInfo localPactFile)
    {
        if (!IsConfigured || BaseUriFromEnvironment is null)
        {
            return verifier.WithFileSource(localPactFile);
        }

        return ConfigureBrokerSource(verifier, BaseUriFromEnvironment);
    }

    /// <summary>Always verifies against a Pact Broker (used by the OSS broker demo tests).</summary>
    public static IPactVerifierSource ConfigureBrokerSource(IPactVerifier verifier, Uri? brokerUri = null)
    {
        var uri = EnsureTrailingSlash(brokerUri ?? EffectiveBaseUri);

        return verifier.WithPactBrokerSource(uri, options =>
        {
            ApplyAuthentication(options);

            options.ConsumerVersionSelectors(
                new ConsumerVersionSelector
                {
                    Latest = true,
                    Branch = Branch,
                    Consumer = PactPaths.HttpConsumerName
                });

            options.PublishResults(true, ProviderVersion, publish =>
            {
                publish.ProviderBranch(Branch);
            });
        });
    }

    /// <summary>GET /diagnostic/status/heartbeat — requires <c>PACT_BROKER_PUBLIC_HEARTBEAT=true</c>.</summary>
    public static async Task<bool> IsBrokerAvailableAsync(Uri? brokerUri = null, CancellationToken cancellationToken = default)
    {
        var uri = EnsureTrailingSlash(brokerUri ?? EffectiveBaseUri);
        try
        {
            using var client = CreateHttpClient(uri);
            using var response = await client.GetAsync("diagnostic/status/heartbeat", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Waits until the broker has a pact for <paramref name="consumer"/>→<paramref name="provider"/>
    /// on <see cref="Branch"/> (latest). Avoids provider verify racing ahead of consumer publish in CI.
    /// </summary>
    public static async Task WaitForPublishedPactAsync(
        string consumer = PactPaths.HttpConsumerName,
        string provider = PactPaths.HttpProviderName,
        TimeSpan? timeout = null,
        Uri? brokerUri = null,
        CancellationToken cancellationToken = default)
    {
        var uri = EnsureTrailingSlash(brokerUri ?? EffectiveBaseUri);
        var path =
            $"pacts/provider/{Uri.EscapeDataString(provider)}/consumer/{Uri.EscapeDataString(consumer)}/branch/{Uri.EscapeDataString(Branch)}/latest";
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(60));

        using var client = CreateHttpClient(uri);

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                using var response = await client.GetAsync(path, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Broker may still be settling after publish.
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        throw new TimeoutException(
            $"Timed out waiting for pact '{consumer}' → '{provider}' on branch '{Branch}' at '{uri}{path}'. " +
            "Run the consumer broker publish test first (or check PACT_BROKER_BRANCH).");
    }

    /// <summary>
    /// Publishes a local pact JSON to the OSS broker (HTTP API), then records the consumer branch.
    /// Prefer the <c>pact-broker publish</c> CLI in real CI; this keeps the demo self-contained.
    /// </summary>
    public static async Task PublishPactAsync(
        FileInfo pactFile,
        string? consumerVersion = null,
        string? branch = null,
        Uri? brokerUri = null,
        CancellationToken cancellationToken = default)
    {
        if (!pactFile.Exists)
        {
            throw new FileNotFoundException("Pact file not found for broker publish.", pactFile.FullName);
        }

        var version = consumerVersion ?? ConsumerVersion;
        var consumerBranch = branch ?? Branch;
        var uri = EnsureTrailingSlash(brokerUri ?? EffectiveBaseUri);

        var pactJson = await File.ReadAllTextAsync(pactFile.FullName, cancellationToken);
        var (consumer, provider) = ReadConsumerProviderNames(pactJson);

        using var client = CreateHttpClient(uri);

        var publishPath =
            $"pacts/provider/{Uri.EscapeDataString(provider)}/consumer/{Uri.EscapeDataString(consumer)}/version/{Uri.EscapeDataString(version)}";
        using (var publishContent = new StringContent(pactJson, Encoding.UTF8, "application/json"))
        using (var publishResponse = await client.PutAsync(publishPath, publishContent, cancellationToken))
        {
            var body = await publishResponse.Content.ReadAsStringAsync(cancellationToken);
            if (!publishResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Failed to publish pact to '{uri}{publishPath}': {(int)publishResponse.StatusCode} {publishResponse.ReasonPhrase}. {body}");
            }
        }

        var branchPath =
            $"pacticipants/{Uri.EscapeDataString(consumer)}/branches/{Uri.EscapeDataString(consumerBranch)}/versions/{Uri.EscapeDataString(version)}";
        using (var branchContent = new StringContent("{}", Encoding.UTF8, "application/json"))
        using (var branchResponse = await client.PutAsync(branchPath, branchContent, cancellationToken))
        {
            var body = await branchResponse.Content.ReadAsStringAsync(cancellationToken);
            if (!branchResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Failed to set consumer branch at '{uri}{branchPath}': {(int)branchResponse.StatusCode} {branchResponse.ReasonPhrase}. {body}");
            }
        }
    }

    public static HttpClient CreateHttpClient(Uri? brokerUri = null)
    {
        var client = new HttpClient
        {
            BaseAddress = EnsureTrailingSlash(brokerUri ?? EffectiveBaseUri),
            Timeout = TimeSpan.FromSeconds(30)
        };

        if (!string.IsNullOrWhiteSpace(Token))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }
        else if (!string.IsNullOrWhiteSpace(Username))
        {
            var raw = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Username}:{Password ?? string.Empty}"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", raw);
        }

        return client;
    }

    private static void ApplyAuthentication(IPactBrokerOptions options)
    {
        if (!string.IsNullOrWhiteSpace(Token))
        {
            options.TokenAuthentication(Token);
        }
        else if (!string.IsNullOrWhiteSpace(Username))
        {
            options.BasicAuthentication(Username!, Password ?? string.Empty);
        }
    }

    private static (string Consumer, string Provider) ReadConsumerProviderNames(string pactJson)
    {
        using var document = System.Text.Json.JsonDocument.Parse(pactJson);
        var root = document.RootElement;

        if (!root.TryGetProperty("consumer", out var consumerEl) ||
            !consumerEl.TryGetProperty("name", out var consumerName) ||
            !root.TryGetProperty("provider", out var providerEl) ||
            !providerEl.TryGetProperty("name", out var providerName))
        {
            throw new InvalidOperationException("Pact JSON is missing consumer.name / provider.name.");
        }

        return (consumerName.GetString()!, providerName.GetString()!);
    }

    private static Uri EnsureTrailingSlash(Uri uri)
    {
        var text = uri.AbsoluteUri;
        return text.EndsWith('/') ? uri : new Uri(text + "/");
    }
}
