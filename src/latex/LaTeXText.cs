using System.Text;

namespace LaTeXLayer;

/// <summary>
/// Small, allocation-friendly LaTeX helpers used by the renderer.
/// </summary>
public static class LaTeXText
{
    private static readonly HashSet<string> ReservedWords = new(StringComparer.Ordinal)
    {
        "alpha", "beta", "gamma", "delta", "epsilon", "zeta", "eta", "theta",
        "iota", "kappa", "lambda", "mu", "nu", "xi", "pi", "rho", "sigma",
        "tau", "upsilon", "phi", "chi", "psi", "omega",
        "Gamma", "Delta", "Theta", "Lambda", "Xi", "Pi", "Sigma", "Upsilon",
        "Phi", "Psi", "Omega",
        "sum", "prod", "int", "in", "to", "infty", "partial", "nabla",
        "forall", "exists", "emptyset", "times", "div", "cup", "cap",
        "setminus", "leq", "geq", "neq", "land", "lor", "lnot", "bigl", "bigr", "bowtie", "ltimes", "rtimes",
        "left", "right", "begin", "end", "text", "mathrm", "mathit", "texttt"
    };

    /// <summary>
    /// Escapes characters LaTeX treats specially. Everything that is not escaped
    /// is emitted unchanged, so multi-byte operator symbols pass through untouched.
    /// </summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        var builder = new StringBuilder(value.Length + 8);

        foreach (var c in value)
        {
            switch (c)
            {
                case '\\': builder.Append("\\textbackslash{}"); break;
                case '{': builder.Append("\\{"); break;
                case '}': builder.Append("\\}"); break;
                case '_': builder.Append("\\_"); break;
                case '&': builder.Append("\\&"); break;
                case '%': builder.Append("\\%"); break;
                case '$': builder.Append("\\$"); break;
                case '#': builder.Append("\\#"); break;
                case '^': builder.Append("\\textasciicircum{}"); break;
                case '~': builder.Append("\\textasciitilde{}"); break;
                default: builder.Append(c); break;
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Wraps an identifier in the requested style: <c>\mathit{Student}</c>.
    /// </summary>
    public static string Identifier(string? value, string style)
    {
        var escaped = Escape(value);
        return string.IsNullOrWhiteSpace(style) ? escaped : $"{style}{{{escaped}}}";
    }

    /// <summary>
    /// Wraps a string literal in the requested style: <c>\texttt{'CS'}</c>.
    /// </summary>
    public static string Literal(string? value, string style)
    {
        var escaped = $"'{Escape(value)}'";
        return string.IsNullOrWhiteSpace(style) ? escaped : $"{style}{{{escaped}}}";
    }

    /// <summary>
    /// Wraps an operator symbol in the requested style: <c>\mathrm{π}</c>.
    /// </summary>
    public static string Operator(string symbol, string style)
        => string.IsNullOrWhiteSpace(style) ? symbol : $"{style}{{{symbol}}}";

    /// <summary>
    /// Best-effort mapping of an SQL comparison operator to its LaTeX form.
    /// Unknown operators are escaped as they are.
    /// </summary>
    public static string Comparison(string op)
    {
        return op switch
        {
            "=" => "=",
            "==" => "=",
            "≠" or "!=" or "<>" => "\\neq",
            "<" => "<",
            ">" => ">",
            "<=" or "≤" => "\\leq",
            ">=" or "≥" => "\\geq",
            _ => Escape(op)
        };
    }

    /// <summary>
    /// A single letter or symbol is kept as maths; a longer word becomes upright
    /// text so the letters are not multiplied together by TeX.
    /// </summary>
    public static string MathOrText(string? value, string style)
    {
        var escaped = Escape(value);
        if (escaped.Length <= 1)
            return escaped;
        return Identifier(escaped, style);
    }

    /// <summary>
    /// Splits an attribute into qualifier and name: <c>Student.id</c> → ("Student", "id").
    /// </summary>
    public static (string? Qualifier, string Name) SplitAttribute(string attribute)
    {
        if (string.IsNullOrWhiteSpace(attribute))
            return (null, "");

        var dot = attribute.LastIndexOf('.');
        if (dot <= 0 || dot == attribute.Length - 1)
            return (null, attribute.Trim());

        return (attribute[..dot], attribute[(dot + 1)..]);
    }

    public static bool IsReservedWord(string word) => ReservedWords.Contains(word);
}
