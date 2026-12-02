// Tests layer: puts all database-backed API tests in one xUnit collection so they run one after another.
namespace GameStore.Tests;

/// <summary>Marker for the collection that shares the single gamestore_test database (no parallel runs).</summary>
[CollectionDefinition("Database")]
public class DatabaseCollection;
