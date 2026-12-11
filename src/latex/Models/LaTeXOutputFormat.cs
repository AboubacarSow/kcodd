namespace LaTeXLayer.Models;

/// <summary>
/// What the renderer wraps the expression in.
/// </summary>
public enum LaTeXOutputFormat
{
    /// <summary>Only the maths expression — the shape KaTeX / MathJax want.</summary>
    Expression,

    /// <summary>Display maths delimiters: <c>\[ … \]</c>.</summary>
    Display,

    /// <summary>A complete document that can be compiled with pdflatex / xelatex.</summary>
    Standalone
}
