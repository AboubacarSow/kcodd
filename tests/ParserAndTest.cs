using LexerLayer;
using ParserLayer;
using TranspilerLayer.Services;

namespace tests;

public class ParserConditionTest
{
    [Fact]
    public void And_Condition_Should_Produce_AndNode()
    {
        var ast = new Parser(new Lexer("σ [age > 18 ∧ gpa >= 3] (Student)")).Parse();

        var selection = Assert.IsType<Core.Nodes.SelectionNode>(ast);
        var and = Assert.IsType<Core.Nodes.AndNode>(selection.Condition);

        var left = Assert.IsType<Core.Nodes.ComparisonNode>(and.Left);
        var right = Assert.IsType<Core.Nodes.ComparisonNode>(and.Right);

        Assert.Equal("age", left.Left);
        Assert.Equal("gpa", right.Left);
    }

    [Fact]
    public void And_Condition_Should_Generate_And_Sql()
    {
        var sql = new TranspilerService().Transpile("σ [age > 18 ∧ gpa >= 3] (Student)");

        Assert.Equal("SELECT * FROM Student WHERE (age > 18) AND (gpa >= 3)", Normalize(sql));
    }

    private static string Normalize(string result)
        => result.Replace("\r", "").Replace("\n", "").Replace("  ", " ").Trim();
}
