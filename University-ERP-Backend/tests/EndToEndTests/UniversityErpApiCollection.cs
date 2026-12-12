namespace UniversityErp.Tests.EndToEnd;

using Xunit;

[CollectionDefinition(Name)]
public sealed class UniversityErpApiCollection : ICollectionFixture<UniversityErpApiFactory>
{
    public const string Name = "UniversityErpApi";
}
