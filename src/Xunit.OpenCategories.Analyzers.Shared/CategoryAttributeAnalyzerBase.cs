using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Xunit.OpenCategories.Analyzers.Shared;

public abstract class CategoryAttributeAnalyzerBase : DiagnosticAnalyzer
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

    protected abstract void AnalyzeCompilation(CompilationStartAnalysisContext context);

    protected static void AnalyzeMethod(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol? factAttribute,
        INamedTypeSymbol? theoryAttribute,
        Func<IMethodSymbol, bool> hasCategoryAttribute)
    {
        var method = (MethodDeclarationSyntax)context.Node;
        var methodSymbol = context.SemanticModel.GetDeclaredSymbol(
            method,
            context.CancellationToken);

        if (methodSymbol == null ||
            !HasTestAttribute(methodSymbol, factAttribute, theoryAttribute) ||
            hasCategoryAttribute(methodSymbol))
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(Rule, method.Identifier.GetLocation(), methodSymbol.Name));
    }

    protected static bool HasTestAttribute(
        IMethodSymbol method,
        INamedTypeSymbol? factAttribute,
        INamedTypeSymbol? theoryAttribute)
    {
        return method.GetAttributes().Any(attribute =>
            IsDerivedFrom(attribute.AttributeClass, factAttribute) ||
            IsDerivedFrom(attribute.AttributeClass, theoryAttribute));
    }

    protected static bool IsDerivedFrom(
        INamedTypeSymbol? attributeType,
        INamedTypeSymbol? expectedType)
    {
        return attributeType != null &&
               expectedType != null &&
               GetBaseTypes(attributeType).Any(
                   type => SymbolEqualityComparer.Default.Equals(type, expectedType));
    }

    protected static IEnumerable<INamedTypeSymbol> GetBaseTypes(
        INamedTypeSymbol? type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            yield return current;
        }
    }
}
