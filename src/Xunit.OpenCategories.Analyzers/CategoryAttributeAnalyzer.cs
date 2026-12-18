using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit.OpenCategories.Analyzers.Shared;

namespace Xunit.OpenCategories.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CategoryAttributeAnalyzer : CategoryAttributeAnalyzerBase
{
    protected override void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        var factAttribute = context.Compilation.GetTypeByMetadataName("Xunit.FactAttribute");
        var theoryAttribute = context.Compilation.GetTypeByMetadataName("Xunit.TheoryAttribute");
        var traitAttribute = context.Compilation.GetTypeByMetadataName("Xunit.Sdk.ITraitAttribute");

        if (traitAttribute == null ||
            (factAttribute == null && theoryAttribute == null))
        {
            return;
        }

        context.RegisterSyntaxNodeAction(
            syntaxContext => AnalyzeMethod(
                syntaxContext,
                factAttribute,
                theoryAttribute,
                method => HasCategoryAttribute(method, traitAttribute)),
            SyntaxKind.MethodDeclaration);
    }

    private static bool HasCategoryAttribute(
        IMethodSymbol method,
        INamedTypeSymbol traitAttribute)
    {
        if (HasCategoryAttribute(method.GetAttributes(), traitAttribute))
        {
            return true;
        }

        return GetBaseTypes(method.ContainingType).Any(
            type => HasCategoryAttribute(type.GetAttributes(), traitAttribute));
    }

    private static bool HasCategoryAttribute(
        ImmutableArray<AttributeData> attributes,
        INamedTypeSymbol traitAttribute)
    {
        return attributes.Any(
            attribute => ImplementsTraitAttribute(
                attribute.AttributeClass,
                traitAttribute));
    }

    private static bool ImplementsTraitAttribute(
        INamedTypeSymbol? attributeType,
        INamedTypeSymbol traitAttribute)
    {
        if (attributeType == null)
        {
            return false;
        }

        return attributeType.AllInterfaces.Any(
            interfaceType => SymbolEqualityComparer.Default.Equals(
                interfaceType,
                traitAttribute));
    }
}
