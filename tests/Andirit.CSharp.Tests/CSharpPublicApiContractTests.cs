using Andirit;

namespace Andirit.CSharp.Tests;

public sealed class CSharpPublicApiContractTests
{
    [Fact]
    public void CSharp_PublicTypeSnapshot_IsIntentional()
    {
        var actual = typeof(CSharpCodeGraphPlugin).Assembly
            .GetExportedTypes()
            .Select(type => type.FullName!)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var expected = new[]
        {
            "Andirit.CSharp.AndiritHostBuilderExtensions",
            "Andirit.CSharpCodeGraphPlugin",
            "Andirit.VerifiedMetadataReference"
        }.Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(expected, actual);
    }
}
