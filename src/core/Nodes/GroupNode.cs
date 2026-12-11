namespace Core.Nodes;

/// <summary>
/// A parenthesized sub-expression: <c>( R1 ∪ R2 )</c>.
/// The grammar allows it so an operator can take a whole expression as its argument.
/// </summary>
public class GroupNode : ExpressionNode
{
    public ExpressionNode Inner { get; }

    public GroupNode(ExpressionNode inner)
    {
        Inner = inner;
    }
}
