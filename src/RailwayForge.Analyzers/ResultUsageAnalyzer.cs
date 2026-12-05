using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace RailwayForge.Analyzers;

/// <summary>
/// Compile-time Errors-as-Values enforcement for RailwayForge and C# 15 [Union] Result types:
///   RF0001: Result return values must be inspected, returned, or explicitly discarded with '_ = ...'.
///   RF0002: Result union structs must not be constructed via default or parameterless new().
///   RF0003: Result&lt;T, TError&gt; should not use identical or overlapping types for T and TError (ambiguous union matching).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResultUsageAnalyzer : DiagnosticAnalyzer
{
    public const string UnusedResultId = "RF0001";
    public const string DefaultResultId = "RF0002";
    public const string SameTypeResultId = "RF0003";

    private static readonly DiagnosticDescriptor UnusedResultRule = new(
        id: UnusedResultId,
        title: "Result value is discarded without inspection",
        messageFormat: "Return value of type '{0}' must be inspected, returned, or explicitly discarded with '_ = ...'",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DefaultResultRule = new(
        id: DefaultResultId,
        title: "Uninitialized default Result union",
        messageFormat: "Do not construct '{0}' with default or parameterless new(); return an explicit value or error instead",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor SameTypeResultRule = new(
        id: SameTypeResultId,
        title: "Result<T, TError> uses identical or overlapping success and error types",
        messageFormat: "Result type '{0}' uses identical or overlapping types ('{1}' and '{2}') for value and error; use distinct non-overlapping types so union conversions and switch matching remain unambiguous",
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(UnusedResultRule, DefaultResultRule, SameTypeResultRule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(AnalyzeExpressionStatement, SyntaxKind.ExpressionStatement);
        context.RegisterSyntaxNodeAction(AnalyzeArrowExpressionClause, SyntaxKind.ArrowExpressionClause);
        context.RegisterSyntaxNodeAction(AnalyzeLambdaExpression,
            SyntaxKind.SimpleLambdaExpression,
            SyntaxKind.ParenthesizedLambdaExpression);
        context.RegisterSyntaxNodeAction(AnalyzeDefaultExpression,
            SyntaxKind.DefaultExpression,
            SyntaxKind.DefaultLiteralExpression,
            SyntaxKind.ObjectCreationExpression,
            SyntaxKind.ImplicitObjectCreationExpression,
            SyntaxKind.ArrayCreationExpression,
            SyntaxKind.StackAllocArrayCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeGenericName, SyntaxKind.GenericName);
        context.RegisterSyntaxNodeAction(AnalyzeIdentifierAlias, SyntaxKind.IdentifierName);
        context.RegisterOperationAction(AnalyzeVariableDeclarator, OperationKind.VariableDeclarator);
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        context.RegisterOperationAction(AnalyzeReturnOperation, OperationKind.Return);
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expr)
    {
        while (expr is ParenthesizedExpressionSyntax p)
            expr = p.Expression;
        return expr;
    }

    private static void AnalyzeExpressionStatement(SyntaxNodeAnalysisContext context)
    {
        var stmt = (ExpressionStatementSyntax)context.Node;
        var expr = UnwrapParentheses(stmt.Expression);

        // Explicit discards (_ = Foo()) and assignments are intentional.
        if (expr is AssignmentExpressionSyntax) return;

        var typeInfo = context.SemanticModel.GetTypeInfo(expr, context.CancellationToken);
        if (IsResultOrAsyncResultType(typeInfo.Type, out var matchedType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UnusedResultRule,
                expr.GetLocation(),
                matchedType!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static void AnalyzeArrowExpressionClause(SyntaxNodeAnalysisContext context)
    {
        var arrow = (ArrowExpressionClauseSyntax)context.Node;
        if (UnwrapParentheses(arrow.Expression) is AssignmentExpressionSyntax) return;

        bool discardsValue = false;
        if (arrow.Parent is not null)
        {
            var declared = context.SemanticModel.GetDeclaredSymbol(arrow.Parent, context.CancellationToken);
            if (declared is IMethodSymbol methodSym)
                discardsValue = methodSym.ReturnsVoid || IsNonGenericTaskOrValueTask(methodSym.ReturnType);
            else if (declared is IPropertySymbol propSym)
                discardsValue = IsNonGenericTaskOrValueTask(propSym.Type);
        }

        if (!discardsValue) return;

        var typeInfo = context.SemanticModel.GetTypeInfo(arrow.Expression, context.CancellationToken);
        if (IsResultOrAsyncResultType(typeInfo.Type, out var matchedType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UnusedResultRule,
                arrow.Expression.GetLocation(),
                matchedType!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static void AnalyzeLambdaExpression(SyntaxNodeAnalysisContext context)
    {
        var lambda = (LambdaExpressionSyntax)context.Node;
        if (lambda.ExpressionBody is null || UnwrapParentheses(lambda.ExpressionBody) is AssignmentExpressionSyntax)
            return;

        if (context.SemanticModel.GetSymbolInfo(lambda, context.CancellationToken).Symbol is not IMethodSymbol lambdaSym)
            return;

        if (!lambdaSym.ReturnsVoid && !IsNonGenericTaskOrValueTask(lambdaSym.ReturnType))
            return;

        var typeInfo = context.SemanticModel.GetTypeInfo(lambda.ExpressionBody, context.CancellationToken);
        if (IsResultOrAsyncResultType(typeInfo.Type, out var matchedType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UnusedResultRule,
                lambda.ExpressionBody.GetLocation(),
                matchedType!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static bool IsNonGenericTaskOrValueTask(ITypeSymbol type) =>
        type is INamedTypeSymbol { Arity: 0, Name: "Task" or "ValueTask" } nts &&
        nts.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks";

    private static void AnalyzeDefaultExpression(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is ObjectCreationExpressionSyntax oce && oce.ArgumentList?.Arguments.Count > 0)
            return;
        if (context.Node is ImplicitObjectCreationExpressionSyntax ioce && ioce.ArgumentList.Arguments.Count > 0)
            return;

        if (context.Node is ArrayCreationExpressionSyntax ace)
        {
            if (ace.Initializer is not null) return;
            if (IsZeroLengthArrayRank(ace.Type.RankSpecifiers, context.SemanticModel, context.CancellationToken)) return;
            var arrayType = context.SemanticModel.GetTypeInfo(ace, context.CancellationToken).Type as IArrayTypeSymbol;
            if (IsResultType(arrayType?.ElementType))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DefaultResultRule,
                    ace.GetLocation(),
                    arrayType!.ElementType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
            }
            return;
        }

        if (context.Node is StackAllocArrayCreationExpressionSyntax sace)
        {
            if (sace.Initializer is not null) return;
            if (sace.Type is ArrayTypeSyntax ats && IsZeroLengthArrayRank(ats.RankSpecifiers, context.SemanticModel, context.CancellationToken)) return;
            var saceTypeInfo = context.SemanticModel.GetTypeInfo(sace, context.CancellationToken);
            var ptrOrSpanType = saceTypeInfo.Type ?? saceTypeInfo.ConvertedType;
            ITypeSymbol? elem = ptrOrSpanType switch
            {
                IPointerTypeSymbol pts => pts.PointedAtType,
                INamedTypeSymbol { Arity: 1, Name: "Span" or "ReadOnlySpan" } nts
                    when nts.ContainingNamespace?.ToDisplayString() == "System" => nts.TypeArguments[0],
                _ => sace.Type is ArrayTypeSyntax arraySyntax
                    ? context.SemanticModel.GetTypeInfo(arraySyntax.ElementType, context.CancellationToken).Type
                    : null,
            };
            if (IsResultType(elem))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DefaultResultRule,
                    sace.GetLocation(),
                    elem!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
            }
            return;
        }

        var typeInfo = context.SemanticModel.GetTypeInfo(context.Node, context.CancellationToken);
        var type = context.Node is ObjectCreationExpressionSyntax or DefaultExpressionSyntax
            ? typeInfo.Type ?? typeInfo.ConvertedType
            : typeInfo.ConvertedType ?? typeInfo.Type;
        if (IsResultType(type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DefaultResultRule,
                context.Node.GetLocation(),
                type!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static bool IsZeroLengthArrayRank(
        SyntaxList<ArrayRankSpecifierSyntax> ranks,
        SemanticModel model,
        CancellationToken ct)
    {
        if (ranks.Count != 1) return false;
        foreach (var sizeExpr in ranks[0].Sizes)
        {
            var cv = model.GetConstantValue(sizeExpr, ct);
            if (cv.HasValue && cv.Value is int i && i == 0) return true;
            if (cv.HasValue && cv.Value is long l && l == 0) return true;
            if (cv.HasValue && cv.Value is uint u && u == 0) return true;
            if (cv.HasValue && cv.Value is ulong ul && ul == 0) return true;
        }
        return false;
    }

    private static void AnalyzeGenericName(SyntaxNodeAnalysisContext context)
    {
        var generic = (GenericNameSyntax)context.Node;
        if (generic.TypeArgumentList.Arguments.Count != 2) return;
        if (generic.Parent is CrefSyntax || generic.Ancestors().OfType<DocumentationCommentTriviaSyntax>().Any())
            return;

        var symbolInfo = context.SemanticModel.GetSymbolInfo(generic, context.CancellationToken);
        var named = symbolInfo.Symbol as INamedTypeSymbol
            ?? context.SemanticModel.GetTypeInfo(generic, context.CancellationToken).Type as INamedTypeSymbol;
        if (named is null || !IsRailwayResultTwoArity(named)) return;

        CheckAndReportAmbiguousResult(context.ReportDiagnostic, generic.GetLocation(), named, context.Compilation);
    }

    private static void AnalyzeIdentifierAlias(SyntaxNodeAnalysisContext context)
    {
        var id = (IdentifierNameSyntax)context.Node;
        if (id.Parent is UsingDirectiveSyntax or CrefSyntax || id.Ancestors().OfType<DocumentationCommentTriviaSyntax>().Any())
            return;

        var alias = context.SemanticModel.GetAliasInfo(id, context.CancellationToken);
        if (alias?.Target is INamedTypeSymbol named && IsRailwayResultTwoArity(named))
        {
            CheckAndReportAmbiguousResult(context.ReportDiagnostic, id.GetLocation(), named, context.Compilation);
        }
    }

    private static void AnalyzeVariableDeclarator(OperationAnalysisContext context)
    {
        var declarator = (IVariableDeclaratorOperation)context.Operation;
        if (declarator.Syntax is not VariableDeclaratorSyntax vds) return;
        if (vds.Parent is not VariableDeclarationSyntax decl || !decl.Type.IsVar) return;
        if (declarator.Symbol.Type is INamedTypeSymbol named && IsRailwayResultTwoArity(named))
        {
            CheckAndReportAmbiguousResult(context.ReportDiagnostic, vds.GetLocation(), named, context.Compilation);
        }
    }

    private static INamedTypeSymbol? UnwrapResultTwoArity(ITypeSymbol? type)
    {
        if (type is INamedTypeSymbol direct && IsRailwayResultTwoArity(direct))
            return direct;

        if (type is INamedTypeSymbol { Arity: 1 } wrapper)
        {
            var ns = wrapper.ContainingNamespace?.ToDisplayString();
            if (ns == "System.Threading.Tasks" && wrapper.Name is "Task" or "ValueTask" &&
                wrapper.TypeArguments[0] is INamedTypeSymbol inner && IsRailwayResultTwoArity(inner))
            {
                return inner;
            }
        }
        return null;
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var op = context.Operation;
        var named = UnwrapResultTwoArity(op.Type);
        if (named is null)
            return;
        if (!AreTypesAmbiguous(named.TypeArguments[0], named.TypeArguments[1], context.Compilation))
            return;

        // Skip await/conversion wrappers when checking initializer, assignment, or return context.
        IOperation? parent = op.Parent is IAwaitOperation awaitOp ? awaitOp.Parent : op.Parent;
        while (parent is IConversionOperation conv)
            parent = conv.Parent;

        // Avoid duplicating RF0003 when already reported on explicit GenericNameSyntax or var declarator.
        if (op.Type is INamedTypeSymbol directOp && IsRailwayResultTwoArity(directOp) &&
            parent is IVariableInitializerOperation { Parent: IVariableDeclaratorOperation { Syntax: VariableDeclaratorSyntax vds } } &&
            vds.Parent is VariableDeclarationSyntax)
        {
            return;
        }

        if (parent is ISimpleAssignmentOperation { Target: not IDiscardOperation } assign &&
            UnwrapResultTwoArity(assign.Target.Type) is not null)
        {
            return;
        }

        if (parent is IReturnOperation ret)
        {
            var returnType = GetEnclosingReturnTypeForAmbiguousResult(ret, context.ContainingSymbol);
            if (UnwrapResultTwoArity(returnType) is not null)
                return;
        }

        if (op is IInvocationOperation inv &&
            inv.TargetMethod.ContainingType is { } ct &&
            ct.ContainingNamespace?.ToDisplayString() == "RailwayForge")
        {
            CheckAndReportAmbiguousResult(context.ReportDiagnostic, op.Syntax.GetLocation(), named, context.Compilation);
        }
    }

    private static ITypeSymbol? GetEnclosingReturnTypeForAmbiguousResult(IReturnOperation ret, ISymbol containingSymbol)
    {
        for (var cur = ret.Parent; cur is not null; cur = cur.Parent)
        {
            if (cur is IAnonymousFunctionOperation anon)
            {
                if (anon.Parent is IDelegateCreationOperation { Parent: IVariableInitializerOperation { Parent: IVariableDeclaratorOperation { Syntax: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax decl } } } } &&
                    decl.Type.IsVar)
                {
                    return null;
                }
                return anon.Symbol.ReturnType;
            }
            if (cur is ILocalFunctionOperation local)
                return local.Symbol.ReturnType;
        }
        return (containingSymbol as IMethodSymbol)?.ReturnType;
    }

    private static ITypeSymbol? GetEnclosingReturnType(IReturnOperation ret, ISymbol containingSymbol)
    {
        for (var cur = ret.Parent; cur is not null; cur = cur.Parent)
        {
            if (cur is IAnonymousFunctionOperation anon)
                return anon.Symbol.ReturnType;
            if (cur is ILocalFunctionOperation local)
                return local.Symbol.ReturnType;
        }
        return (containingSymbol as IMethodSymbol)?.ReturnType;
    }

    private static void AnalyzeReturnOperation(OperationAnalysisContext context)
    {
        var ret = (IReturnOperation)context.Operation;
        if (ret.ReturnedValue is null || ret.Syntax is not ReturnStatementSyntax) return;
        var returnType = GetEnclosingReturnType(ret, context.ContainingSymbol);
        if (returnType is null) return;
        if (returnType.SpecialType != SpecialType.System_Void && !IsNonGenericTaskOrValueTask(returnType)) return;

        var returned = ret.ReturnedValue;
        while (returned is IConversionOperation conv)
            returned = conv.Operand;

        if (IsResultOrAsyncResultType(returned.Type, out var matchedType))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UnusedResultRule,
                returned.Syntax.GetLocation(),
                matchedType!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static bool IsRailwayResultTwoArity(INamedTypeSymbol? named) =>
        named is not null &&
        named.Arity == 2 &&
        named.Name == "Result" &&
        named.ContainingType is null &&
        named.ContainingNamespace?.ToDisplayString() == "RailwayForge";

    private static void CheckAndReportAmbiguousResult(
        Action<Diagnostic> report,
        Location location,
        INamedTypeSymbol named,
        Compilation compilation)
    {
        var tVal = named.TypeArguments[0];
        var tErr = named.TypeArguments[1];
        if (AreTypesAmbiguous(tVal, tErr, compilation))
        {
            report(Diagnostic.Create(
                SameTypeResultRule,
                location,
                named.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                tVal.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                tErr.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static bool AreTypesAmbiguous(ITypeSymbol tVal, ITypeSymbol tErr, Compilation compilation)
    {
        if (SymbolEqualityComparer.Default.Equals(tVal, tErr))
            return true;

        if (tVal.TypeKind == TypeKind.Error || tErr.TypeKind == TypeKind.Error)
            return false;

        if (tVal is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nVal &&
            AreTypesAmbiguous(nVal.TypeArguments[0], tErr, compilation))
            return true;

        if (tErr is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nErr &&
            AreTypesAmbiguous(tVal, nErr.TypeArguments[0], compilation))
            return true;

        if (tVal is ITypeParameterSymbol tp1 && tErr is ITypeParameterSymbol tp2)
            return TypeParameterConstrainsTo(tp1, tp2, new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default))
                || TypeParameterConstrainsTo(tp2, tp1, new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default));

        if (tVal is ITypeParameterSymbol tpVal)
            return TypeParameterConstrainsTo(tpVal, tErr, new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default));

        if (tErr is ITypeParameterSymbol tpErr)
            return TypeParameterConstrainsTo(tpErr, tVal, new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default));

        var conv1 = compilation.ClassifyConversion(tVal, tErr);
        if (conv1.IsImplicit && (conv1.IsIdentity || conv1.IsReference || conv1.IsBoxing || conv1.IsNullable))
            return true;

        var conv2 = compilation.ClassifyConversion(tErr, tVal);
        if (conv2.IsImplicit && (conv2.IsIdentity || conv2.IsReference || conv2.IsBoxing || conv2.IsNullable))
            return true;

        return false;
    }

    private static bool TypeParameterConstrainsTo(
        ITypeParameterSymbol source,
        ITypeSymbol target,
        HashSet<ITypeParameterSymbol> visited)
    {
        if (target.SpecialType == SpecialType.System_Object || target.TypeKind == TypeKind.Dynamic)
            return true;

        if (source.HasValueTypeConstraint && target.SpecialType == SpecialType.System_ValueType)
            return true;

        if (!visited.Add(source))
            return false;

        foreach (var c in source.ConstraintTypes)
        {
            if (SymbolEqualityComparer.Default.Equals(c, target))
                return true;
            if (c is INamedTypeSymbol cNamed)
            {
                for (var b = cNamed.BaseType; b is not null; b = b.BaseType)
                {
                    if (SymbolEqualityComparer.Default.Equals(b, target))
                        return true;
                }
                if (cNamed.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, target)))
                    return true;
            }
            if (c is ITypeParameterSymbol next && TypeParameterConstrainsTo(next, target, visited))
                return true;
        }
        return false;
    }

    private static bool IsResultOrAsyncResultType(ITypeSymbol? type, out ITypeSymbol? matchedType)
    {
        if (IsResultType(type))
        {
            matchedType = type;
            return true;
        }

        if (type is INamedTypeSymbol { Arity: 1 } wrapper)
        {
            var ns = wrapper.ContainingNamespace?.ToDisplayString();
            bool isAsyncOrNullableWrapper =
                (ns == "System" && wrapper.Name == "Nullable") ||
                (ns == "System.Threading.Tasks" && wrapper.Name is "Task" or "ValueTask") ||
                (ns == "System.Runtime.CompilerServices" &&
                 wrapper.Name is "ConfiguredTaskAwaitable" or "ConfiguredValueTaskAwaitable");

            if (isAsyncOrNullableWrapper && IsResultType(wrapper.TypeArguments[0]))
            {
                matchedType = wrapper.TypeArguments[0];
                return true;
            }
        }

        matchedType = null;
        return false;
    }

    private static bool IsResultType(ITypeSymbol? type)
    {
        if (type is not INamedTypeSymbol named) return false;
        var ns = named.ContainingNamespace?.ToDisplayString();
        if (named.ContainingType is null && ns == "RailwayForge" && named.Name == "Result")
            return true;

        // Also enforce on custom C# 15 [Union] structs following the *Result naming convention.
        if (named.IsValueType && named.Name.EndsWith("Result", StringComparison.Ordinal))
        {
            bool hasUnionAttr = named.GetAttributes().Any(a =>
                a.AttributeClass?.Name == "UnionAttribute" &&
                a.AttributeClass.ContainingNamespace?.ToDisplayString() == "System.Runtime.CompilerServices");
            if (hasUnionAttr) return true;
        }

        return false;
    }
}
