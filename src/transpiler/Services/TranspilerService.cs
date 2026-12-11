using Core.Nodes;
using LaTeXLayer;
using LexerLayer;
using ParserLayer;
using SQLGenerator;
using TransformerLayer;

namespace TranspilerLayer.Services;

public class TranspilerService : ITranspilerService
{
    private readonly LaTeXGenerator _latex = new();

    public string Transpile(string input)
    {
        var ast = Parse(input);
        return GenerateSql(ast);
    }

    /// <summary>
    /// Accepts either the grammar (σ [age &gt; 18] (Student)) or LaTeX
    /// (\mathrm{\sigma}_{\mathit{age} &gt; 18}\bigl(Student\bigr)) and returns the grammar form,
    /// which is what the engine reads.
    /// </summary>
    public string ToExpression(string input)
    {
        return ToExpression(input, out _);
    }

    /// <summary>Converts LaTeX to the grammar; returns the input unchanged when it is already in the grammar.</summary>
    public string ToExpression(string input, out bool wasLaTeX)
    {
        var text = (input ?? "").Trim();
        wasLaTeX = false;

        if (!LaTeXToRaConverter.LooksLikeLaTeX(text))
            return text;

        var converted = new LaTeXToRaConverter().Convert(text);
        wasLaTeX = true;
        return converted;
    }

    /// <summary>
    /// Full pipeline: parses the expression, normalizes it through the transformer,
    /// generates SQL and renders the LaTeX form. Parse and generation errors are
    /// returned in <see cref="TranspilationResult.Error"/> instead of being thrown.
    /// </summary>
    public TranspilationResult Run(string input)
    {
        var raw = (input ?? "").Trim();

        string ra;
        bool wasLaTeX = false;
        try
        {
            ra = ToExpression(raw, out wasLaTeX);
        }
        catch (Exception ex)
        {
            return new TranspilationResult
            {
                Ra = raw,
                Error = ex.Message,
                WasLaTeX = true,
                LaTeX = RenderRawInput(raw)
            };
        }

        ExpressionNode ast;
        try
        {
            ast = Parse(ra);
        }
        catch (Exception ex)
        {
            // No AST: the input is shown as plain text so the LaTeX still renders.
            return new TranspilationResult
            {
                Ra = ra,
                Error = ex.Message,
                WasLaTeX = wasLaTeX,
                LaTeX = RenderRawInput(ra)
            };
        }

        try
        {
            var transformed = Normalize(ast);
            return new TranspilationResult
            {
                Ra = ra,
                WasLaTeX = wasLaTeX,
                Ast = transformed,
                Sql = new global::SQLGenerator.SqlGenerator().GenerateSql(transformed),
                LaTeX = RenderLaTeX(transformed)
            };
        }
        catch (Exception ex)
        {
            return new TranspilationResult
            {
                Ra = ra,
                WasLaTeX = wasLaTeX,
                Ast = ast,
                Error = ex.Message,
                LaTeX = RenderLaTeX(ast)
            };
        }
    }

    /// <summary>Parses an expression into its AST.</summary>
    public ExpressionNode Parse(string input)
    {
        var lexer = new Lexer(input);
        var parser = new Parser(lexer);
        return parser.Parse();
    }

    /// <summary>Applies the transformer layer, then generates SQL.</summary>
    public static string GenerateSql(ExpressionNode ast)
    {
        return new global::SQLGenerator.SqlGenerator().GenerateSql(Normalize(ast));
    }

    /// <summary>Renders an already parsed AST as LaTeX.</summary>
    public string RenderLaTeX(ExpressionNode ast)
    {
        return _latex.GenerateLaTeX(Normalize(ast));
    }

    /// <summary>Renders an expression string as LaTeX, or null if it cannot be parsed.</summary>
    public string? RenderLaTeX(string input)
    {
        try
        {
            return RenderLaTeX(Parse(ToExpression(input)));
        }
        catch
        {
            return RenderRawInput(input);
        }
    }

    private static ExpressionNode Normalize(ExpressionNode ast)
    {
        return ast is SelectionNode selection
            ? Transformer.Transform(selection)
            : ast;
    }

    /// <summary>
    /// A best-effort rendering for input the parser rejected: the text is kept
    /// verbatim so the playground can still show what the user typed.
    /// </summary>
    private static string RenderRawInput(string input)
    {
        return $"\\text{{{LaTeXText.Escape(input)}}}";
    }
}
