using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit.OpenCategories.Analyzers.V3;
using Xunit.OpenCategories.V3;

namespace Xunit.OpenCategories.Analyzers.Tests.V3;

public class CategoryAttributeAnalyzerTests
{
    [Fact]
    public async Task ReportsFactWithoutCategory()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;

            public class TestClass
            {
                [Fact]
                public void TestMethod() { }
            }
            """);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(CategoryAttributeAnalyzer.DiagnosticId, diagnostic.Id);
    }

    [Fact]
    public async Task ReportsTheoryWithoutCategory()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;

            public class TestClass
            {
                [Theory]
                public void TestMethod() { }
            }
            """);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(CategoryAttributeAnalyzer.DiagnosticId, diagnostic.Id);
    }

    [Fact]
    public async Task DoesNotReportFactWithMethodCategory()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;
            using Xunit.OpenCategories.V3;

            public class TestClass
            {
                [Fact]
                [UnitTest]
                public void TestMethod() { }
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportTheoryWithClassCategory()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;
            using Xunit.OpenCategories.V3;

            [UnitTest]
            public class TestClass
            {
                [Theory]
                public void TestMethod() { }
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportFactWithInheritedClassCategory()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;
            using Xunit.OpenCategories.V3;

            [UnitTest]
            public class BaseClass { }

            public class TestClass : BaseClass
            {
                [Fact]
                public void TestMethod() { }
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportFactWithAssemblyCategory()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;
            using Xunit.OpenCategories.V3;

            [assembly: UnitTest]

            public class TestClass
            {
                [Fact]
                public void TestMethod() { }
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportCustomCategoryAttribute()
    {
        var diagnostics = await GetDiagnostics(
            """
            using Xunit;
            using Xunit.OpenCategories.V3;

            public class CustomCategoryAttribute : BaseAttribute { }

            public class TestClass
            {
                [Fact]
                [CustomCategory]
                public void TestMethod() { }
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportNonTestMethod()
    {
        var diagnostics = await GetDiagnostics(
            """
            public class TestClass
            {
                public void TestMethod() { }
            }
            """);

        Assert.Empty(diagnostics);
    }

    private static async Task<ImmutableArray<Diagnostic>> GetDiagnostics(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            new CSharpParseOptions(LanguageVersion.Latest));

        var compilation = CSharpCompilation.Create(
            "AnalyzerTests",
            new[] { syntaxTree },
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Assert.DoesNotContain(
            compilation.GetDiagnostics(),
            diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        var analyzer = new CategoryAttributeAnalyzer();
        var compilationWithAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer));

        return await compilationWithAnalyzers.GetAnalyzerDiagnosticsAsync();
    }

    private static ImmutableArray<MetadataReference> GetReferences()
    {
        var references = new List<MetadataReference>();
        var trustedPlatformAssemblies =
            (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");

        if (trustedPlatformAssemblies != null)
        {
            references.AddRange(
                trustedPlatformAssemblies
                    .Split(Path.PathSeparator)
                    .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)));
        }

        references.Add(
            MetadataReference.CreateFromFile(
                typeof(Xunit.FactAttribute).Assembly.Location));
        references.Add(
            MetadataReference.CreateFromFile(
                typeof(UnitTestAttribute).Assembly.Location));

        return references.ToImmutableArray();
    }
}
