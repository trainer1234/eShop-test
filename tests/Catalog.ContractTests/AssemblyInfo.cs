[assembly: Xunit.CaptureConsole]
[assembly: Xunit.CaptureTrace]

// Consumer tests write pact files; provider tests read them. Keep the assembly single-threaded.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
