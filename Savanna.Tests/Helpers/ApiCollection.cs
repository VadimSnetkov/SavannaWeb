namespace Savanna.Tests.Helpers;

// Serilog host lifetimes must not overlap between WebApplicationFactory tests.
[CollectionDefinition("Simulation API", DisableParallelization = true)]
public sealed class ApiCollection { }
