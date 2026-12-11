using Core.Nodes;
using LaTeXLayer;
using LaTeXLayer.Models;
using LexerLayer;
using ParserLayer;
using TranspilerLayer.Services;

namespace tests;

public class LaTeXTest
{
    private static ExpressionNode Parse(string input)
        => new Parser(new Lexer(input)).Parse();

    private static string Render(string input)
        => new LaTeXGenerator().GenerateLaTeX(Parse(input));

    // ── Unary operators ────────────────────────────────────────────────────────

    [Fact]
    public void Selection_Should_Render_As_Sigma_With_Subscript_Condition()
    {
        var latex = Render("σ [age > 18] (Student)");

        Assert.Equal(
            @"\mathrm{\sigma}_{\mathit{age} > \texttt{'18'}}\bigl(\mathit{Student}\bigr)",
            latex);
    }

    [Fact]
    public void Projection_Should_Render_Attribute_List_As_Subscript()
    {
        var latex = Render("π [name, gpa] (Student)");

        Assert.Equal(
            @"\mathrm{\pi}_{\mathit{name},\;\mathit{gpa}}\bigl(\mathit{Student}\bigr)",
            latex);
    }

    [Fact]
    public void Rename_Should_Render_As_Rho_With_Alias()
    {
        var latex = Render("ρ S (Student)");

        Assert.Equal(
            @"\mathrm{\rho}_{\mathit{S}}\bigl(\mathit{Student}\bigr)",
            latex);
    }

    // ── Binary operators ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("Student ⋈ Enrolled", @"\mathrm{\bowtie}")]
    [InlineData("students × departments", @"\mathrm{\times}")]
    [InlineData("π [name] (Student) ∪ π [name] (Professor)", @"\mathrm{\cup}")]
    [InlineData("π [dept] (Student) ∩ π [dept] (Professor)", @"\mathrm{\cap}")]
    [InlineData("π [name] (Student) − π [name] (Graduate)", @"\mathrm{\setminus}")]
    [InlineData("students ⟕ departments", @"\mathrm{\ltimes}")]
    [InlineData("students ⟖ departments", @"\mathrm{\rtimes}")]
    [InlineData("students ⟗ departments", @"\mathrm{\bowtie\!\bowtie}")]
    public void Binary_Operators_Should_Map_To_Their_LaTeX_Symbol(string input, string symbol)
    {
        var latex = Render(input);

        Assert.Contains(symbol, latex);
    }

    [Fact]
    public void ThetaJoin_Should_Render_Condition_As_Subscript()
    {
        var latex = Render("Student ⋈θ [Student.id = Enrolled.student_id] Enrolled");

        Assert.Equal(
            @"\mathit{Student} \; \mathrm{\bowtie}_{\mathit{Student}.\mathit{id} = \mathit{Enrolled}.\mathit{student\_id}} \; \mathit{Enrolled}",
            latex);
    }

    // ── Conditions ─────────────────────────────────────────────────────────────

    [Fact]
    public void Condition_Should_Map_Logic_And_Comparison_Symbols()
    {
        var latex = Render("σ [age >= 18 ∧ gpa ≠ 2] (Student)");

        Assert.Contains(@"\geq", latex);
        Assert.Contains(@"\land", latex);
        Assert.Contains(@"\neq", latex);
    }

    [Fact]
    public void Negation_Should_Render_As_Lnot()
    {
        var latex = Render("σ [¬ (dept_id = 1)] (Student)");

        Assert.Contains(@"\lnot", latex);
    }

    [Fact]
    public void String_Literal_Should_Be_Rendered_In_Text_Style()
    {
        var latex = Render("σ [dept = 'CS'] (Student)");

        Assert.Contains(@"\texttt{'CS'}", latex);
    }

    [Fact]
    public void Number_Literal_Should_Not_Be_Quoted()
    {
        var latex = Render("σ [gpa > 3.5] (Student)");

        Assert.Contains(@"\texttt{'3.5'}", latex);
    }

    [Fact]
    public void Identifier_With_Underscore_Should_Be_Escaped()
    {
        var latex = Render("σ [student_id = 1] (Enrollment)");

        Assert.Contains(@"\mathit{student\_id}", latex);
    }

    // ── Nesting and formats ────────────────────────────────────────────────────

    [Fact]
    public void Nested_Expression_Should_Keep_Outer_Operator_First()
    {
        var latex = Render("π [name] (σ [age > 18] (Student))");

        Assert.StartsWith(@"\mathrm{\pi}", latex);
        Assert.Contains(@"\mathrm{\sigma}", latex);
        Assert.EndsWith(@"\bigl(\mathit{Student}\bigr)\bigr)", latex);
    }

    [Fact]
    public void Display_Format_Should_Wrap_Expression_In_Brackets()
    {
        var generator = new LaTeXGenerator(new LaTeXOptions { Format = LaTeXOutputFormat.Display });
        var latex = generator.GenerateLaTeX(Parse("Student ⋈ Enrolled"));

        Assert.StartsWith(@"\[ ", latex);
        Assert.EndsWith(@" \]", latex);
    }

    [Fact]
    public void Standalone_Format_Should_Produce_A_Compilable_Document()
    {
        var generator = new LaTeXGenerator(new LaTeXOptions
        {
            Format = LaTeXOutputFormat.Standalone,
            TrailingPeriod = true
        });
        var latex = generator.GenerateLaTeX(Parse("π [name] (Student)"));

        Assert.StartsWith(@"\documentclass", latex);
        Assert.Contains(@"\usepackage{amsmath}", latex);
        Assert.Contains(@"\end{document}", latex);
        Assert.Contains(@"\bigl(\mathit{Student}\bigr)", latex);
        Assert.Contains(@"\bigl(\mathit{Student}\bigr).", latex);
    }

    [Fact]
    public void Every_Supported_Operator_Should_Render_Without_Throwing()
    {
        string[] inputs =
        [
            "σ [age > 18] (Student)",
            "π [name] (Student)",
            "ρ S (Student)",
            "Student ⋈ Enrolled",
            "Student ⋈θ [Student.id = Enrolled.sid] Enrolled",
            "Student ∪ Teacher",
            "Student ∩ Teacher",
            "Student − Teacher",
            "Student × Teacher",
            "students ⟕ departments",
            "students ⟖ departments",
            "students ⟗ departments",
        ];

        foreach (var input in inputs)
        {
            var latex = new LaTeXGenerator().GenerateLaTeX(Parse(input));
            Assert.False(string.IsNullOrWhiteSpace(latex), input);
        }
    }

    // ── Service integration ────────────────────────────────────────────────────

    [Fact]
    public void Transpiler_Run_Should_Return_Both_Sql_And_LaTeX()
    {
        var result = new TranspilerService().Run("π [name] (σ [age > 18] (Student))");

        Assert.False(result.IsError);
        Assert.Equal(
            "SELECT DISTINCT name FROM Student WHERE (age > 18)",
            Normalize(result.Sql!));
        Assert.NotNull(result.LaTeX);
        Assert.StartsWith(@"\mathrm{\pi}", result.LaTeX);
    }

    [Fact]
    public void Transpiler_Run_Should_Still_Render_LaTeX_When_Parsing_Fails()
    {
        var result = new TranspilerService().Run("σ [age > 18");

        Assert.True(result.IsError);
        Assert.Null(result.Sql);
        Assert.Equal(@"\text{σ [age > 18}", result.LaTeX);
    }

    private static string Normalize(string result)
    {
        return result
            .Replace("\r", "")
            .Replace("\n", "")
            .Replace("  ", " ")
            .Trim();
    }
}
