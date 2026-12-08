# Semanticus.Dax

A clean-room, zero-dependency .NET 8 DAX lexer, parser, and lossless syntax tree built in the Roslyn red/green style.

Use it to build Power BI and Microsoft Fabric linters, code generators, CI checks, refactoring tools, or editor integrations without pulling in external runtimes or model libraries.

## Install

```bash
dotnet add package Semanticus.Dax
```

Targets `net8.0` with zero dependencies outside the .NET base class library.

## Quick start

### Parse a measure expression

```csharp
using Semanticus.Dax.Syntax;

var source = """
    VAR TotalSales = SUM('Sales'[Amount])
    RETURN
        DIVIDE(TotalSales, [Order Count], 0)
    """;

DaxSyntaxTree tree = DaxSyntaxTree.ParseExpression(source);
ExpressionCompilationUnitSyntax root = tree.GetExpressionRoot();

// Full lossless round-trip, including whitespace and comments
Console.WriteLine(root.ToFullString() == source); // True
Console.WriteLine($"Diagnostics: {tree.GetDiagnostics().Count}"); // 0
```

### Parse a full DAX query

Supports `DEFINE` (`MEASURE`, `COLUMN`, `TABLE`, `VAR`, `FUNCTION`, `MPARAMETER`, `ENTITY`, and metadata annotations such as `FORMAT_STRING` and `DESCRIPTION`), `EVALUATE`, `ORDER BY`, `START AT`, and `WITH VISUAL SHAPE` (`AXIS`, `GROUP`, `TOTAL`, `BLANKS`, `DENSIFY`).

```csharp
using Semanticus.Dax.Syntax;

var query = """
    DEFINE
        MEASURE 'Sales'[Net Sales] = SUM('Sales'[Amount])
            FORMAT_STRING = "$#,0.00"
    EVALUATE
        SUMMARIZECOLUMNS('Calendar'[Year], "Net", [Net Sales])
    WITH VISUAL SHAPE
        AXIS 0
            GROUP [Year]
            ORDER BY [Year] ASC
            BLANKS LAST
        DENSIFY "IsGrandTotalRowTotal"
    ORDER BY
        [Year] ASC
    """;

DaxSyntaxTree tree = DaxSyntaxTree.ParseQuery(query);
QueryCompilationUnitSyntax root = tree.GetQueryRoot();

Console.WriteLine($"Definitions: {root.DefineSection?.Definitions.Count}");
Console.WriteLine($"Evaluate statements: {root.Statements.Count}");
```

You can also parse user-defined function bodies (`DaxSyntaxTree.ParseUdfBody`), visual calculations (`DaxSyntaxTree.ParseVisualCalculation`), and formula definitions (`DaxSyntaxTree.ParseFormulaDefinition`).

### Inspect diagnostics with line and column spans

The parser recovers from broken or incomplete input and attaches `DAXL` (lexical) and `DAXP` (syntax) diagnostics with exact source spans.

```csharp
using Semanticus.Dax.Syntax;

var broken = "CALCULATE(SUM('Sales'[Amount]) + )";
DaxSyntaxTree tree = DaxSyntaxTree.ParseExpression(broken);

foreach (var diagnostic in tree.GetDiagnostics())
{
    var lineSpan = tree.GetLineSpan(diagnostic.Span);
    Console.WriteLine(
        $"{diagnostic.Code} ({lineSpan.Start.Line + 1},{lineSpan.Start.Character + 1}): {diagnostic.Message}");
}
```

### Rewrite a tree while preserving comments and formatting

Subclass `DaxSyntaxRewriter` to change selected tokens or nodes without disturbing surrounding whitespace, newlines, or comments.

```csharp
using Semanticus.Dax.Syntax;

var source = "/* keep comment */ SUM( 'Sales'[OldAmount] )";
var tree = DaxSyntaxTree.ParseExpression(source);

var rewriter = new RenameBracketedReferenceRewriter("OldAmount", "NetAmount");
SyntaxNode rewritten = rewriter.Visit(tree.Root)!;

Console.WriteLine(rewritten.ToFullString());
// Output: /* keep comment */ SUM( 'Sales'[NetAmount] )

sealed class RenameBracketedReferenceRewriter(string fromName, string toName) : DaxSyntaxRewriter
{
    public override SyntaxNode? VisitBracketedName(BracketedNameSyntax node)
    {
        if (string.Equals(node.Identifier.ValueText, fromName, StringComparison.OrdinalIgnoreCase))
        {
            var escaped = "[" + toName.Replace("]", "]]", StringComparison.Ordinal) + "]";
            return node.WithIdentifier(node.Identifier.WithText(escaped, toName));
        }

        return base.VisitBracketedName(node);
    }
}
```

## Design principles

- **Zero dependencies.** Only the .NET 8 BCL is referenced.
- **Lossless trees.** `tree.Root.ToFullString() == source` holds for every input, including invalid DAX, comments, and mixed line endings.
- **Total error recovery.** Any UTF-16 string produces a complete syntax tree with diagnostics and bounded nesting depth, never an unhandled parser crash.
- **Immutable and thread-safe.** Parsed trees and green nodes are immutable and safe to share across threads.
- **Fast.** Typical formulas parse in roughly 0.1 ms, with `CancellationToken` support on lexer and parser entry points.

## Scope

This package covers lexical and syntactic analysis only. Semantic binding, type/context analysis, and model evaluation are outside the scope of this library.

## Build and test

```bash
dotnet build Semanticus.Dax.sln -c Release
dotnet test Semanticus.Dax.sln -c Release --no-build
```

## Links and license

- Built and maintained by [Semanticus](https://semanticus.com.au).
- Licensed under the [MIT License](LICENSE).
