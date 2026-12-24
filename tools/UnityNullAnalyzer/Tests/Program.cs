using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace OSM.UnityNullAnalyzer.Tests;

internal static class Program
{
    internal const string TargetPath = "Assets/OneStarMaker/X.cs";

    private static readonly MetadataReference Runtime =
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
    private static readonly CSharpParseOptions Language = new(LanguageVersion.CSharp9);
    private static readonly CSharpCompilationOptions Options =
        new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);

    private static async Task<int> Main()
    {
        var groups = new (string Name, Func<int, Task> Run, int Count)[]
        {
            (nameof(Cases.Operators), Cases.Operators, Cases.OperatorCases.Length),
            (nameof(Cases.NonTargets), Cases.NonTargets, Cases.NonTargetCases.Length),
            (nameof(Cases.LocalSuppression), Cases.LocalSuppression, 1),
            (nameof(Cases.ScopeAndIsolation), Cases.ScopeAndIsolation, Cases.ScopeCases.Length + 1)
        };
        var failures = 0;
        foreach (var (name, run, count) in groups)
        {
            var failed = 0;
            for (var index = 0; index < count; index++)
            {
                try
                {
                    await run(index);
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.Error.WriteLine($"{typeof(Cases).FullName}.{name}[{index + 1}] FAILED: {ex.Message}");
                }
            }

            if (count == 0)
                failed++;
            failures += failed;
            Console.WriteLine($"{typeof(Cases).FullName}.{name}: cases={count} failed={failed}");
        }

        return failures == 0 ? 0 : 1;
    }

    internal static MetadataReference CoreModule(string marker)
    {
        var source = """
            namespace UnityEngine
            {
                public class Object
                {
                    public static implicit operator bool(Object value) => true;
                    public static bool operator ==(Object left, Object right) => false;
                    public static bool operator !=(Object left, Object right) => true;
                    public override bool Equals(object? other) => false;
                    public override int GetHashCode() => 0;
                    public string name => "";
                }
                public class Component : Object { }
                public class Indexed : Component
                {
                    public string this[int index] => "";
                }
            }
            """;
        // Emit independent assembly images with the same identity and different contents.
        return Emit("UnityEngine.CoreModule", source + $"\ninternal class {marker} {{ }}");
    }

    internal static MetadataReference Emit(string name, string source)
    {
        using var image = new MemoryStream();
        var result = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source, Language)], [Runtime], Options)
            .Emit(image);
        if (!result.Success)
            throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
        return MetadataReference.CreateFromImage(image.ToArray());
    }

    internal static async Task Check(
        string markedSource, MetadataReference? reference, DiagnosticAnalyzer analyzer,
        string path = TargetPath, string? expectedError = null)
    {
        var source = new StringBuilder();
        var expected = new List<(string Id, TextSpan Span)>();
        var end = 0;
        foreach (Match match in Regex.Matches(markedSource, @"\[\|(?<id>OSMFN\d{3}):(?<text>[^|]+)\|\]"))
        {
            source.Append(markedSource, end, match.Index - end);
            var token = match.Groups["text"].Value;
            expected.Add((match.Groups["id"].Value, new TextSpan(source.Length, token.Length)));
            source.Append(token);
            end = match.Index + match.Length;
        }
        source.Append(markedSource, end, markedSource.Length - end);

        var tree = CSharpSyntaxTree.ParseText(source.ToString(), Language, path);
        var compilation = CSharpCompilation.Create("Fixture", [tree],
            reference is null ? [Runtime] : [Runtime, reference], Options);
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        if (expectedError is null ? errors.Length != 0 : errors.Length != 1 || errors[0].Id != expectedError)
            throw new InvalidOperationException($"Unexpected compiler errors: {string.Join(", ", errors.Select(d => d.ToString()))}");

        var diagnostics = (await compilation.WithAnalyzers(ImmutableArray.Create(analyzer)).GetAnalyzerDiagnosticsAsync())
            .OrderBy(d => d.Location.SourceSpan.Start).ThenBy(d => d.Id, StringComparer.Ordinal).ToArray();
        var actual = diagnostics.Select(d => (d.Id, d.Location.SourceSpan));
        if (!actual.SequenceEqual(expected) ||
            diagnostics.Any(d => d.Severity != DiagnosticSeverity.Warning || d.Location.SourceTree != tree))
        {
            throw new InvalidOperationException(
                $"Expected [{string.Join(", ", expected)}] in {path}. Actual [{string.Join(", ", diagnostics.Select(d => d.ToString()))}].");
        }
    }
}
