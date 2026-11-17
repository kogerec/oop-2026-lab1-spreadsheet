using System.Numerics;
using System.Globalization;

namespace Spreadsheet;

public readonly record struct Rational
{
    public BigInteger N { get; }
    public BigInteger D { get; }
    public Rational(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException("Ділення на нуль.");
        if (d.Sign < 0) { n = -n; d = -d; }
        var gcd = BigInteger.GreatestCommonDivisor(n, d); N = n / gcd; D = d / gcd;
    }
    public static Rational operator +(Rational a, Rational b) => new(a.N*b.D+b.N*a.D,a.D*b.D);
    public static Rational operator -(Rational a, Rational b) => new(a.N*b.D-b.N*a.D,a.D*b.D);
    public static Rational operator *(Rational a, Rational b) => new(a.N*b.N,a.D*b.D);
    public static Rational operator /(Rational a, Rational b) => new(a.N*b.D,a.D*b.N);
    public int Compare(Rational other) => (N*other.D).CompareTo(other.N*D);
    public Rational Power(Rational exponent)
    {
        if (exponent.D != 1 || BigInteger.Abs(exponent.N)>10000) throw new InvalidOperationException("Степінь має бути цілим від -10000 до 10000 (обмеження ресурсів).");
        int e=(int)exponent.N;
        return e>=0 ? new(BigInteger.Pow(N,e),BigInteger.Pow(D,e)) : new(BigInteger.Pow(D,-e),BigInteger.Pow(N,-e));
    }
    public override string ToString()=>D==1 ? N.ToString(CultureInfo.InvariantCulture) : $"{N}/{D}";
}
public readonly record struct Value(Rational? Number, bool? Boolean)
{
    public Rational AsNumber()=>Number ?? throw new InvalidOperationException("Очікується число.");
    public bool AsBoolean()=>Boolean ?? throw new InvalidOperationException("Очікується логічне значення.");
    public static Value Num(Rational n)=>new(n,null);
    public static Value Bool(bool b)=>new(null,b);
    public override string ToString()=>Number?.ToString() ?? (Boolean==true ? "true" : "false");
}
public abstract record Expression
{
    public abstract Value Evaluate(Func<string,Value> lookup);
}
public sealed record Literal(BigInteger Number):Expression
{ public override Value Evaluate(Func<string,Value> lookup)=>Value.Num(new(Number,1)); }
public sealed record Reference(string Address):Expression
{ public override Value Evaluate(Func<string,Value> lookup)=>lookup(Address); }
public sealed record Negation(Expression Child):Expression
{ public override Value Evaluate(Func<string,Value> lookup)=>Value.Bool(!Child.Evaluate(lookup).AsBoolean()); }
public sealed record Binary(string Op,Expression Left,Expression Right):Expression
{
    public override Value Evaluate(Func<string,Value> lookup)
    {
        var a=Left.Evaluate(lookup).AsNumber(); var b=Right.Evaluate(lookup).AsNumber();
        return Op switch { "+"=>Value.Num(a+b),"-"=>Value.Num(a-b),"*"=>Value.Num(a*b),"/"=>Value.Num(a/b),"^"=>Value.Num(a.Power(b)),"="=>Value.Bool(a.Compare(b)==0),"<"=>Value.Bool(a.Compare(b)<0),">"=>Value.Bool(a.Compare(b)>0),_=>throw new InvalidOperationException(Op) };
    }
}
public sealed record Extreme(bool Maximum,IReadOnlyList<Expression> Arguments):Expression
{
    public override Value Evaluate(Func<string,Value> lookup)
    {
        var values=Arguments.Select(x=>x.Evaluate(lookup).AsNumber());
        return Value.Num(values.Aggregate((a,b)=>(a.Compare(b)>0)==Maximum ? a:b));
    }
}
public sealed class FormulaException(string message,int position):Exception($"{message} Позиція {position+1}.")
{ public int Position { get; }=position; }
public sealed class FormulaParser
{
    private string text=""; private int pos;
    public Expression Parse(string source)
    {
        text=source;pos=0; var expression=Logical(); Skip();
        if(pos!=text.Length) throw Error("Зайвий символ або непідтримувана операція.");
        return expression;
    }
    private Expression Logical()
    {
        if(Word("not")) return new Negation(Logical());
        var a=Sum(); Skip();
        if(pos<text.Length && "=<>".Contains(text[pos])) { string op=text[pos++].ToString();return new Binary(op,a,Sum()); }
        return a;
    }
    private Expression Sum()
    {
        var a=Product(); while(true){Skip();if(pos>=text.Length || !"+-".Contains(text[pos]))return a;string op=text[pos++].ToString();a=new Binary(op,a,Product());}
    }
    private Expression Product()
    {
        var a=Power();while(true){Skip();if(pos>=text.Length || !"*/".Contains(text[pos]))return a;string op=text[pos++].ToString();a=new Binary(op,a,Power());}
    }
    private Expression Power(){var a=Atom();return Take('^')?new Binary("^",a,Power()):a;}
    private Expression Atom()
    {
        Skip();if(Take('(')){var a=Logical();Expect(')');return a;}
        int start=pos;
        while(pos<text.Length && char.IsAsciiDigit(text[pos]))pos++;
        if(pos>start)return new Literal(BigInteger.Parse(text[start..pos],CultureInfo.InvariantCulture));
        while(pos<text.Length && char.IsAsciiLetter(text[pos]))pos++;
        if(pos==start)throw Error("Очікується число, клітинка або функція.");
        string name=text[start..pos].ToLowerInvariant();
        if(name is "mmax" or "mmin")
        { Expect('(');var args=new List<Expression>{Logical()};while(Take(','))args.Add(Logical());Expect(')');return new Extreme(name=="mmax",args); }
        int digits=pos;while(pos<text.Length && char.IsAsciiDigit(text[pos]))pos++;
        if(pos==digits || text[digits]=='0')throw Error("Невідома функція чи некоректна адреса клітинки.");
        return new Reference(text[start..pos].ToUpperInvariant());
    }
    private void Skip(){while(pos<text.Length && char.IsWhiteSpace(text[pos]))pos++;}
    private bool Take(char c){Skip();if(pos<text.Length && text[pos]==c){pos++;return true;}return false;}
    private void Expect(char c){if(!Take(c))throw Error($"Очікується '{c}'.");}
    private bool Word(string word){Skip();if(!text.AsSpan(pos).StartsWith(word,StringComparison.OrdinalIgnoreCase))return false;int end=pos+word.Length;if(end<text.Length && char.IsLetterOrDigit(text[end]))return false;pos=end;return true;}
    private FormulaException Error(string message)=>new(message,pos);
}
