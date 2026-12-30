using Xunit;

// Each test class starts a SQL Server instance. Bound infrastructure concurrency
// so the suite can run on development machines with limited Docker memory.
[assembly: CollectionBehavior(MaxParallelThreads = 1)]
