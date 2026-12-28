using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;
using System.Globalization;
public class Wpis {
 public DateTime Data;
 public string Rodzaj,Parafia,Uwagi;
 public decimal Stawka;
 public int Liczba=1;
 public decimal Razem => Stawka*Liczba;
 public string[] Pola(int n) => new[]{n.ToString(),Data.ToString("dd.MM.yyyy"),Rodzaj,Parafia,Liczba.ToString(),Dane.Kwota(Razem),Uwagi};
}
public class Stawka {
 public string Nazwa;
 public decimal? Cena;
 public override string ToString()=>Nazwa;
}
public class Strona {
 public string Nazwa;
 public List<Wpis> Wpisy=new List<Wpis>();
}
public class Dane {
 public string Imie="",Nazwisko="",Logo="";
 public bool UkryjPowitanie;
 public bool PokazLogo=true;
 public int Motyw=2,Domyslna;
 public string[] Parafie;
 public List<Wpis> Wpisy=new List<Wpis>();
 public string Pierwsza="Rozliczenie 1";
 public List<Strona> Dodatkowe=new List<Strona>();
 public int Aktywna;
 public int[] Tabela=Domyslne(false), Wydruk=Domyslne(true);
 public static int[] Domyslne(bool druk)=>new[]{1,druk?0:1,1,1,1,1,1,0};
 public int IleStron=>1+Dodatkowe.Count;
 public string Nazwa(int n)=>n==0?Pierwsza:Dodatkowe[n-1].Nazwa;
 [XmlIgnore] public List<Wpis> Biezace=>Aktywna==0?Wpisy:Dodatkowe[Aktywna-1].Wpisy;
 public void UsunWpisy(IEnumerable<int> indeksy){
  var lista=Biezace;
  foreach(int i in indeksy.Distinct().OrderByDescending(i=>i))lista.RemoveAt(i);
 }
 public void Nazwij(string nazwa,bool nowa){
  string text=nazwa.Trim();
  if(text.Length==0 || Enumerable.Range(0,IleStron).Any(i=>(nowa||i!=Aktywna)&&string.Equals(Nazwa(i),text,StringComparison.CurrentCultureIgnoreCase)))
   throw new Exception("Podaj niepustą nazwę, która nie jest używana przez inną stronę.");
  if(nowa){Dodatkowe.Add(new Strona{Nazwa=text});Aktywna=Dodatkowe.Count;}
  else if(Aktywna==0)Pierwsza=text;
  else Dodatkowe[Aktywna-1].Nazwa=text;
 }
 public List<Stawka> Cennik=new List<Stawka>();
 public static string Kwota(decimal n)=>n.ToString("0.00",CultureInfo.GetCultureInfo("pl-PL"))+" zł";
 public static decimal? Cena(string text){
  decimal n;
  if(string.IsNullOrWhiteSpace(text))return null;
  if(!decimal.TryParse(text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n>999999999.99m||Math.Round(n,2)!=n)
   throw new Exception("Wpisz poprawną stawkę, np. 70,50.");
  return n;
 }
 public static Dane Nowe(){
  var d=new Dane{Parafie=new[]{"Parafia 1","Parafia 2","Parafia 3"}};
  string[] names={"Msza niedzielna","Msza w dzień powszedni","Msza świąteczna","Msza ślubna","Msza pogrzebowa","Msza z chrztem","Pierwsza Komunia Święta","Bierzmowanie","Msza odpustowa","Msza jubileuszowa","Roraty","Pasterka","Rezurekcja","Msza w dzień powszedni z nabożeństwem","Msza niedzielna z nabożeństwem"};
  decimal?[] prices={70,30,70,200,200,null,300,100,70,70,30,70,70,45,100};
  for(int i=0;i<names.Length;i++)d.Cennik.Add(new Stawka{Nazwa=names[i],Cena=prices[i]});
  return d;
 }
 public List<Wpis> Okres(DateTime od,DateTime doDnia)=>Biezace.Where(x=>x.Data.Date>=od.Date&&x.Data.Date<=doDnia.Date).ToList();
 public static readonly string[] Naglowki={"Lp.","Data","Rodzaj Mszy","Parafia","Liczba Mszy","Wynagrodzenie","Uwagi"};
 public IEnumerable<string> Csv(){
  yield return string.Join(";",Naglowki);
  int i=0;
  foreach(var w in Biezace){
   var p=w.Pola(++i);p[5]=w.Razem.ToString("0.00",CultureInfo.GetCultureInfo("pl-PL"));
   yield return string.Join(";",p.Select(s=>{
    string v=s??"";
    if("=+-@".Contains(v.TrimStart().FirstOrDefault()))v="'"+v;
    return "\""+v.Replace("\"","\"\"")+"\"";
   }));
  }
 }
 static readonly XmlSerializer xml=new XmlSerializer(typeof(Dane));
 public static Dane Odczyt(string path){
  if(!File.Exists(path))return Nowe();
  Dane d;
  using(var f=File.OpenRead(path))d=(Dane)xml.Deserialize(f);
  if(d.Aktywna<0||d.Aktywna>=d.IleStron)d.Aktywna=0;
  if(d.Tabela==null||d.Tabela.Length!=8||d.Tabela.Any(x=>x<0||x>2))d.Tabela=Domyslne(false);
  if(d.Wydruk==null||d.Wydruk.Length!=8||d.Wydruk.Any(x=>x<0||x>2))d.Wydruk=Domyslne(true);
  return d;
 }
 public void Zapis(string path){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  using(var f=File.Create(path+".tmp"))xml.Serialize(f,this);
  if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
  else File.Move(path+".tmp",path);
 }
}
