using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Printing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

partial class Organista {
 const int Limit=22;
 void Print(){
  using(var f=Dialog("Okres rozliczenia — "+d.Nazwa(d.Aktywna),448,184)){
   L(f,"Od",14);L(f,"Do",14,234);
   var od=DateBox(f,d.Biezace.Min(x=>x.Data),18,52);
   var koniec=DateBox(f,d.Biezace.Max(x=>x.Data),234,52);
   List<Wpis> rows=null;
   Finish(f,()=>{
    if(od.Value.Date>koniec.Value.Date)throw new Exception("Data początkowa nie może być późniejsza od końcowej.");
    rows=d.Okres(od.Value,koniec.Value);
    if(rows.Count==0)throw new Exception("Brak wpisów w tym okresie.");
   },"Dalej");
   if(f.ShowDialog(this)!=DialogResult.OK)return;
   string period=$"Okres: {od.Value:dd.MM.yyyy} – {koniec.Value:dd.MM.yyyy}";
   using(var doc=new PrintDocument{DocumentName="Rozliczenie"})
   using(var logo=d.PokazLogo?ReadLogo(d.Logo):null)
   using(var panel=Dialog("Drukowanie",752,583)){
    int page=0, pages=(rows.Count+Limit-1)/Limit;
    panel.MaximizeBox=panel.MinimizeBox=panel.ShowInTaskbar=true;
    panel.FormBorderStyle=FormBorderStyle.Sizable;
    panel.MinimumSize=panel.Size;
    doc.BeginPrint+=(s,e)=>page=0;
    doc.PrintPage+=(s,e)=>{
     var g=e.Graphics;
     var state=g.Save();
     float k=Math.Min(e.PageBounds.Width/827f,e.PageBounds.Height/1169f);
     g.TranslateTransform(e.PageBounds.Width/2f-e.PageSettings.HardMarginX-360*k,50*k-e.PageSettings.HardMarginY);
     g.ScaleTransform(k,k);
     using(var sheet=Render(rows,period,page,logo,300))g.DrawImage(sheet,-53.5f,-50f,827f,1169f);
     g.Restore(state);
     page++;e.HasMorePages=page<pages;
    };
    var preview=Put(panel,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.SlateGray},16,15,365,495);
    preview.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom;
    int current=0;
    var settings=Put(panel,new Panel(),395,16,350,490);
    settings.Anchor=AnchorStyles.Top|AnchorStyles.Right;
    L(settings,"Drukarka",5,6,320).Font=new Font("Segoe UI",12,FontStyle.Bold);
    var printers=Put(settings,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},6,48,330,30);
    try{
     foreach(string printer in PrinterSettings.InstalledPrinters)printers.Items.Add(printer);
     printers.SelectedItem=doc.PrinterSettings.PrinterName;
    }catch(System.ComponentModel.Win32Exception){}
    if(printers.SelectedIndex<0 && printers.Items.Count>0)printers.SelectedIndex=0;
    L(settings,"Liczba kopii",99,6,142);
    var copies=Put(settings,new NumericUpDown{Minimum=1,Maximum=99,Value=1},155,99,112,30);
    L(settings,period,175,6,335);
    L(settings,"Liczba Mszy: "+rows.Sum(x=>(long)x.Liczba),215,6,335);
    L(settings,"Razem: "+Dane.Kwota(rows.Sum(x=>x.Razem)),255,6,335).Font=new Font("Segoe UI",12,FontStyle.Bold);
    if(printers.Items.Count==0)L(settings,"PDF i JPG zapiszesz w podglądzie wydruku.",310,6,342);
    var indicator=L(settings,"",440,70,175);
    Func<int,int,Bitmap> render=(n,dpi)=>Render(rows,period,n,logo,dpi);
    Action refresh=()=>{
     indicator.Text=$"Strona {current+1} z {pages}";
     var old=preview.Image;preview.Image=render(current,110);old?.Dispose();
    };
    B(settings,"◀",6,438,52,()=>{current=Math.Max(0,current-1);refresh();});
    B(settings,"▶",254,438,52,()=>{current=Math.Min(pages-1,current+1);refresh();});
    refresh();
    Action printNow=()=>{
     if(printers.SelectedIndex<0)throw new Exception("Wybierz dostępną drukarkę.");
     doc.PrinterSettings.PrinterName=printers.Text;
     if(!doc.PrinterSettings.IsValid)throw new Exception("Drukarka jest niedostępna.");
     var a4=doc.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(p=>p.Kind==PaperKind.A4);
     if(a4!=null)doc.DefaultPageSettings.PaperSize=a4;
     doc.DefaultPageSettings.Landscape=false;
     doc.PrinterSettings.Copies=(short)copies.Value;
     doc.Print();
    };
    var open=B(panel,"Podgląd wydruku",335,530,160,()=>{
     if(LargePreview(panel,pages,current,render,printNow,printers.SelectedIndex>=0))panel.Close();
    });
    var cancel=B(panel,"Anuluj",504,530,105,()=>panel.Close());panel.CancelButton=cancel;
    var print=B(panel,"Drukuj",620,530,110,()=>{printNow();panel.Close();});
    print.Enabled=printers.SelectedIndex>=0;
    foreach(var b in new[]{open,cancel,print})b.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
    try{panel.ShowDialog(this);}finally{preview.Image?.Dispose();}
   }
  }
 }
 bool LargePreview(Form owner,int pages,int current,Func<int,int,Bitmap> render,Action printNow,bool canPrint){
  using(var large=Dialog("Podgląd wydruku",980,640)){
   large.AutoScroll=false;large.FormBorderStyle=FormBorderStyle.Sizable;
   large.MinimizeBox=large.MaximizeBox=large.ShowInTaskbar=true;
   large.MinimumSize=UiSize(780,400);
   large.WindowState=FormWindowState.Maximized;
   var area=new Panel{AutoScroll=true,Dock=DockStyle.Fill,BackColor=Color.SlateGray};
   var image=new PictureBox{SizeMode=PictureBoxSizeMode.StretchImage};
   area.Controls.Add(image);
   var tools=new FlowLayoutPanel{Height=Px(88),Dock=DockStyle.Bottom,Padding=new Padding(Px(8),Px(3),0,0)};
   large.Controls.Add(area);large.Controls.Add(tools);
   double zoom=1;
   Action fit=()=>{
    double scale=Math.Max(0.1,Math.Min((area.Width-42)/827.0,(area.Height-42)/1169.0))*zoom;
    int w=(int)(827*scale),h=(int)(1169*scale);
    area.AutoScrollPosition=Point.Empty;
    image.SetBounds(Math.Max(10,(area.Width-w)/2),Math.Max(10,(area.Height-h)/2),w,h);
   };
   Action show=()=>{
    large.Text=$"Podgląd wydruku — strona {current+1} z {pages}";
    var old=image.Image;image.Image=render(current,180);old?.Dispose();fit();
   };
   area.Resize+=(s,e)=>fit();
   B(tools,"Poprzednia",0,0,120,()=>{current=Math.Max(0,current-1);show();});
   B(tools,"Następna",0,0,120,()=>{current=Math.Min(pages-1,current+1);show();});
   B(tools,"−",0,0,48,()=>{zoom=Math.Max(.5,zoom/1.25);fit();});
   B(tools,"+",0,0,48,()=>{zoom=Math.Min(5,zoom*1.25);fit();});
   var full=B(tools,"Cała strona",0,0,125,()=>{zoom=1;fit();});
   tools.SetFlowBreak(full,true);
   B(tools,"Drukuj",0,0,104,()=>{printNow();large.DialogResult=DialogResult.OK;}).Enabled=canPrint;
   B(tools,"Zapisz jako JPG…",0,0,160,()=>SavePages(large,pages,render,false));
   B(tools,"Zapisz do PDF…",0,0,160,()=>SavePages(large,pages,render,true));
   large.CancelButton=B(tools,"Wróć do drukowania",0,0,188,()=>large.Close());
   show();
   try{return large.ShowDialog(owner)==DialogResult.OK;}finally{image.Image?.Dispose();}
  }
 }
 void SavePages(Form owner,int pages,Func<int,int,Bitmap> render,bool pdf){
  Func<int,byte[]> jpeg=n=>{
   using(var img=render(n,300))
   using(var buf=new MemoryStream())
   using(var options=new EncoderParameters(1)){
    options.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,96L);
    img.Save(buf,ImageCodecInfo.GetImageEncoders().First(x=>x.MimeType=="image/jpeg"),options);
    return buf.ToArray();
   }
  };
  if(!pdf&&pages>1){
   using(var f=new FolderBrowserDialog{Description="Wybierz miejsce na folder z ponumerowanymi zdjęciami rozliczenia."}){
    if(f.ShowDialog(owner)!=DialogResult.OK)return;
    var root=Path.Combine(f.SelectedPath,FileTitle());
    var dir=root;
    for(int i=2;Directory.Exists(dir)||File.Exists(dir);i++)dir=root+" "+i;
    Directory.CreateDirectory(dir);
    for(int n=0;n<pages;n++)File.WriteAllBytes(Path.Combine(dir,$"Rozliczenie - {n+1:D2}.jpg"),jpeg(n));
    MessageBox.Show(owner,"Zapisano zdjęcia w folderze "+dir,nazwa);
   }
   return;
  }
  using(var f=new SaveFileDialog{Filter=pdf?"Dokument PDF|*.pdf":"Zdjęcie JPG|*.jpg",FileName=FileTitle()+(pdf?".pdf":".jpg"),DefaultExt=pdf?"pdf":"jpg"}){
   if(f.ShowDialog(owner)!=DialogResult.OK)return;
   Dokument.Zapisz(f.FileName,stream=>{
    if(pdf)Dokument.Pdf(stream,pages,jpeg);
    else {var bytes=jpeg(0);stream.Write(bytes,0,bytes.Length);}
   });
  }
 }
 Bitmap Render(List<Wpis> rows,string period,int page,Image logo,int dpi){
  var img=new Bitmap(Dokument.Width*dpi/300,Dokument.Height*dpi/300,PixelFormat.Format24bppRgb);
  img.SetResolution(dpi,dpi);
  using(var g=Graphics.FromImage(img)){
   g.Clear(Color.White);
   g.PageUnit=GraphicsUnit.Pixel;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
   g.TranslateTransform((img.Width-720*dpi/100f)/2,50*dpi/100f);
   g.ScaleTransform(dpi/100f,dpi/100f);
   DrawSheet(g,rows,period,page,logo);
  }
  return img;
 }
 void DrawSheet(Graphics g,List<Wpis> rows,string period,int page,Image logo){
  using(var h=new Font("Arial",17*100f/72,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var normal=new Font("Arial",9*100f/72,FontStyle.Regular,GraphicsUnit.Pixel))
  using(var bold=new Font("Arial",9*100f/72,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var big=new Font("Arial",11*100f/72,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var compact=new Font("Arial",7*100f/72,FontStyle.Regular,GraphicsUnit.Pixel))
  using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center}){
   Action<string,Font,float,float,float,float,StringAlignment> text=(s,font,x,y,w,height,align)=>{
    format.Alignment=align;g.DrawString(s??"",font,Brushes.Black,new RectangleF(x,y,w,height),format);
   };
   var left=StringAlignment.Near;var right=StringAlignment.Far;var center=StringAlignment.Center;
   text("Rozliczenie",h,0,55,425,42,left);
   text(period,big,0,110,425,32,left);
   var person=(d.Imie+" "+d.Nazwisko).Trim();
   if(person.Length>0)text("Organista: "+person,big,0,145,425,32,left);
   if(logo!=null){
    float size=7000f/25.4f,scale=size/Math.Max(logo.Width,logo.Height);
    float w=logo.Width*scale,ht=logo.Height*scale;
    g.DrawImage(logo,720-(size+w)/2,(size-ht)/2,w,ht);
   }
   int[] widths={33,82,169,102,83,115,136};
   int start=page*Limit,n=Math.Min(Limit,rows.Count-start);
   for(int r=-1;r<n;r++){
    var cells=r<0?Dane.Naglowki:rows[start+r].Pola(start+r+1);
    int x=0,y=302+(r+1)*29;
    for(int col=0;col<7;col++){
     var align=(StringAlignment)d.Wydruk[r<0?0:col+1];
     var font=r<0?bold:normal;
     bool wrap=r>=0 && (col==2||col==3||col==6) && g.MeasureString(cells[col]??"",font).Width>widths[col]-4;
     if(wrap){font=compact;format.FormatFlags=0;}
     text(cells[col],font,x+2,y,widths[col]-4,28,align);
     format.FormatFlags=StringFormatFlags.NoWrap;
     x+=widths[col];
    }
    g.DrawLine(Pens.LightGray,0,y+28,720,y+28);
   }
   if(start+n==rows.Count)text("Razem: "+Dane.Kwota(rows.Sum(w=>w.Razem)),big,0,339+n*29,720,32,right);
   text("Strona "+(page+1),normal,0,1040,720,26,center);
  }
 }
}
