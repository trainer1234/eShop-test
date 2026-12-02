[assembly: Xunit.CaptureConsole]
[assembly: Xunit.CaptureTrace]

// Consumer tests write the pact file; provider tests read it.
// Keep the assembly single-threaded so ordering stays deterministic enough for local/CI demos.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
