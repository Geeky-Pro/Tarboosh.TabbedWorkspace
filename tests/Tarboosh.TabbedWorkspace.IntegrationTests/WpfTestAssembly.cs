using Xunit;

// WPF BAML resource loading uses shared packaging infrastructure; run STA integration tests serially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
