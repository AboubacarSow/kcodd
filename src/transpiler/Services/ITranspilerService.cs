using Core.Nodes;
using LaTeXLayer;

namespace TranspilerLayer.Services;

public interface ITranspilerService
{
    string Transpile(string input);
}

/// <summary>
/// The transpiler result: the generated SQL, or — when parsing fails — an error,
/// plus the LaTeX rendering of the relational algebra expression.
/// </summary>
public class TranspilationResult
{
    public string Ra { get; init; } = "";
    public string? Sql { get; init; }
    public string? LaTeX { get; init; }
    public string? Error { get; init; }
    public bool IsError => Error is not null;

    /// <summary>True when the input was written in LaTeX and converted to the grammar first.</summary>
    public bool WasLaTeX { get; init; }

    /// <summary>Lexer → parser → AST → transformer → SQL generation.</summary>
    public ExpressionNode? Ast { get; init; }
}
