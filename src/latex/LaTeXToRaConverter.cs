using Core.Nodes;
using LaTeXLayer.Models;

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
/// The two accept the same source symbols, so an expression written by hand in the playground and
/// one produced from LaTeX behave identically.
/// </summary>
public class LaTeXToRaConverter
{
    private string _source = "";
    private int _position;
    private int _styleDepth;

    private bool _pendingStyle;
    private bool _operatorWasStyled;
    private bool _readCommand;

    /// <summary>Converts LaTeX into a relational algebra expression.</summary>
    public string Convert(string latex)
    {
        _source = Normalize(latex ?? "");
        _position = 0;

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

    // ── LaTeX → grammar ────────────────────────────────────────────────────────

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

    /// <summary>
    /// Steps over a styling wrapper in front of an operator: <c>\mathrm{\sigma}</c> is written
    /// as the operator <c>\sigma</c>. The position is only moved when a command follows the brace.
    /// </summary>
    private void SkipStyleWrapper()
    {
        SkipSpaces();

        // A wrapper opened for the previous operator was closed by CloseStyleWrapper, but the
        // command itself was read in place of the wrapper: "sigma}" is still in the stream.
        if (_pendingStyle)
            SkipReadCommand();

        if (_readCommand)
            CloseStyleWrapper();

        // Nothing left to unwrap: the expression ends here.
        if (_position >= _source.Length)
            return;

        // A styled operator (\mathrm{\sigma}) is read as "sigma": step to its command and let
        // the caller consume it; the wrapper's brace is stepped over afterwards.
        foreach (var wrapper in new[] { "\\mathrm{", "\\mathit{", "\\text{" })
        {
            if (!Peek(wrapper))
                continue;

            var probe = _position + wrapper.Length;
            while (probe < _source.Length && char.IsWhiteSpace(_source[probe]))
                probe++;

            // Otherwise it wraps a name (\mathit{Student}): leave it for ReadName.
            if (probe < _source.Length && _source[probe] == '\\')
            {
                _position = probe;
                _pendingStyle = true;
                _operatorWasStyled = true;
            }

            return;
        }

        // A leading operator is consumed by the caller, so styling is never a prerequisite.
        if (Peek("\\"))
            return;

        // Parentheses are the argument of the operator in front of them.
        if (Peek("("))
            return;

        // A closing brace ends the subscript of the operator in front of it: σ_{ … }.
        if (Peek("}"))
        {
            _position++;
            SkipSpaces();
            return;
        }

        throw new FormatException($"Expected an operator at position {_position + 1}");
    }

    /// <summary>
    /// The command a styled operator left behind: <c>\sigma</c> was read as "sigma" and its
    /// wrapper's closing brace follows. Steps over "sigma}" when that is what sits here.
    /// </summary>
    private void SkipReadCommand()
    {
        var i = _position;
        while (i < _source.Length && char.IsLetter(_source[i]))
            i++;

        if (i == _position || i >= _source.Length || _source[i] != '}')
        {
            // No brace behind the command: it was read from the wrapper itself, so the
            // wrapper is closed like any other styled operator.
            SkipSpaces();
            _pendingStyle = false;
            return;
        }

        // Step over "sigma}" and its subscript: what follows is the operator's argument.
        _position = i + 1;
        SkipSpaces();
        if (Peek("_{"))
        {
            _position += 2;
            SkipBalanced();
            SkipSpaces();
        }

        _pendingStyle = false;
        _readCommand = false;
    }

    /// <summary>
    /// Steps over a brace group whose opening brace was just consumed, keeping nested braces
    /// balanced. Leaves the position at the closing brace.
    /// </summary>
    private void SkipBalanced()
    {
        var depth = 1;
        while (_position < _source.Length && depth > 0)
        {
            var c = _source[_position];
            if (c == '{') depth++;
            else if (c == '}') depth--;
            if (depth == 0)
                return;
            _position++;
        }
    }

    /// <summary>
    /// Closes the brace of a styling wrapper that was opened before an operator's subscript:
    /// <c>\mathrm{\sigma}_{ … }</c>. Does nothing when the operator was written without one.
    /// </summary>
    private void CloseStyleWrapper()
    {
        if (_styleDepth == 0)
        {
            // A wrapper read in place (\mathrm{\sigma}) is closed here as well.
            if (!_readCommand)
                return;

            SkipSpaces();
            if (!Peek("}"))
                return;      // its subscript is still to come: closed on the next call

            _position++;     // the brace itself
            _readCommand = false;
            SkipSpaces();
            return;
        }

        _styleDepth--;
        _pendingStyle = false;
        _readCommand = false;
        SkipSpaces();
        Consume("}", "Expected '}' to close the styled operator");
    }

    private string ParseExpression()
    {
        SkipStyleWrapper();

        // A styled operator (\mathrm{\sigma}) is read as "sigma", so the wrapper's closing
        // brace is stepped over once the operator itself has been consumed.
        if (Peek("\\rho"))
        {
            _position += 4;
            ConsumeStyleBrace();
            return ParseRename();
        }

        if (Peek("\\pi"))
        {
            _position += 3;
            ConsumeStyleBrace();
            return ParseProjection();
        }

        if (Peek("\\sigma"))
        {
            _position += 6;
            ConsumeStyleBrace();
            return ParseSelection();
        }

        return ParseBinary();
    }

    /// <summary>
    /// Steps over the "}" that closes the wrapper of a styled operator, when one is here.
    /// </summary>
    private void ConsumeStyleBrace()
    {
        SkipSpaces();
        if (!Peek("}"))
            return;

        _position++;
        SkipSpaces();
    }

    private string ParseProjection()
    {
        SkipSpaces();
        Consume("_{", "Expected '_{' with the projected attributes after \\pi");

        var attributes = ParseAttributeList();
        SkipSpaces();

        // Also closes the wrapper of \mathrm{\pi}_{ … }.
        if (Peek("}"))
        {
            _position++;
            SkipSpaces();
        }

        var source = ParseArgument();
        ConsumeStyleBrace();      // closes the wrapper of \mathrm{\pi} … when it was not closed above
        return $"π [{attributes}] ({source})";
    }

    private string ParseSelection()
    {
        SkipSpaces();
        Consume("_{", "Expected '_{' with the condition after \\sigma");

        var condition = ParseCondition(conditionDepth: 0);
        SkipSpaces();

        // The brace that ends the subscript is also the one that closes a styling wrapper
        // (\mathrm{\sigma}_{ … }), so nothing else is left to close.
        if (Peek("}"))
        {
            _position++;
            SkipSpaces();
        }

        var source = ParseArgument();
        return $"σ [{condition}] ({source})";
    }

    private string ParseRename()
    {
        SkipSpaces();
        Consume("_{", "Expected '_{' with the new name after \\rho");

        var alias = ReadName();
        SkipSpaces();

        // Also closes the wrapper of \mathrm{\rho}_{ … }.
        if (Peek("}"))
        {
            _position++;
            SkipSpaces();
        }

        var source = ParseArgument();
        return $"ρ {alias} ({source})";
    }

    /// <summary>Reads the argument of a unary operator: <c>\bigl( … \bigr)</c> or a bare relation.</summary>
    private string ParseArgument()
    {
        SkipSpaces();

        if (TryConsume("\\bigl") || TryConsume("\\left"))
            return ParseGroup();

        if (TryConsume("("))
        {
            var inner = ParseExpression();
            SkipSpaces();
            Consume(")", "Expected ')'");
            return inner;
        }

        // Without parentheses the argument is a single relation (the grammar's rule).
        return ParseAtom();
    }

    private string ParseBinary()
    {
        var left = ParseTerm();

        while (true)
        {
            // A styled operator sits in front of the right-hand term as \mathrm{\bowtie}:
            // step to its command and consume the wrapper's brace once it is read.
            SkipSpaces();
            SkipStyleWrapper();
            var (symbol, isTheta) = ReadBinaryOperator();
            if (symbol is null)
                break;

            // A styled binary operator (\mathrm{\cup}, \mathrm{\bowtie}) leaves its brace here.
            if (!isTheta)
                ConsumeStyleBrace();

            string? condition = null;
            if (isTheta)
            {
                SkipSpaces();
                condition = ParseCondition(conditionDepth: 0);
                SkipSpaces();

                // Closes the join condition's subscript, and the wrapper of \mathrm{\bowtie}_{ … }.
                while (Peek("}"))
                {
                    _position++;
                    SkipSpaces();
                }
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
        // Nothing left to read is not an error: the expression simply ends here.
        SkipSpaces();
        if (_position >= _source.Length)
            return (null, false);

        if (TryConsume("\\bowtie"))
        {
            // \bowtie_{ … } is a theta join, plain \bowtie is a natural join,
            // \bowtie\!\bowtie is the full outer join.
            if (TryConsume("\\!"))
            {
                SkipSpaces();
                Consume("\\bowtie", "Expected the second half of the full outer join symbol");
                return ("⟗", false);
            }

            // The subscript sits inside the wrapper (\mathrm{\bowtie}_{ … }).
            SkipSpaces();
            if (Peek("_{"))
            {
                Consume("_{", "Expected '_{' with the join condition");
                return ("⋈θ", true);
            }

            return ("⋈", false);
        }

        if (TryConsume("\\ltimes")) return ("⟕", false);
        if (TryConsume("\\rtimes")) return ("⟖", false);
        if (TryConsume("\\times")) return ("×", false);
        if (TryConsume("\\div")) return ("÷", false);
        System.IO.File.AppendAllText("C:/Users/ABOUBACAR/.abacusai-bot/bot-home/kcodd-latex-smoke/dbg.txt", $"cup? at {_position} '{_source[Math.Min(_source.Length,_position)..Math.Min(_source.Length,_position+8)]}'\n");
        if (TryConsume("\\cup")) return ("∪", false);
        if (TryConsume("\\cap")) return ("∩", false);
        if (TryConsume("\\setminus")) return ("−", false);

        return (null, false);
    }

    private string ParseTerm()
    {
        SkipStyleWrapper();

        // A styled operator is read as "pi" / "sigma" / "rho": step over its closing brace
        // once the operator itself has been consumed.
        if (Peek("\\pi"))
        {
            _position += 3;
            ConsumeStyleBrace();
            return ParseProjection();
        }

        if (Peek("\\sigma"))
        {
            _position += 6;
            ConsumeStyleBrace();
            return ParseSelection();
        }

        if (Peek("\\rho"))
        {
            _position += 4;
            ConsumeStyleBrace();
            return ParseRename();
        }

        return ParseAtom();
    }

    private string ParseAtom()
    {
        SkipSpaces();

        // A styled atom: \mathit{Student} is a relation; \mathrm{\sigma} is an operator
        // that lost its wrapper, so hand it back to the expression reader.
        if (Peek("\\mathit{\\") || Peek("\\mathrm{\\") || Peek("\\text{\\"))
        {
            // Drop the wrapper and let the expression reader take the command.
            _position += 8;    // "\\mathrm{" / "\\mathit{" / "\\text{"
            _pendingStyle = true;
            SkipSpaces();
            Consume("\\", "Expected a command after the styling wrapper");
            return ParseExpression();
        }

        if (TryConsume("\\mathit") || TryConsume("\\mathrm") || TryConsume("\\text"))
            return ReadBraced();

        // \bigl( … \bigr) / \left( … \right) wrap an expression, not a name.
        if (Peek("\\bigl") || Peek("\\left"))
        {
            TryConsume("\\bigl");
            TryConsume("\\left");
            return ParseGroup();
        }

        return ReadName();
    }

    /// <summary>
    /// Reads <c>( … )</c> after a <c>\bigl</c> or <c>\left</c> that was just consumed, with the
    /// matching <c>\bigr</c> / <c>\right</c> behind it.
    /// </summary>
    private string ParseGroup()
    {
        SkipSpaces();
        Consume("(", "Expected '(' after \\bigl");
        var inner = ParseExpression();
        SkipSpaces();
        if (!(TryConsume("\\bigr") || TryConsume("\\right")))
            Consume(")", "Expected ')' to close the group");
        SkipSpaces();
        Consume(")", "Expected ')' to close the group");
        return inner;
    }

    private string ParseAttributeList()
    {
        var names = new List<string>();

        while (true)
        {
            SkipSpaces();
            if (TryConsume("}")) { _position--; break; }   // let the caller close the group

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

    private string ParseCondition(int conditionDepth)
    {
        var builder = new System.Text.StringBuilder();
        var depth = 0;

        while (true)
        {
            SkipSpaces();
            if (_position >= _source.Length)
                break;

            // "}" closes the join condition here (the caller steps over a second one when the
            // condition sits in a styling wrapper).
            if (depth == 0 && _source[_position] == '}')
                break;

            // A "\\" that is not one of the commands above is a half-typed command.
            if (_source[_position] == '\\' && _position + 1 < _source.Length &&
                !char.IsLetter(_source[_position + 1]))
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

            if (TryConsume("\\mathit") || TryConsume("\\mathrm"))
            {
                // \mathit{Enrolled}.\mathit{student\_id}: keep the qualifier together.
                builder.Append(ReadBraced());

                while (TryConsume("."))
                {
                    SkipSpaces();

                    if (TryConsume("\\mathit") || TryConsume("\\mathrm") || TryConsume("\\text"))
                        builder.Append('.').Append(ReadBraced());
                    else
                        builder.Append('.').Append(ReadName());
                }

                continue;
            }

            if (TryConsume("\\texttt") || TryConsume("\\text"))
            {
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

            var token = _source[start.._position];
            builder.Append(token).Append(' ');
        }

        return builder.ToString().Trim();
    }

    private string ReadName()
    {
        SkipSpaces();

        if (TryConsume("\\mathit") || TryConsume("\\mathrm") || TryConsume("\\text") || TryConsume("\\texttt"))
            return ReadBraced();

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

    // ── Lexical helpers ────────────────────────────────────────────────────────

    private void SkipSpaces()
    {
        while (_position < _source.Length && char.IsWhiteSpace(_source[_position]))
            _position++;
    }

    private bool TryConsume(string token)
    {
        if (_position + token.Length > _source.Length)
            return false;

        if (!_source.AsSpan(_position, token.Length).SequenceEqual(token))
            return false;

        _position += token.Length;
        return true;
    }

    private void Consume(string token, string message)
    {
        if (!TryConsume(token))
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
