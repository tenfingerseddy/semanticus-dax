using Semanticus.Dax.Syntax;
using Semanticus.Dax.Text;
using Xunit;
using static Semanticus.Dax.Tests.ParseHarness;

namespace Semanticus.Dax.Tests;

/// <summary>
/// In-process depth guard and iterative walker tests for deep formulas.
/// </summary>
public class DeepFormulaTests
{
    [Fact]
    public void G_P_REC_008b_a_caret_chain_hits_the_depth_counter_not_the_stack()
    {
        const int carets = 1_000;
        var source = Repeat("1 ^ ", carets) + "1";

        var tree = Parse(source);

        Assert.Equal(source, tree.Root.ToFullString());
        Assert.True(CountOf(tree, DaxParserDiagnosticCodes.MaximumNestingDepthExceeded) >= 1,
            $"{carets} carets exceeds the 256 default nesting limit, so the depth counter must stop descent.");
    }

    [Fact]
    public void A_caret_chain_nests_exactly_as_deep_as_the_limit_allows_and_no_deeper()
    {
        const int limit = 8;
        const int carets = 40;
        var options = Options(maximumNestingDepth: limit);
        var source = Repeat("1 ^ ", carets) + "1";

        var tree = Parse(source, options);

        Assert.Equal(source, tree.Root.ToFullString());
        Assert.True(CountOf(tree, DaxParserDiagnosticCodes.MaximumNestingDepthExceeded) >= 1,
            "The caret chain must be stopped by MaximumNestingDepth.");

        var spine = RightSpine(Expr(tree));

        Assert.Equal(limit + 1, spine.Count);
        Assert.IsType<MissingExpressionSyntax>(spine[^1].Right);
    }

    [Fact]
    public void A_udf_lambda_body_does_not_parse_one_level_deeper_than_the_limit()
    {
        var tree = ParseHarness.Parse("() => (1)", Options(sourceKind: DaxSourceKind.UdfBody, maximumNestingDepth: 1));

        Assert.Equal("() => (1)", tree.Root.ToFullString());
        Assert.True(CountOf(tree, DaxParserDiagnosticCodes.MaximumNestingDepthExceeded) >= 1,
            "The lambda occupies the single permitted level, so the parenthesized body must hit the limit.");
    }

    [Theory]
    [InlineData("() => 1", DaxSourceKind.UdfBody)]
    [InlineData("(x, y) => x + y", DaxSourceKind.UdfBody)]
    [InlineData("(x: INT64 VAL = 1) => (x)", DaxSourceKind.UdfBody)]
    [InlineData("() => (1)", DaxSourceKind.UdfBody)]
    [InlineData("SUM([a]) + 1", DaxSourceKind.Expression)]
    [InlineData("VAR a = (1) RETURN a", DaxSourceKind.Expression)]
    public void The_nesting_depth_counter_returns_to_zero(string source, DaxSourceKind sourceKind)
    {
        var finalDepth = DaxParser.ParseRootAndReportFinalDepth(
            DaxSourceText.From(source), Options(sourceKind: sourceKind));

        Assert.Equal(0, finalDepth);
    }

    [Theory]
    [InlineData("() => (1)", DaxSourceKind.UdfBody)]
    [InlineData("(x) => ((x))", DaxSourceKind.UdfBody)]
    [InlineData("((((1))))", DaxSourceKind.Expression)]
    [InlineData("1 ^ 1 ^ 1 ^ 1 ^ 1", DaxSourceKind.Expression)]
    public void The_nesting_depth_counter_returns_to_zero_after_depth_recovery(string source, DaxSourceKind sourceKind)
    {
        var options = Options(sourceKind: sourceKind, maximumNestingDepth: 1);
        var finalDepth = DaxParser.ParseRootAndReportFinalDepth(DaxSourceText.From(source), options);

        Assert.Equal(0, finalDepth);

        var tree = Parse(source, options);
        Assert.True(CountOf(tree, DaxParserDiagnosticCodes.MaximumNestingDepthExceeded) >= 1,
            "This row is only meaningful if depth recovery fired.");
    }

    [Fact]
    public void C2_token_kind_and_span_sequence_matches_the_recursive_contract()
    {
        const int terms = 2_000;
        var chain = Repeat("1 + ", terms - 1) + "1";
        var trees = new[]
        {
            Parse($"F({chain}, 2)"),
            Parse($"VAR x = {chain} RETURN x"),
            ParseUdf($"(x) => F({chain}, x)"),
            Parse($"{chain} ) recovery")
        };

        foreach (var tree in trees)
        {
            var expected = RecursiveTokens(tree.Root)
                .Select(TokenContract).ToArray();
            var actual = tree.Root.DescendantTokens()
                .Select(TokenContract).ToArray();

            Assert.Equal(expected, actual);
        }

        static (SyntaxKind Kind, TextSpan Span, TextSpan FullSpan) TokenContract(SyntaxToken token)
            => (token.Kind, token.Span, token.FullSpan);
    }

    [Fact]
    public void C4_get_first_token_does_not_materialize_the_remaining_walk()
    {
        const int terms = 200_000;
        var tree = Parse(Repeat("1 + ", terms - 1) + "1");
        var touched = 0;
        SyntaxNode.DescendantTokenVisitObserver.Value = _ => touched++;

        try
        {
            var first = tree.Root.GetFirstToken();
            Assert.Equal(SyntaxKind.IntegerLiteralToken, first.Kind);
            Assert.Equal(new TextSpan(0, 1), first.Span);
            Assert.InRange(touched, terms, terms + 4);
        }
        finally
        {
            SyntaxNode.DescendantTokenVisitObserver.Value = null;
        }
    }

    private static IEnumerable<SyntaxToken> RecursiveTokens(SyntaxNode node)
    {
        foreach (var child in node.ChildNodesAndTokens())
        {
            if (child.AsNode() is { } childNode)
            {
                foreach (var token in RecursiveTokens(childNode)) yield return token;
            }
            else
            {
                yield return child.AsToken();
            }
        }
    }

    private static List<BinaryExpressionSyntax> RightSpine(ExpressionSyntax expression)
    {
        var spine = new List<BinaryExpressionSyntax>();
        while (expression is BinaryExpressionSyntax binary)
        {
            spine.Add(binary);
            expression = binary.Right;
        }
        return spine;
    }
}
