using Spreadsheet;
using Xunit;
public class WorkbookTests
{
    [Theory]
    [InlineData("2+3*4=14","true")]
    [InlineData("2^3^2=512","true")]
    [InlineData("1/3+2/3=1","true")]
    [InlineData("not (mmax(2,3,5)<mmin(9,8))","false")]
    [InlineData("not not (5>3)","true")]
    [InlineData("123456789012345678901234567890+1","123456789012345678901234567891")]
    [InlineData("2^(0-3)","1/8")]
    public void Calculates(string formula,string expected){var b=new Workbook();b.SetFormula("A1",formula);Assert.Equal(expected,b.Evaluate("A1").ToString());}
    [Theory][InlineData("2+")][InlineData("mmin()")][InlineData("-3")][InlineData("2<=3")][InlineData("1=1=1")][InlineData("A0")]
    public void RejectsBadSyntax(string formula)=>Assert.Throws<FormulaException>(()=>new FormulaParser().Parse(formula));
    [Fact] public void LocalizesSyntaxError(){var e=Assert.Throws<FormulaException>(()=>new FormulaParser().Parse("2+"));Assert.Equal(2,e.Position);}
    [Fact] public void RecalculatesReferences(){var b=new Workbook();b.SetFormula("A1","5");b.SetFormula("B1","A1>3");Assert.Equal("true",b.Evaluate("B1").ToString());b.SetFormula("A1","2");Assert.Equal("false",b.Evaluate("B1").ToString());}
    [Fact] public void DetectsCycle(){var b=new Workbook();b.SetFormula("A1","B1");b.SetFormula("B1","A1");Assert.Throws<InvalidOperationException>(()=>b.Evaluate("A1"));}
    [Fact] public void ReportsMissingCell(){var b=new Workbook();b.SetFormula("A1","B1>0");Assert.Throws<InvalidOperationException>(()=>b.Evaluate("A1"));}
    [Fact] public void RejectsDivisionByZero(){var b=new Workbook();b.SetFormula("A1","1/(3-3)");Assert.Throws<DivideByZeroException>(()=>b.Evaluate("A1"));}
    [Fact] public void Roundtrip(){var b=new Workbook();b.SetFormula("A1","3>2");string p=Path.GetTempFileName();try{b.Save(p);var c=Workbook.Load(p);Assert.Equal("3>2",c.GetFormula("A1"));Assert.Equal("true",c.Evaluate("A1").ToString());}finally{File.Delete(p);}}
    [Fact] public void ResizeInvalidatesReferences(){var b=new Workbook();b.SetFormula("A1","H1>1");b.Resize(2,2);Assert.Throws<ArgumentException>(()=>b.Evaluate("A1"));}
}
