using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Organista {
 Label pageNumber;
 RoundedButton pageList;
 Button previous,next;
 string FileTitle(){
  var clean=new string(d.Nazwa(d.Aktywna).Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'-':c).ToArray()).Trim(' ','.');
  return clean.Length==0?"Rozliczenie":clean;
 }
 static void BindStrip(Panel strip,Control[] controls,bool pages){
  Action arrange=()=>{
   var cells=Paski.Uklad(strip.ClientSize.Width,scale,pages);
   strip.SuspendLayout();
   for(int i=0;i<cells.Length;i++)controls[i].Bounds=cells[i];
   strip.ResumeLayout(false);
  };
  strip.ClientSizeChanged+=(s,e)=>arrange();
  arrange();
 }
 Panel PageBar(){
  var strip=new StripPanel{Dock=DockStyle.Top,Height=Px(44)};
  pageNumber=L(strip,"",0,0,120);
  pageNumber.TextAlign=ContentAlignment.MiddleCenter;
  pageNumber.AutoEllipsis=true;
  previous=B(strip,"",0,0,38,()=>ChangePage(d.Aktywna-1));
  previous.AccessibleName="Poprzednia strona";
  ((RoundedButton)previous).Role=ButtonRole.Previous;
  pageList=(RoundedButton)B(strip,"",0,0,308,ShowPages);
  pageList.Role=ButtonRole.List;
  pageList.AccessibleRole=AccessibleRole.ButtonDropDown;
  pageList.KeyDown+=(s,e)=>{
   if(e.KeyCode==Keys.Down||e.KeyCode==Keys.F4){e.SuppressKeyPress=true;ShowPages();}
   else if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){
    e.SuppressKeyPress=true;ChangePage(d.Aktywna+(e.KeyCode==Keys.Left?-1:1));
   }
  };
  next=B(strip,"",0,0,38,()=>ChangePage(d.Aktywna+1));
  next.AccessibleName="Następna strona";
  ((RoundedButton)next).Role=ButtonRole.Next;
  var add=(RoundedButton)B(strip,"Nowa strona",0,0,145,()=>NamePage(true));
  add.Role=ButtonRole.New;
  var rename=(RoundedButton)B(strip,"Zmień nazwę",0,0,145,()=>NamePage(false));
  rename.Role=ButtonRole.Rename;
  BindStrip(strip,new Control[]{pageNumber,previous,pageList,next,add,rename},true);
  return strip;
 }
 void ShowPages(){
  var menu=new ContextMenuStrip{Font=pageList.Font,ShowCheckMargin=true,ShowImageMargin=false};
  menu.MinimumSize=new Size(pageList.Width,0);
  for(int i=0;i<d.IleStron;i++){
   int index=i;
   var item=new ToolStripMenuItem(d.Nazwa(i).Replace("&","&&")){Checked=i==d.Aktywna};
   item.Click+=(s,e)=>ChangePage(index);
   menu.Items.Add(item);
  }
  menu.Closed+=(s,e)=>BeginInvoke(new Action(menu.Dispose));
  menu.Show(pageList,new Point(0,pageList.Height));
 }
 void UpdatePages(){
  pageList.Text=d.Nazwa(d.Aktywna);
  pageList.AccessibleName="Wybierz rozliczenie: "+pageList.Text;
  previous.Enabled=d.Aktywna>0;next.Enabled=d.Aktywna+1<d.IleStron;
  pageNumber.Text=$"Strona {d.Aktywna+1} z {d.IleStron}";
 }
 void ChangePage(int n){
  if(n<0||n>=d.IleStron||n==d.Aktywna)return;
  try{Commit(()=>d.Aktywna=n);Reload();}
  catch(Exception e){UpdatePages();Info(e.Message);}
 }
 void NamePage(bool add){
  using(var f=Dialog(add?"Nowa strona rozliczeń":"Zmień nazwę strony",465,158)){
   L(f,add?"Nowa tabela będzie pusta. Pozostałe wpisy zostaną zachowane.":"Nazwa strony",12,16,440).Font=new Font("Segoe UI",9);
   var name=Put(f,new TextBox{MaxLength=80,Text=add?"Rozliczenie "+(d.IleStron+1):d.Nazwa(d.Aktywna)},17,55,428,30);
   Finish(f,()=>Commit(()=>d.Nazwij(name.Text,add)),add?"Utwórz":"Zapisz");
   if(f.ShowDialog(this)==DialogResult.OK)Reload();
  }
 }
 void Prefs(){
  using(var f=Dialog("Preferencje",746,555)){
   var side=Put(f,new Panel{BackColor=Color.FromArgb(233,237,243)},0,0,215,555);
   string[] names={"Organista","Logo na wydruku","Motywy kolorystyczne","Wyrównanie tekstu"};
   var panes=new Panel[4];var tabs=new Button[4];
   Action<int> select=n=>{
    for(int j=0;j<4;j++){
     panes[j].Visible=j==n;
     tabs[j].BackColor=j==n?Color.FromArgb(23,103,206):side.BackColor;
     tabs[j].ForeColor=j==n?Color.White:Color.FromArgb(22,40,73);
    }
   };
   for(int i=0;i<4;i++){
    int n=i;
    panes[i]=Put(f,new Panel{BackColor=Color.White},215,0,531,490);
    L(panes[i],names[i],16,22,485).Font=new Font("Segoe UI",14,FontStyle.Bold);
    var b=tabs[i]=B(side,"  "+names[i],8,17+i*48,199,()=>select(n));
    b.Height=Px(42);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.TextAlign=ContentAlignment.MiddleLeft;
   }
   var person=panes[0];
   L(person,"Dane pojawią się w nagłówku rozliczenia.",65,22,480);
   L(person,"Imię",115,22,118);L(person,"Nazwisko",162,22,118);
   var first=Put(person,new TextBox{Text=d.Imie,AccessibleName="Imię"},155,115,344,30);
   var last=Put(person,new TextBox{Text=d.Nazwisko,AccessibleName="Nazwisko"},155,162,344,30);
   var images=panes[1];
   L(images,"Logo na każdej stronie zajmuje pole 7 × 7 cm.",65,22,480);
   string logo=d.Logo;
   var pic=Put(images,new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,BorderStyle=BorderStyle.FixedSingle,Image=ReadLogo(logo)},22,120,168,168);
   var show=Put(images,new CheckBox{Text="Pokaż na wydruku",Checked=d.PokazLogo,Enabled=pic.Image!=null},210,189,260,32);
   var remove=B(images,"Usuń",372,129,103,()=>{pic.Image?.Dispose();pic.Image=null;logo="";show.Checked=false;show.Enabled=false;});
   remove.Enabled=pic.Image!=null;remove.Click+=(s,e)=>remove.Enabled=pic.Image!=null;
   B(images,"Wybierz logo…",210,129,150,()=>{
    using(var file=new OpenFileDialog{Filter="Obrazy|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff"}){
     if(file.ShowDialog(f)!=DialogResult.OK)return;
     using(var img=Image.FromFile(file.FileName))
     using(var buf=new MemoryStream()){
      double k=Math.Min(1,1400.0/Math.Max(img.Width,img.Height));
      using(var small=new Bitmap(img,Math.Max(1,(int)(img.Width*k)),Math.Max(1,(int)(img.Height*k))))small.Save(buf,System.Drawing.Imaging.ImageFormat.Png);
      logo=Convert.ToBase64String(buf.ToArray());
     }
     pic.Image?.Dispose();pic.Image=ReadLogo(logo);show.Enabled=remove.Enabled=show.Checked=true;
    }
   });
   string[] themes={"Windows 95","Windows 98","Windows XP","Windows 11","Nowoczesny · Grafit","Leśna zieleń","Pergamin","DOS"};
   L(panes[2],"Wybierz motyw, by zobaczyć podgląd w głównym oknie.",62,22,480);
   var radios=new RadioButton[themes.Length];
   for(int j=0;j<themes.Length;j++){
    int choice=j;
    var radio=radios[j]=Put(panes[2],new RadioButton{Text=themes[j],Checked=d.Motyw==j},24,106+j*44,260,32);
    radio.CheckedChanged+=(s,e)=>{if(radio.Checked){Theme(choice);Refresh();}};
    var colors=Palette(choice);
    int column=0;
    foreach(int colorIndex in new[]{1,0,2,4}){
     var sample=Put(panes[2],new Panel{BackColor=colors[colorIndex],Cursor=Cursors.Hand},304+column*49,109+j*44,43,26);
     sample.Paint+=(s,e)=>ControlPaint.DrawBorder(e.Graphics,sample.ClientRectangle,ControlPaint.Dark(sample.BackColor,.12f),ButtonBorderStyle.Solid);
     sample.Click+=(s,e)=>{radio.Checked=true;radio.Focus();};
     column++;
    }
   }
   var align=panes[3];
   L(align,"Kolumna",54);L(align,"Tabela",54,190);L(align,"Wydruk",54,355);
   var menus=new ComboBox[2,8];
   for(int i=0;i<8;i++){
    int y=90+37*i;
    L(align,i==0?"Nagłówki":Dane.Naglowki[i-1],y);
    for(int mode=0;mode<2;mode++){
     var m=menus[mode,i]=Put(align,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},182+mode*165,y,155,28);
     m.Items.AddRange(new[]{"Do lewej","Na środku","Do prawej"});
     m.SelectedIndex=(mode==0?d.Tabela:d.Wydruk)[i];
    }
   }
   L(align,"Wydruk obejmuje też podgląd, PDF i JPG.",392,18,484);
   B(align,"Kopiuj z tabeli na wydruk",18,436,240,()=>{for(int j=0;j<8;j++)menus[1,j].SelectedIndex=menus[0,j].SelectedIndex;});
   B(align,"Przywróć domyślne",271,436,228,()=>{for(int j=0;j<8;j++)for(int k=0;k<2;k++)menus[k,j].SelectedIndex=Dane.Domyslne(k==1)[j];});
   select(0);
   Finish(f,()=>Commit(()=>{
    d.Imie=first.Text.Trim();d.Nazwisko=last.Text.Trim();d.Logo=logo;d.PokazLogo=show.Checked;
    d.Motyw=Array.FindIndex(radios,r=>r.Checked);
    for(int j=0;j<8;j++){d.Tabela[j]=menus[0,j].SelectedIndex;d.Wydruk[j]=menus[1,j].SelectedIndex;}
   }));
   // Keep the main toolbar visible while previewing a theme when space permits.
   f.Shown+=(s,e)=>{
    var area=Screen.FromControl(this).WorkingArea;
    int y=Math.Min(area.Bottom-f.Height,bar.PointToScreen(new Point(0,bar.Height)).Y+Px(6));
    if(y>f.Top)f.Top=y;
   };
   try{f.ShowDialog(this);}
   finally{pic.Image?.Dispose();Theme();Refresh();}
  }
 }
}
