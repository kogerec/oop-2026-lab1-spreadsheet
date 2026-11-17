using System.Text.Json;
using System.Text.RegularExpressions;

namespace Spreadsheet;

public sealed class Workbook
{
    public int Rows {get;private set;}=10;
    public int Columns {get;private set;}=8;
    private Dictionary<string,string> cells=new(StringComparer.OrdinalIgnoreCase);
    public string GetFormula(string address){Check(address);return cells.GetValueOrDefault(address,"");}
    public void SetFormula(string address,string formula)
    {
        Check(address);if(!string.IsNullOrWhiteSpace(formula))new FormulaParser().Parse(formula);
        if(string.IsNullOrWhiteSpace(formula))cells.Remove(address);else cells[address.ToUpperInvariant()]=formula;
    }
    public Value Evaluate(string address)=>Evaluate(address,new HashSet<string>(StringComparer.OrdinalIgnoreCase),new Dictionary<string,Value>(StringComparer.OrdinalIgnoreCase));
    private Value Evaluate(string address,HashSet<string> visiting,Dictionary<string,Value> cache)
    {
        Check(address);if(cache.TryGetValue(address,out var value))return value;
        if(!visiting.Add(address))throw new InvalidOperationException($"Циклічне посилання: {address}.");
        try
        {
            var text=cells.GetValueOrDefault(address,"");
            if(string.IsNullOrWhiteSpace(text))throw new InvalidOperationException($"Клітинка {address} порожня.");
            value=new FormulaParser().Parse(text).Evaluate(a=>Evaluate(a,visiting,cache));cache[address]=value;return value;
        }
        finally{visiting.Remove(address);}
    }
    public string Display(string address,bool expressions)
    {
        var formula=GetFormula(address);if(expressions || formula.Length==0)return formula;
        try{return Evaluate(address).ToString();}catch(Exception e){return "#ПОМИЛКА: "+e.Message;}
    }
    public void Resize(int rows,int columns)
    {
        if(rows<1||rows>200||columns<1||columns>50)throw new ArgumentOutOfRangeException(nameof(rows),"Розмір: 1–200 рядків і 1–50 стовпців.");
        Rows=rows;Columns=columns;
        foreach(var key in cells.Keys.ToArray()){var(r,c)=Coordinates(key);if(r>=Rows||c>=Columns)cells.Remove(key);}
    }
    public static string Address(int row,int col)
    {
        string letters="";for(int n=col+1;n>0;n=(n-1)/26)letters=(char)('A'+(n-1)%26)+letters;
        return letters+(row+1);
    }
    public static (int row,int col) Coordinates(string address)
    {
        var match=Regex.Match(address.ToUpperInvariant(),"^([A-Z]+)([1-9][0-9]*)$");if(!match.Success)throw new ArgumentException("Некоректна адреса.");
        int col=0;checked{foreach(char c in match.Groups[1].Value)col=col*26+c-'A'+1;}
        return (int.Parse(match.Groups[2].Value)-1,col-1);
    }
    private void Check(string address){var(r,c)=Coordinates(address);if(r>=Rows||c>=Columns)throw new ArgumentException($"Клітинка {address} поза таблицею.");}
    public void Save(string path)=>File.WriteAllText(path,JsonSerializer.Serialize(new Document(Rows,Columns,cells),new JsonSerializerOptions{WriteIndented=true}));
    public static Workbook Load(string path)
    {
        var data=JsonSerializer.Deserialize<Document>(File.ReadAllText(path))??throw new InvalidDataException("Порожній документ.");
        var result=new Workbook();result.Resize(data.Rows,data.Columns);
        foreach(var pair in data.Cells??throw new InvalidDataException("Немає клітинок."))result.SetFormula(pair.Key,pair.Value);
        return result;
    }
    public sealed record Document(int Rows,int Columns,Dictionary<string,string> Cells);
}
