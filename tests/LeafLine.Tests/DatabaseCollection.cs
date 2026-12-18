using Xunit;

namespace LeafLine.Tests;

/// <summary>
/// All database tests share one app host and run one after another. Two hosts starting at once would race on the same migrations and seeding.
/// </summary>
[CollectionDefinition("Database")]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture> { }
