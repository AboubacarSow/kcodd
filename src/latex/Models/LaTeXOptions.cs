namespace LaTeXLayer.Models;

/// <summary>
/// Controls how a relational algebra tree is rendered as LaTeX.
/// </summary>
public class LaTeXOptions
{
    /// <summary>What to wrap the rendered tree in.</summary>
    public LaTeXOutputFormat Format { get; set; } = LaTeXOutputFormat.Expression;

    /// <summary>Operator symbols (σ, π, ⋈, …) and conditions (∧, ≥, …).</summary>
    public string OperatorStyle { get; set; } = "\\mathrm";

    /// <summary>Relation names and attribute names.</summary>
    public string IdentifierStyle { get; set; } = "\\mathit";

    /// <summary>String literals such as 'CS'.</summary>
    public string LiteralStyle { get; set; } = "\\texttt";

    /// <summary>Space inserted between attribute names inside a projection list.</summary>
    public string AttributeSeparator { get; set; } = ",\\;";

    /// <summary>Render a trailing period after the whole expression (see <see cref="LaTeXOutputFormat.Standalone"/>).</summary>
    public bool TrailingPeriod { get; set; }

    /// <summary>Render a relation reference with every attribute known for it.</summary>
    public bool ShowAttributes { get; set; } = true;

    public static LaTeXOptions Default => new();
}
