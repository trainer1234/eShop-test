using PactNet.Infrastructure.Outputters;

namespace eShop.Catalog.ContractTests;

/// <summary>
/// Forwards PactNet logs to the console (xUnit v3 captures console output by default).
/// </summary>
internal sealed class ConsolePactOutput : IOutput
{
    public void WriteLine(string line) => Console.WriteLine(line);
}
