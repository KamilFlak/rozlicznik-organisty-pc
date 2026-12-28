using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;

// Jeden obraz A4 na stronę. Przetwarzanie strumieniowe ogranicza zużycie pamięci.
static class Dokument {
 public const int Width=2480,Height=3508;
 public static void Zapisz(string filename,Action<Stream> write){
  string tmp=Path.Combine(Path.GetDirectoryName(filename),Guid.NewGuid().ToString("N")+".tmp");
  try{
   using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))write(output);
   if(File.Exists(filename))File.Replace(tmp,filename,null);else File.Move(tmp,filename);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static void Pdf(Stream output,int pages,Func<int,byte[]> jpeg){
  var offsets=new List<long>();
  Action<string> line=s=>{var b=Encoding.ASCII.GetBytes(s+"\n");output.Write(b,0,b.Length);};
  Action start=()=>{offsets.Add(output.Position);line(offsets.Count+" 0 obj");};
  line("%PDF-1.4");
  start();line("<< /Type /Catalog /Pages 2 0 R >>");line("endobj");
  start();line("<< /Type /Pages /Count "+pages+" /Kids [");
  for(int i=0;i<pages;i++)line((3+3*i)+" 0 R");
  line("] >>");line("endobj");
  for(int i=0;i<pages;i++){
   int id=3+3*i;
   start();line("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595.276 841.890] /Resources << /XObject << /Photo "+(id+1)+" 0 R >> >> /Contents "+(id+2)+" 0 R >>");line("endobj");
   var bytes=jpeg(i);
   start();line("<< /Type /XObject /Subtype /Image /Width "+Width+" /Height "+Height+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "+bytes.Length+" >>");
   line("stream");output.Write(bytes,0,bytes.Length);line("");line("endstream");line("endobj");
   const string content="q 595.276 0 0 841.890 0 0 cm /Photo Do Q";
   start();line("<< /Length "+content.Length+" >>");line("stream");line(content);line("endstream");line("endobj");
  }
  long xref=output.Position;
  line("xref");line("0 "+(offsets.Count+1));line("0000000000 65535 f ");
  foreach(long n in offsets)line(n.ToString("D10",CultureInfo.InvariantCulture)+" 00000 n ");
  line("trailer");line("<< /Size "+(offsets.Count+1)+" /Root 1 0 R >>");line("startxref");line(xref.ToString(CultureInfo.InvariantCulture));line("%%EOF");
 }
}
