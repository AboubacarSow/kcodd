using Core.Nodes;
using LaTeXLayer.Models;

namespace LaTeXLayer;

/// <summary>
/// Renders a relational algebra AST as LaTeX.
///
/// The AST is walked from the root down, so the outermost operator ends up
/// leftmost in the output — the usual reading order of a relational algebra
/// expression: <c>π[name](σ[age &gt; 18](Student))</c>.
/// </summary>
public class LaTeXGenerator
{
    private const string Divider = " \\; ";

    private readonly LaTeXOptions _options;

    public LaTeXGenerator() : this(LaTeXOptions.Default) { }

    public LaTeXGenerator(LaTeXOptions options)
    {
        _options = options ?? LaTeXOptions.Default;
    }

    /// <summary>Renders <paramref name="node"/> as LaTeX using the configured format.</summary>
    public string GenerateLaTeX(ExpressionNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        var expression = Render(node);
        return Wrap(expression);
    }

    /// <summary>Renders <paramref name="node"/> as a bare maths expression (no delimiters).</summary>
    public string GenerateExpression(ExpressionNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Render(node);
    }

    /// <summary>Renders the node plus a trailing period, as a textbook would end an example.</summary>
    public string GenerateDisplay(ExpressionNode node)
    {
        var expression = GenerateExpression(node);
        return _options.TrailingPeriod ? expression + "." : expression;
    }

    // ── Wrapping ───────────────────────────────────────────────────────────────

    private string Wrap(string expression)
    {
        return _options.Format switch
        {
            LaTeXOutputFormat.Display => $"\\[ {expression} \\]",
            LaTeXOutputFormat.Standalone => BuildStandalone(expression),
            _ => expression
        };
    }

    private string BuildStandalone(string expression)
    {
        var body = _options.TrailingPeriod ? expression + "." : expression;

        return string.Join('\n',
        [
            "\\documentclass[11pt]{article}",
            "\\usepackage[T1]{fontenc}",
            "\\usepackage{amsmath}",
            "\\usepackage{amssymb}",
            "\\begin{document}",
            "\\[",
            body,
            "\\]",
            "\\end{document}"
        ]);
    }

    // ── Nodes ──────────────────────────────────────────────────────────────────

    private string Render(ExpressionNode node)
    {
        return node switch
        {
            ProjectionNode projection => RenderProjection(projection),
            SelectionNode selection => RenderSelection(selection),
            RenameNode rename => RenderRename(rename),
            NaturalJoinNode naturalJoin => RenderBinary("\\bowtie", naturalJoin.Left, naturalJoin.Right),
            ThetaJoinNode thetaJoin => RenderThetaJoin(thetaJoin),
            JoinNode join => RenderBinary("\\bowtie", join.Left, join.Right),
            LeftOuterJoinNode left => RenderBinary("\\ltimes", left.Left, left.Right),
            RightOuterJoinNode right => RenderBinary("\\rtimes", right.Left, right.Right),
            FullOuterJoinNode full => RenderBinary("\\bowtie\\!\\bowtie", full.Left, full.Right),
            CartesienProductNode product => RenderBinary("\\times", product.Left, product.Right),
            DivisionNode division => RenderBinary("\\div", division.Left, division.Right),
            UnionNode union => RenderBinary("\\cup", union.Left, union.Right),
            IntersectionNode intersection => RenderBinary("\\cap", intersection.Left, intersection.Right),
            DifferenceNode difference => RenderBinary("\\setminus", difference.Left, difference.Right),
            RelationNode relation => RenderRelation(relation),
            GroupNode group => $"{Operator("\\bigl")}{Render(group.Inner)}{Operator("\\bigr")}",
            _ => throw new NotSupportedException($"LaTeX rendering does not support node type: {node.GetType().Name}")
        };
    }

    private string RenderProjection(ProjectionNode node)
    {
        var attributes = string.Join(_options.AttributeSeparator, node.Attributes.Select(RenderAttribute));
        var source = RenderChild(node.Source);

        return $"{Operator("\\pi")}_{{{attributes}}}\\bigl({source}\\bigr)";
    }

    private string RenderSelection(SelectionNode node)
    {
        var condition = RenderCondition(node.Condition);
        var source = RenderChild(node.Source);

        return $"{Operator("\\sigma")}_{{{condition}}}\\bigl({source}\\bigr)";
    }

    private string RenderRename(RenameNode node)
    {
        var alias = LaTeXText.Identifier(node.Alias, _options.IdentifierStyle);
        var source = RenderChild(node.Source);

        return $"{Operator("\\rho")}_{{{alias}}}\\bigl({source}\\bigr)";
    }

    private string RenderThetaJoin(ThetaJoinNode node)
    {
        var left = RenderChild(node.Left);
        var right = RenderChild(node.Right);
        var condition = RenderCondition(node.Condition);

        return $"{left}{Divider}{Operator("\\bowtie")}_{{{condition}}}{Divider}{right}";
    }

    private string RenderBinary(string symbol, ExpressionNode left, ExpressionNode right)
    {
        return $"{RenderChild(left)}{Divider}{Operator(symbol)}{Divider}{RenderChild(right)}";
    }

    private string RenderRelation(RelationNode node)
    {
        var name = LaTeXText.Identifier(node.Name, _options.IdentifierStyle);

        return name;
    }

    private string RenderAttribute(string attribute)
    {
        var (qualifier, name) = LaTeXText.SplitAttribute(attribute);

        if (qualifier is null)
            return LaTeXText.Identifier(name, _options.IdentifierStyle);

        return $"{LaTeXText.Identifier(qualifier, _options.IdentifierStyle)}." +
               $"{LaTeXText.Identifier(name, _options.IdentifierStyle)}";
    }

    // ── Conditions ─────────────────────────────────────────────────────────────

    private string RenderCondition(ConditionNode condition)
    {
        return condition switch
        {
            ComparisonNode comparison => RenderComparison(comparison),
            AndNode and => $"{RenderCondition(and.Left)} \\land {RenderCondition(and.Right)}",
            OrNode or => $"{RenderCondition(or.Left)} \\lor {RenderCondition(or.Right)}",
            NotNode not => $"\\lnot {RenderCondition(not.Inner)}",
            _ => throw new NotSupportedException($"LaTeX rendering does not support condition type: {condition.GetType().Name}")
        };
    }

    private string RenderComparison(ComparisonNode comparison)
    {
        var left = RenderOperand(comparison.Left, isRightOperand: false);
        var right = RenderOperand(comparison.Right, isRightOperand: true);
        var op = LaTeXText.Comparison(comparison.Operator);

        return $"{left} {op} {right}";
    }

    /// <summary>
    /// A comparison operand is either a qualified attribute (<c>Student.id</c>) or a literal.
    /// The parser stores both as plain strings, so a bare identifier is treated as an attribute
    /// and anything else — a number, or a quoted / spaced string — as a literal.
    /// </summary>
    private string RenderOperand(string operand, bool isRightOperand)
    {
        var value = operand.Trim();

        // The lexer strips the quotes from string literals, so the renderer restores them.
        // A bare word on the right of an equality is such a literal: σ [dept = 'CS'].
        if (isRightOperand && IsEqualityLiteral(value))
            return LaTeXText.Literal(value, _options.LiteralStyle);

        if (IsLiteral(value))
            return LaTeXText.Literal(value.Trim('\'', '"'), _options.LiteralStyle);

        return RenderAttribute(value);
    }

    private static bool IsEqualityLiteral(string value)
    {
        if (decimal.TryParse(value, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out _))
            return false;

        // A qualified name (Student.id) is a column, never a literal.
        return !value.Contains('.');
    }

    private static bool IsLiteral(string operand)
    {
        var value = operand.Trim();

        if (value.Length == 0)
            return true;

        if (value[0] is '\'' or '"')
            return true;

        return decimal.TryParse(value, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out _);
    }

    // ── Operator styling ───────────────────────────────────────────────────────

    private string Operator(string symbol) => LaTeXText.Operator(symbol, _options.OperatorStyle);

    private string RenderChild(ExpressionNode? node)
        => node is null ? "" : Render(node);
}
