using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit.OpenCategories.Analyzers.Shared;

namespace Xunit.OpenCategories.Analyzers.V3;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CategoryAttributeAnalyzer : CategoryAttributeAnalyzerBase
{
    protected override void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        var factAttribute = context.Compilation.GetTypeByMetadataName("Xunit.FactAttribute");
        var theoryAttribute = context.Compilation.GetTypeByMetadataName("Xunit.TheoryAttribute");
        var baseAttribute = context.Compilation.GetTypeByMetadataName(
            "Xunit.OpenCategories.V3.BaseAttribute");

        if (baseAttribute == null ||
            (factAttribute == null && theoryAttribute == null))
        {
            return;
        }

        context.RegisterSyntaxNodeAction(
            syntaxContext => AnalyzeMethod(
                syntaxContext,
                factAttribute,
                theoryAttribute,
                method => HasCategoryAttribute(
                    method,
                    baseAttribute,
                    syntaxContext.SemanticModel.Compilation)),
            SyntaxKind.MethodDeclaration);
    }

    private static bool HasCategoryAttribute(
        IMethodSymbol method,
        INamedTypeSymbol baseAttribute,
        Compilation compilation)
    {
        if (HasCategoryAttribute(method.GetAttributes(), baseAttribute) ||
            HasCategoryAttribute(compilation.Assembly.GetAttributes(), baseAttribute))
        {
            return true;
        }

        return GetBaseTypes(method.ContainingType).Any(
            type => HasCategoryAttribute(type.GetAttributes(), baseAttribute));
    }

    private static bool HasCategoryAttribute(
        ImmutableArray<AttributeData> attributes,
        INamedTypeSymbol baseAttribute)
    {
        return attributes.Any(
            attribute => IsDerivedFrom(
                attribute.AttributeClass,
                baseAttribute));
    }
}
