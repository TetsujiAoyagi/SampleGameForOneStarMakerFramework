#nullable enable

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace OSM.UnityNullAnalyzer
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FakeNullAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor ConditionalAccess =
            Rule("OSMFN001", "Unity object conditional access");
        private static readonly DiagnosticDescriptor Coalescing =
            Rule("OSMFN002", "Unity object null coalescing");
        private static readonly DiagnosticDescriptor NullPattern =
            Rule("OSMFN003", "Unity object null pattern");
        private static readonly DiagnosticDescriptor ReferenceEquality =
            Rule("OSMFN004", "Unity object reference null check",
                " If you need CLR reference identity, confirm that intent.");

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
            ImmutableArray.Create(ConditionalAccess, Coalescing, NullPattern, ReferenceEquality);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start =>
            {
                var unityObject = UnityObjectType.Resolve(start.Compilation);
                if (unityObject == null)
                    return;

                start.RegisterSyntaxNodeAction(
                    node => AnalyzeConditionalAccess(node, unityObject), SyntaxKind.ConditionalAccessExpression);
                start.RegisterSyntaxNodeAction(
                    node => AnalyzeCoalescing(node, unityObject), SyntaxKind.CoalesceExpression, SyntaxKind.CoalesceAssignmentExpression);
                start.RegisterSyntaxNodeAction(
                    node => AnalyzeNullPattern(node, unityObject), SyntaxKind.IsPatternExpression);

                var referenceEquals = start.Compilation.GetSpecialType(SpecialType.System_Object)
                    .GetMembers(nameof(ReferenceEquals)).OfType<IMethodSymbol>()
                    .FirstOrDefault(method => method.IsStatic && method.Parameters.Length == 2 &&
                        method.Parameters.All(parameter => parameter.Type.SpecialType == SpecialType.System_Object));
                if (referenceEquals != null)
                {
                    start.RegisterSyntaxNodeAction(
                        node => AnalyzeInvocation(node, unityObject, referenceEquals), SyntaxKind.InvocationExpression);
                }
            });
        }

        private static DiagnosticDescriptor Rule(string id, string title, string note = "") =>
            new DiagnosticDescriptor(id, title,
                "'{0}' can compare as null after destruction. This check uses CLR null and can miss destroyed objects. " +
                "Use == null or != null for Unity lifetime checks. Store expressions with side effects in a local to evaluate them once." + note,
                "Unity", DiagnosticSeverity.Warning, isEnabledByDefault: true);

        private static void AnalyzeConditionalAccess(SyntaxNodeAnalysisContext context, INamedTypeSymbol unityObject)
        {
            if (!SourceScope.Contains(context.Node.SyntaxTree.FilePath))
                return;

            var access = (ConditionalAccessExpressionSyntax)context.Node;
            Report(context, unityObject, access.Expression, access.OperatorToken, ConditionalAccess);
        }

        private static void AnalyzeCoalescing(SyntaxNodeAnalysisContext context, INamedTypeSymbol unityObject)
        {
            if (!SourceScope.Contains(context.Node.SyntaxTree.FilePath))
                return;

            if (context.Node is BinaryExpressionSyntax binary)
                Report(context, unityObject, binary.Left, binary.OperatorToken, Coalescing);
            else if (context.Node is AssignmentExpressionSyntax assignment)
                Report(context, unityObject, assignment.Left, assignment.OperatorToken, Coalescing);
        }

        private static void AnalyzeNullPattern(SyntaxNodeAnalysisContext context, INamedTypeSymbol unityObject)
        {
            if (!SourceScope.Contains(context.Node.SyntaxTree.FilePath))
                return;

            var check = (IsPatternExpressionSyntax)context.Node;
            var pattern = UnwrapParentheses(check.Pattern);
            if (pattern is UnaryPatternSyntax negation && negation.IsKind(SyntaxKind.NotPattern))
                pattern = UnwrapParentheses(negation.Pattern);

            if (pattern is ConstantPatternSyntax constant &&
                UnwrapParentheses(constant.Expression).IsKind(SyntaxKind.NullLiteralExpression))
                Report(context, unityObject, check.Expression, check.IsKeyword, NullPattern);
        }

        private static void AnalyzeInvocation(
            SyntaxNodeAnalysisContext context, INamedTypeSymbol unityObject, IMethodSymbol referenceEquals)
        {
            var call = (InvocationExpressionSyntax)context.Node;
            var name = UnwrapParentheses(call.Expression) switch
            {
                SimpleNameSyntax simple => simple.Identifier,
                MemberAccessExpressionSyntax member => member.Name.Identifier,
                _ => default
            };
            if (name.ValueText != nameof(ReferenceEquals) ||
                call.ArgumentList.Arguments.Count != 2 ||
                !SourceScope.Contains(call.SyntaxTree.FilePath) ||
                !SymbolEqualityComparer.Default.Equals(
                    context.SemanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol, referenceEquals))
            {
                return;
            }

            var left = call.ArgumentList.Arguments[0].Expression;
            var right = call.ArgumentList.Arguments[1].Expression;
            var leftIsNull = IsNullConstant(context, left);
            var rightIsNull = IsNullConstant(context, right);
            if (leftIsNull != rightIsNull)
                Report(context, unityObject, leftIsNull ? right : left, name, ReferenceEquality);
        }

        private static PatternSyntax UnwrapParentheses(PatternSyntax pattern)
        {
            while (pattern is ParenthesizedPatternSyntax parenthesized)
                pattern = parenthesized.Pattern;

            return pattern;
        }

        private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized)
                expression = parenthesized.Expression;

            return expression;
        }

        private static bool IsNullConstant(SyntaxNodeAnalysisContext context, ExpressionSyntax expression)
        {
            var value = context.SemanticModel.GetConstantValue(expression, context.CancellationToken);
            return value.HasValue && value.Value == null;
        }

        private static void Report(
            SyntaxNodeAnalysisContext context, INamedTypeSymbol unityObject, ExpressionSyntax expression,
            SyntaxToken token, DiagnosticDescriptor rule)
        {
            // Type excludes the implicit conversion to System.Object at ReferenceEquals arguments.
            var type = context.SemanticModel.GetTypeInfo(expression, context.CancellationToken).Type;
            if (type != null && UnityObjectType.Matches(type, unityObject))
                context.ReportDiagnostic(Diagnostic.Create(rule, token.GetLocation(), type.ToDisplayString()));
        }
    }
}
