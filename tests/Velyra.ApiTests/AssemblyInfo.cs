using Xunit;

// SQL-backed classes must not compete for several SQL Server instances at once.
// Concurrency explicitly exercised inside a test (such as settlement) is retained.
[assembly: CollectionBehavior(MaxParallelThreads = 1)]
