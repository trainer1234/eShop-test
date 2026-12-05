using PactNet.Infrastructure.Outputters;

namespace eShop.Catalog.ContractTests.Common;

/// <summary>
/// Forwards PactNet logs to the console (xUnit v3 captures console output by default).
/// </summary>
public sealed class ConsolePactOutput : IOutput
{
    public void WriteLine(string line) => Console.WriteLine(line);
}
