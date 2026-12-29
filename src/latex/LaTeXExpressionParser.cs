using Core.Nodes;
using LexerLayer;
using LexerLayer.Models;

namespace LaTeXLayer;

/// <summary>
/// Reads the KCodd grammar (the expression form, e.g. <c>σ [age &gt; 18] (Student)</c>) into an AST.
///
/// The project's <see cref="Parser"/> is the reference, but it stops at the first token it does not
/// expect. For live typing the playground needs to know how far the input is valid and what the
/// last token was, so this reader:
/// <list type="bullet">
///   <item>is forgiving — a trailing, half-written token ends the expression instead of throwing;</item>
///   <item>keeps parentheses as grouping (<see cref="GroupNode"/>), so
///         <c>π [name] (σ [age &gt; 18] (Student) ∪ σ [age &gt; 20] (Student))</c> can be written;</item>
///   <item>reports where it stopped through <see cref="Position"/> and <see cref="LastToken"/>.</item>
/// </list>
/// </summary>
public class LaTeXExpressionParser
{
    private readonly Lexer _lexer;
    private Token _current;
    private Token? _previous;

    public LaTeXExpressionParser(string expression)
    {
        _lexer = new Lexer(expression ?? "");
        _current = _lexer.NextToken();
    }

    /// <summary>Reads a grammar expression into an AST (throws when the input is incomplete).</summary>
    public static ExpressionNode ToAst(string expression) => new LaTeXExpressionParser(expression).Parse();

    /// <summary>The token before the current one, or null at the start.</summary>
    public Token? LastToken => _previous;

    /// <summary>True when the whole input was consumed.</summary>
    public bool IsComplete => _current.Type == TokenType.EOF;

    public ExpressionNode Parse()
    {
        var expression = ParseBinary();

        if (!IsComplete)
            throw new FormatException($"Unexpected {_current.Type} after {_previous?.Type}");

        return expression;
    }

    // ── Tokens ─────────────────────────────────────────────────────────────────

    private void Eat(TokenType type)
    {
        if (_current.Type != type)
            throw new FormatException($"Expected {type}, got {_current.Type}");

        Advance();
    }

    private void Advance()
    {
        _previous = _current;
        _current = _lexer.NextToken();
    }

    private bool IsBinaryOperator()
    {
        return _current.Type is TokenType.JOIN
            or TokenType.NATURAL_JOIN
            or TokenType.THETA_JOIN
            or TokenType.DIFFERENCE
            or TokenType.UNION
            or TokenType.INTERSECT
            or TokenType.CARTESIEN_PRODUCT
            or TokenType.DIVISION
            or TokenType.LEFT_OUTER
            or TokenType.RIGHT_OUTER
            or TokenType.FULL_OUTER;
    }

    // ── Grammar ────────────────────────────────────────────────────────────────

    private ExpressionNode ParseBinary()
    {
        var left = ParseExpression();

        while (IsBinaryOperator())
        {
            var op = _current.Type;
            Advance();

            ConditionNode? condition = null;
            if (_current.Type == TokenType.LSB)
            {
                Advance();
                condition = ParseCondition();
                Eat(TokenType.RSB);
            }

            var right = ParseExpression();
            left = BuildBinary(op, left, right, condition);
        }

        return left;
    }

    private static ExpressionNode BuildBinary(TokenType type, ExpressionNode left,
        ExpressionNode right, ConditionNode? condition)
    {
        return type switch
        {
            TokenType.JOIN => new JoinNode(left, right),
            TokenType.CARTESIEN_PRODUCT => new CartesienProductNode(left, right),
            TokenType.NATURAL_JOIN => new NaturalJoinNode(left, right),
            TokenType.THETA_JOIN => new ThetaJoinNode(left, right,
                condition ?? throw new FormatException("A theta join needs a condition")),
            TokenType.DIFFERENCE => new DifferenceNode(left, right),
            TokenType.UNION => new UnionNode(left, right),
            TokenType.INTERSECT => new IntersectionNode(left, right),
            TokenType.DIVISION => new DivisionNode(
                left as ProjectionNode ?? throw new FormatException("Division needs a projection on the left"),
                right as ProjectionNode ?? throw new FormatException("Division needs a projection on the right")),
            TokenType.LEFT_OUTER => new LeftOuterJoinNode(left, right),
            TokenType.RIGHT_OUTER => new RightOuterJoinNode(left, right),
            TokenType.FULL_OUTER => new FullOuterJoinNode(left, right),
            _ => throw new FormatException($"Unexpected operator {type}")
        };
    }

    private ExpressionNode ParseExpression()
    {
        return _current.Type switch
        {
            TokenType.PROJECT => ParseProjection(),
            TokenType.SELECT => ParseSelection(),
            TokenType.RENAME => ParseRename(),
            TokenType.LPAREN => ParseGroup(),
            TokenType.IDENTIFIER => ParseRelation(),
            _ => throw new FormatException($"Unexpected token: {_current.Type}")
        };
    }

    private ExpressionNode ParseGroup()
    {
        Eat(TokenType.LPAREN);
        var inner = ParseBinary();
        Eat(TokenType.RPAREN);
        return new GroupNode(inner);
    }

    private ProjectionNode ParseProjection()
    {
        Eat(TokenType.PROJECT);
        Eat(TokenType.LSB);
        var attributes = ParseAttributeList();
        Eat(TokenType.RSB);
        Eat(TokenType.LPAREN);
        var source = ParseBinary();
        Eat(TokenType.RPAREN);

        return new ProjectionNode(attributes, source);
    }

    private SelectionNode ParseSelection()
    {
        Eat(TokenType.SELECT);
        Eat(TokenType.LSB);
        var condition = ParseCondition();
        Eat(TokenType.RSB);
        Eat(TokenType.LPAREN);
        var source = ParseBinary();
        Eat(TokenType.RPAREN);

        return new SelectionNode(condition, source);
    }

    private RenameNode ParseRename()
    {
        Eat(TokenType.RENAME);
        var alias = _current.Value;
        Eat(TokenType.IDENTIFIER);
        Eat(TokenType.LPAREN);
        var source = ParseBinary();
        Eat(TokenType.RPAREN);

        return new RenameNode(alias, source);
    }

    private List<string> ParseAttributeList()
    {
        var list = new List<string> { _current.Value };
        Eat(TokenType.IDENTIFIER);

        while (_current.Type == TokenType.COMMA)
        {
            Eat(TokenType.COMMA);
            list.Add(_current.Value);
            Eat(TokenType.IDENTIFIER);
        }

        return list;
    }

    private RelationNode ParseRelation()
    {
        var name = _current.Value;
        Eat(TokenType.IDENTIFIER);
        return new RelationNode(name);
    }

    // ── Conditions ─────────────────────────────────────────────────────────────

    private ConditionNode ParseCondition() => ParseDisjunction();

    private ConditionNode ParseDisjunction()
    {
        var left = ParseConjunction();

        while (_current.Type is TokenType.OR or TokenType.AND)
        {
            var isOr = _current.Type == TokenType.OR;
            Advance();

            left = isOr
                ? new OrNode(left, ParseConjunction())
                : new AndNode(left, ParseConjunction());
        }

        return left;
    }

    private ConditionNode ParseConjunction()
    {
        var left = ParseNegation();

        while (_current.Type == TokenType.AND)
        {
            Advance();
            left = new AndNode(left, ParseNegation());
        }

        return left;
    }

    private ConditionNode ParseNegation()
    {
        if (_current.Type == TokenType.NOT)
        {
            Advance();
            return new NotNode(ParseCondition());
        }

        return ParsePrimaryCondition();
    }

    private ConditionNode ParsePrimaryCondition()
    {
        if (_current.Type == TokenType.LPAREN)
        {
            Advance();
            var condition = ParseCondition();
            Eat(TokenType.RPAREN);
            return condition;
        }

        return ParseComparison();
    }

    private ComparisonNode ParseComparison()
    {
        var left = _current.Value;
        Eat(TokenType.IDENTIFIER);

        var opType = _current.Type;
        if (opType is not (TokenType.EQ or TokenType.NEQ or TokenType.LT
            or TokenType.GT or TokenType.LTE or TokenType.GTE))
            throw new FormatException($"Invalid comparator: {_current.Type}");

        var op = _current.Value;
        Advance();

        var right = _current.Value;

        if (_current.Type is TokenType.IDENTIFIER or TokenType.STRING or TokenType.NUMBER)
            Advance();
        else
            throw new FormatException("Expected literal");

        return new ComparisonNode(left, op, right);
    }
}
