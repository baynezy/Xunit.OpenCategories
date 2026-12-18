using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Xunit.OpenCategories.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CategoryAttributeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "XOC001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Test methods must have a category attribute",
        "Test method '{0}' must have a category attribute",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(AnalyzeCompilation);
    }

    private static void AnalyzeCompilation(CompilationStartAnalysisContext context)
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
                traitAttribute),
            SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol? factAttribute,
        INamedTypeSymbol? theoryAttribute,
        INamedTypeSymbol traitAttribute)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        var methodSymbol = context.SemanticModel.GetDeclaredSymbol(method);

        if (methodSymbol == null ||
            !HasTestAttribute(methodSymbol, factAttribute, theoryAttribute))
        {
            return;
        }

        if (HasCategoryAttribute(methodSymbol, traitAttribute))
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(Rule, method.Identifier.GetLocation(), methodSymbol.Name));
    }

    private static bool HasTestAttribute(
        IMethodSymbol method,
        INamedTypeSymbol? factAttribute,
        INamedTypeSymbol? theoryAttribute)
    {
        foreach (var attribute in method.GetAttributes())
        {
            if (IsDerivedFrom(attribute.AttributeClass, factAttribute) ||
                IsDerivedFrom(attribute.AttributeClass, theoryAttribute))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasCategoryAttribute(
        IMethodSymbol method,
        INamedTypeSymbol traitAttribute)
    {
        if (HasCategoryAttribute(method.GetAttributes(), traitAttribute))
        {
            return true;
        }

        for (var type = method.ContainingType; type != null; type = type.BaseType)
        {
            if (HasCategoryAttribute(type.GetAttributes(), traitAttribute))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasCategoryAttribute(
        ImmutableArray<AttributeData> attributes,
        INamedTypeSymbol traitAttribute)
    {
        foreach (var attribute in attributes)
        {
            if (ImplementsTraitAttribute(attribute.AttributeClass, traitAttribute))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ImplementsTraitAttribute(
        INamedTypeSymbol? attributeType,
        INamedTypeSymbol traitAttribute)
    {
        if (attributeType == null)
        {
            return false;
        }

        foreach (var interfaceType in attributeType.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(interfaceType, traitAttribute))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDerivedFrom(
        INamedTypeSymbol? attributeType,
        INamedTypeSymbol? expectedType)
    {
        if (attributeType == null || expectedType == null)
        {
            return false;
        }

        for (var type = attributeType; type != null; type = type.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(type, expectedType))
            {
                return true;
            }
        }

        return false;
    }
}
