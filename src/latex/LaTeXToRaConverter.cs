using System.Text;
using Core.Nodes;

namespace LaTeXLayer;

/// <summary>
/// Turns LaTeX back into a relational algebra expression.
///
/// Two layers work together:
/// <list type="bullet">
///   <item><see cref="LaTeXToRaConverter"/> rewrites LaTeX into the plain grammar
///         (σ [ … ] ( R ), π [ … ] ( R ), ⋈θ [ … ], ⟕ …) — the text that is sent to the engine.</item>
///   <item><see cref="LaTeXExpressionParser"/> reads that grammar directly, so the input can be
///         checked and rendered on every keystroke without waiting for the full transpiler.</item>
/// </list>
///
/// How the reader is built: every operator owns its own braces. <c>\mathrm{\sigma}</c> is read by
/// first stepping over the wrapper's opening (<c>\mathrm{</c>), then reading the command, then
/// stepping over the wrapper's closing brace when one is there. Nothing is inferred from the
/// stream, so <c>\mathit{Student}</c> (a name), <c>\mathrm{\sigma}_{ … }</c> (a selection) and
/// <c>\mathrm{\bowtie}_{ … }</c> (a theta join) cannot be confused with one another.
/// </summary>
public class LaTeXToRaConverter
{
    private string _source = "";
    private int _position;
    private int _wrapperDepth;

    /// <summary>Converts LaTeX into a relational algebra expression.</summary>
    public string Convert(string latex)
    {
        _source = Normalize(latex ?? "");
        _position = 0;
        _wrapperDepth = 0;

        if (_source.Length == 0)
            return "";

        var expression = ParseExpression();

        SkipSpaces();
        if (_position < _source.Length)
            throw new FormatException(
                $"Unexpected '{_source[_position..]}' at position {_position + 1}");

        return expression;
    }

    /// <summary>Parses the grammar directly and returns the AST (used for live preview).</summary>
    public static ExpressionNode ToAst(string expression) => new LaTeXExpressionParser(expression).Parse();

    /// <summary>True when the text is written in LaTeX rather than in the grammar.</summary>
    public static bool LooksLikeLaTeX(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        return text.Contains('\\')
            || text.Contains("_{")
            || text.Contains("^{");
    }

    // ── Expressions ───────────────────────────────────────────────────────────

    private string ParseExpression()
    {
        SkipSpaces();

        if (TryOpenStyleWrapper())
        {
            var styled = ParseExpression();
            _wrapperDepth--;
            ConsumeStyleBrace();
            return styled;
        }

        if (TryConsume("\\rho"))
        {
            SkipOperatorWrapperBrace();
            return ParseRename();
        }

        if (TryConsume("\\pi"))
        {
            SkipOperatorWrapperBrace();
            return ParseProjection();
        }

        if (TryConsume("\\sigma"))
        {
            SkipOperatorWrapperBrace();
            return ParseSelection();
        }

        return ParseBinary();
    }

    private string ParseBinary()
    {
        var left = ParseTerm();

        while (true)
        {
            SkipSpaces();
            if (_position >= _source.Length)
                break;

            var (symbol, isTheta) = ReadBinaryOperator();
            if (symbol is null)
                break;

            string? condition = null;
            if (isTheta)
            {
                SkipSpaces();
                SkipOperatorWrapperBrace();   // the brace of \mathrm{\bowtie}_{ … }
                Consume("_{", "Expected '_{' with the join condition");
                condition = ParseCondition();
                SkipSpaces();
                ConsumeCloseBrace("join condition");
                ConsumeStyleBrace();      // the wrapper of \mathrm{\bowtie}_{ … }
            }

            var right = ParseTerm();

            left = isTheta
                ? $"{left} ⋈θ [{condition}] {right}"
                : $"{left} {symbol} {right}";
        }

        return left;
    }

    private (string? Symbol, bool IsTheta) ReadBinaryOperator()
    {
        // A styled binary operator: \mathrm{\cup}, \mathrm{\bowtie}, \mathrm{\ltimes}.
        if (TryOpenStyleWrapper())
        {
            var (symbol, isTheta) = ReadBinaryOperator();

            // The brace of \mathrm{\cup} is closed here, before the right-hand term; a join
            // symbol keeps its brace until the subscript that follows it has been read.
            if (!isTheta)
                ConsumeStyleBrace();

            return (symbol, isTheta);
        }

        if (TryConsume("\\bowtie"))
        {
            // \bowtie\!\bowtie is the full outer join, \bowtie_{ … } the theta join.
            if (TryConsume("\\!"))
            {
                Consume("\\bowtie", "Expected the second half of the full outer join symbol");
                return ("⟗", false);
            }

            SkipSpaces();
            if (Peek("_{"))
                return ("⋈θ", true);

            // The brace of \mathrm{\bowtie} sits in front of the subscript: step over it so
            // the caller sees the same shape as the unstyled symbol.
            ConsumeStyleBrace();
            if (Peek("_{"))
                return ("⋈θ", true);

            return ("⋈", false);
        }

        if (TryConsume("\\ltimes")) return ("⟕", false);
        if (TryConsume("\\rtimes")) return ("⟖", false);
        if (TryConsume("\\times")) return ("×", false);
        if (TryConsume("\\div")) return ("÷", false);
        if (TryConsume("\\cup")) return ("∪", false);
        if (TryConsume("\\cap")) return ("∩", false);
        if (TryConsume("\\setminus")) return ("−", false);
        if (TryConsume("\\wedge") || TryConsume("\\land") || TryConsume("\\and")) return ("∧", false);
        if (TryConsume("\\vee") || TryConsume("\\lor") || TryConsume("\\or")) return ("∨", false);

        return (null, false);
    }

    private string ParseTerm()
    {
        SkipSpaces();

        if (TryOpenStyleWrapper())
        {
            var styled = ParseExpression();
            _wrapperDepth--;
            ConsumeStyleBrace();
            return styled;
        }

        if (TryConsume("\\rho"))
        {
            ConsumeStyleBrace();
            return ParseRename();
        }

        if (TryConsume("\\pi"))
        {
            ConsumeStyleBrace();
            return ParseProjection();
        }

        if (TryConsume("\\sigma"))
        {
            ConsumeStyleBrace();
            return ParseSelection();
        }

        var atom = ParseAtom();
        return atom;
    }

    private string ParseProjection()
    {
        SkipSpaces();
        Consume("_{", "Expected '_{' with the projected attributes after \\pi");

        var attributes = ParseAttributeList();
        SkipSpaces();
        ConsumeCloseBrace("projected attributes");
        ConsumeStyleBrace();          // the wrapper of \mathrm{\pi}_{ … }

        var source = ParseArgument();
        return $"π [{attributes}] ({source})";
    }

    private string ParseSelection()
    {
        SkipSpaces();
        Consume("_{", "Expected '_{' with the condition after \\sigma");

        var condition = ParseCondition();
        SkipSpaces();
        ConsumeCloseBrace("condition");
        ConsumeStyleBrace();          // the wrapper of \mathrm{\sigma}_{ … }

        var source = ParseArgument();
        return $"σ [{condition}] ({source})";
    }

    private string ParseRename()
    {
        SkipSpaces();
        Consume("_{", "Expected '_{' with the new name after \\rho");

        var alias = ReadName();
        SkipSpaces();
        ConsumeCloseBrace("new name");
        ConsumeStyleBrace();          // the wrapper of \mathrm{\rho}_{ … }

        var source = ParseArgument();
        return $"ρ {alias} ({source})";
    }

    /// <summary>Reads the argument of a unary operator: <c>\bigl( … \bigr)</c> or a bare relation.</summary>
    private string ParseArgument()
    {
        SkipSpaces();

        if (Peek("\\bigl") || Peek("\\left") || Peek("("))
            return ParseGroup();

        // Without parentheses the argument is a single relation (the grammar's rule).
        return ParseAtom();
    }

    /// <summary>
    /// Reads <c>( … )</c>, with <c>\bigl</c>/<c>\left</c> in front and <c>\bigr</c>/<c>\right</c>
    /// behind when they are written.
    /// </summary>
    private string ParseGroup()
    {
        SkipSpaces();
        // \bigl, \left and \big are markers: the parenthesis is what matters.
        TryConsume("\\bigl");
        TryConsume("\\left");
        TryConsume("\\big");
        SkipSpaces();
        Consume("(", "Expected '('");

        var inner = ParseExpression();

        SkipSpaces();
        TryConsume("\\bigr");
        TryConsume("\\right");
        TryConsume("\\Bigr");
        SkipSpaces();
        Consume(")", "Expected ')' to close the group");
        return inner;
    }

    private string ParseAtom()
    {
        SkipSpaces();

        if (Peek("\\bigl") || Peek("\\left") || Peek("("))
            return ParseGroup();

        return ReadName();
    }

    private string ParseAttributeList()
    {
        var names = new List<string>();

        while (true)
        {
            SkipSpaces();
            if (_position >= _source.Length || Peek("}"))
                break;

            names.Add(ReadName());

            SkipSpaces();
            if (TryConsume(",")) continue;
            if (TryConsume("\\;")) continue;
            if (TryConsume("\\,")) continue;
            if (TryConsume("\\quad")) continue;
            if (TryConsume("~")) continue;
            break;
        }

        return string.Join(", ", names);
    }

    /// <summary>
    /// Reads a condition up to the brace that closes it, keeping the position on that brace.
    /// </summary>
    private string ParseCondition()
    {
        var builder = new StringBuilder();
        var depth = 0;

        while (true)
        {
            SkipSpaces();
            if (_position >= _source.Length)
                break;

            if (depth == 0 && _source[_position] == '}')
                break;

            if (TryConsume("\\land") || TryConsume("\\wedge") || TryConsume("\\and"))
            {
                builder.Append(" ∧ ");
                continue;
            }

            if (TryConsume("\\lor") || TryConsume("\\vee") || TryConsume("\\or"))
            {
                builder.Append(" ∨ ");
                continue;
            }

            if (TryConsume("\\lnot") || TryConsume("\\neg"))
            {
                builder.Append('¬');
                continue;
            }

            if (TryConsume("\\geq")) { builder.Append(" >= "); continue; }
            if (TryConsume("\\leq")) { builder.Append(" <= "); continue; }
            if (TryConsume("\\neq")) { builder.Append(" <> "); continue; }
            if (TryConsume("\\gt")) { builder.Append(" > "); continue; }
            if (TryConsume("\\lt")) { builder.Append(" < "); continue; }

            if (Peek("\\mathit") || Peek("\\mathrm") || Peek("\\text"))
            {
                // \mathit{Enrolled}.\mathit{student\_id}: keep the qualifier together.
                builder.Append(ReadName());

                while (TryConsume("."))
                {
                    SkipSpaces();

                    if (Peek("\\mathit") || Peek("\\mathrm") || Peek("\\text"))
                        builder.Append('.').Append(ReadName());
                    else
                        builder.Append('.').Append(ReadName());
                }

                continue;
            }

            if (Peek("\\texttt"))
            {
                // A string literal: the quotes are re-added so the grammar reads it as a string.
                _position += "\\texttt".Length;
                builder.Append('\'').Append(ReadBraced().Trim('\'', '"')).Append('\'');
                continue;
            }

            if (TryConsume("\\bigl") || TryConsume("\\left") || TryConsume("\\big"))
            {
                builder.Append('(');
                depth++;
                continue;
            }

            if (TryConsume("\\bigr") || TryConsume("\\right") || TryConsume("\\Bigr"))
            {
                builder.Append(')');
                depth = Math.Max(0, depth - 1);
                continue;
            }

            var c = _source[_position];

            if (c == '(') { depth++; builder.Append(c); _position++; continue; }
            if (c == ')') { depth = Math.Max(0, depth - 1); builder.Append(c); _position++; continue; }

            if (c == '=') { builder.Append(" = "); _position++; continue; }
            if (c == ',') { builder.Append(", "); _position++; continue; }
            if (c == '<' || c == '>')
            {
                _position++;
                builder.Append(c == '<' ? " < " : " > ");
                continue;
            }

            if (char.IsWhiteSpace(c) || c == '~') { _position++; continue; }

            // A number or a bare word: read it as one token.
            var start = _position;
            while (_position < _source.Length &&
                   !char.IsWhiteSpace(_source[_position]) &&
                   _source[_position] is not ('=' or '<' or '>' or '(' or ')' or '}' or '\\' or ',' or '~'))
                _position++;

            builder.Append(_source[start.._position]).Append(' ');
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // ── Names ─────────────────────────────────────────────────────────────────

    private string ReadName()
    {
        SkipSpaces();

        // A styled name (\mathit{Student}): the command is stepped over, then its brace is read.
        // \texttt comes first so that \text is not matched inside it.
        foreach (var command in new[] { "\\mathit", "\\mathrm", "\\texttt", "\\text" })
        {
            if (!Peek(command))
                continue;

            _position += command.Length;
            return ReadBraced();
        }

        var start = _position;
        while (_position < _source.Length &&
               (char.IsLetterOrDigit(_source[_position]) || _source[_position] is '_' or '.' or '\\'))
        {
            // A LaTeX escape inside a name (student\_id) is kept as a plain underscore.
            if (_source[_position] == '\\' && _position + 1 < _source.Length &&
                _source[_position + 1] is '_' or '&' or '%' or '#' or '$' or '{' or '}')
            {
                _position++;
                continue;
            }
            _position++;
        }

        if (_position == start)
            throw new FormatException($"Expected a name at position {_position + 1}");

        return _source[start.._position].Replace("\\_", "_");
    }

    private string ReadBraced()
    {
        SkipSpaces();
        Consume("{", "Expected '{'");

        var start = _position;
        var depth = 1;

        while (_position < _source.Length && depth > 0)
        {
            if (_source[_position] == '\\' && _position + 1 < _source.Length &&
                _source[_position + 1] is '{' or '}')
            {
                _position += 2;
                continue;
            }

            if (_source[_position] == '{') depth++;
            else if (_source[_position] == '}') depth--;

            if (depth == 0) break;
            _position++;
        }

        if (depth != 0)
            throw new FormatException("Unbalanced '{' in the LaTeX input");

        var value = _source[start.._position];
        _position++;    // closing brace

        return value.Replace("\\_", "_").Replace("\\textbackslash{}", "\\");
    }

    // ── Styling wrappers ──────────────────────────────────────────────────────

    /// <summary>
    /// Steps over the opening of a styling wrapper (<c>\mathrm{</c>, <c>\mathit{</c>,
    /// <c>\text{</c>) when a command follows it, which means it styles an operator rather than
    /// naming a relation: <c>\mathrm{\sigma}</c> is read as <c>\sigma</c>. Returns false, and
    /// moves nothing, when no such wrapper is here.
    /// </summary>
    private bool TryOpenStyleWrapper()
    {
        SkipSpaces();

        foreach (var wrapper in new[] { "\\mathrm{", "\\mathit{", "\\text{" })
        {
            if (!Peek(wrapper))
                continue;

            var probe = _position + wrapper.Length;
            while (probe < _source.Length && char.IsWhiteSpace(_source[probe]))
                probe++;

            // It wraps a name (\mathit{Student}): that is not an operator's wrapper.
            if (probe >= _source.Length || _source[probe] != '\\')
                return false;

            _position = probe;
            _wrapperDepth++;
            return true;
        }

        return false;
    }

    private static readonly string[] BinaryCommands =
    [
        "\\bowtie", "\\ltimes", "\\rtimes", "\\times", "\\div",
        "\\cup", "\\cap", "\\setminus", "\\wedge", "\\land", "\\and",
        "\\vee", "\\lor", "\\or",
    ];

    /// <summary>True when <paramref name="token"/> starts at <paramref name="index"/>.</summary>
    private bool PeekAt(int index, string token)
    {
        var saved = _position;
        _position = index;
        var found = Peek(token);
        _position = saved;
        return found;
    }

    /// <summary>True when a binary operator command starts at <paramref name="index"/>.</summary>
    private bool StartsBinaryOperator(int index)
    {
        var saved = _position;
        _position = index;

        var found = false;
        foreach (var command in BinaryCommands)
        {
            if (!Peek(command))
                continue;

            found = true;
            break;
        }

        _position = saved;
        return found;
    }

    /// <summary>
    /// The brace of a styled operator sits between its command and its subscript
    /// (<c>\mathrm{\sigma}_{ … }</c>): steps over it when it is here.
    /// </summary>
    private void SkipOperatorWrapperBrace()
    {
        SkipSpaces();
        if (_position >= _source.Length || _source[_position] != '}')
            return;

        _position++;
        SkipSpaces();
    }

    /// <summary>
    /// Closes the subscript of an operator. Inside a styling wrapper the brace also closes the
    /// wrapper, so the caller steps over it; here it is consumed and the wrapper is marked shut.
    /// </summary>
    private void ConsumeCloseBrace(string what)
    {
        SkipSpaces();
        if (_position >= _source.Length || _source[_position] != '}')
            throw new FormatException($"Expected '}}' to close the {what} (at position {_position + 1})");

        _position++;
        SkipSpaces();

        // The brace just read was the wrapper's own: nothing is left for the caller to close.
        if (_wrapperDepth > 0)
            _wrapperDepth--;
    }

    /// <summary>Steps over the "}" that closes a styling wrapper, when one is here.</summary>
    private void ConsumeStyleBrace()
    {
        // Inside a wrapper every brace belongs to it: only the caller that opened a wrapper
        // may step over its closing brace.
        if (_wrapperDepth > 0)
            return;

        SkipSpaces();
        if (_position >= _source.Length || _source[_position] != '}')
            return;

        _position++;
        SkipSpaces();
    }

    // ── Lexical helpers ────────────────────────────────────────────────────────

    private void SkipSpaces()
    {
        while (_position < _source.Length && char.IsWhiteSpace(_source[_position]))
            _position++;
    }

    private bool Peek(string token)
    {
        // \; and \, become spaces during normalization, so spacing inside an operator
        // (\mathrm{ \sigma }) must not stop the match.
        var i = _position;
        var j = 0;

        while (j < token.Length)
        {
            if (i >= _source.Length)
                return false;

            if (char.IsWhiteSpace(_source[i]) && !char.IsWhiteSpace(token[j]))
            {
                i++;
                continue;
            }

            if (_source[i] != token[j])
                return false;

            i++;
            j++;
        }

        return true;
    }

    private bool TryConsume(string token)
    {
        if (!Peek(token))
            return false;

        _position += token.Length;
        return true;
    }

    private void Consume(string token, string message)
    {
        SkipSpaces();
        if (TryConsume(token))
            return;

        // A mismatch of one token is not worth the noise of a message: report what is here.
        throw new FormatException($"{message} (at position {_position + 1})");
    }

    /// <summary>Removes comments and display delimiters that LaTeX users often paste in.</summary>
    private static string Normalize(string latex)
    {
        var text = (latex ?? "").Replace("\r", " ").Replace("\n", " ");

        foreach (var (open, close) in new[]
                 {
                     ("\\[", "\\]"), ("\\(", "\\)"), ("$$", "$$"), ("$", "$")
                 })
        {
            text = text.Replace(open, " ").Replace(close, " ");
        }

        text = text.Replace("\\displaystyle", " ")
                   .Replace("\\begin{equation*}", " ")
                   .Replace("\\end{equation*}", " ")
                   .Replace("\\begin{equation}", " ")
                   .Replace("\\end{equation}", " ");

        // Text-mode spacing carries no meaning for the expression. \! is kept: it is the
        // separator inside \bowtie\!\bowtie (full outer join).
        foreach (var command in new[] { "\\,", "\\;", "\\:", "\\quad", "\\qquad" })
            text = text.Replace(command, " ");

        return text.Trim();
    }
}
