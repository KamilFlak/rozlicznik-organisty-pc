using System.Drawing.Drawing2D;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
partial class Organista {
 static readonly string[] Intro = {"Cześć! Mam na imię Kamil i jestem twórcą tej aplikacji.",
"Sam jestem organistą i doskonale wiem, jak czasami trudno zapanować nad wszystkimi Mszami Świętymi, uroczystościami i związanymi z nimi rozliczeniami. Dlatego postanowiłem stworzyć program, który ułatwi nam codzienną pracę.",
"Rozlicznik Organisty powstał z myślą o organistach, którzy cenią sobie porządek, wygodę i prostotę.",
"Dzięki aplikacji możesz między innymi",
"Prowadzić rejestr zagranych Mszy Świętych i uroczystości.",
"Tworzyć własny cennik wynagrodzeń.",
"Prowadzić oddzielne rozliczenia dla różnych parafii.",
"Automatycznie obliczać należne wynagrodzenie.",
"Przygotowywać przejrzyste rozliczenia do wydruku lub zapisania w PDF.",
"Mam nadzieję, że aplikacja okaże się dla Ciebie pomocna i sprawi, że mniej czasu poświęcisz na rozliczenia, a więcej na to, co naprawdę ważne – muzykę!",
"Podoba Ci się aplikacja? Wrzuć coś na tacę! 😊",
"Jeżeli aplikacja przypadła Ci do gustu i chcesz docenić czas oraz pracę, które włożyłem w jej stworzenie, możesz dobrowolnie dorzucić małe co nieco do symbolicznej tacy. Każde wsparcie będzie dla mnie ogromną motywacją do dalszego rozwijania programu i dodawania nowych funkcji.",
"Numer konta",
"78 1140 2004 0000 3102 7857 1949",
"BLIK na telefon",
"+48 664 149 842",
"Pamiętaj, aby w tytule przelewu wpisać np.: „darowizna na pizzę”. 😊",
"Z góry serdecznie dziękuję za każde wsparcie!"};
 // A small vector smile keeps both greetings in colour even with monochrome GDI fonts.
 sealed class Smile:Control {
  public Smile(){DoubleBuffered=true;AccessibleName="Uśmiech";TabStop=false;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.ScaleTransform(Width/32f,Height/32f);
   using(var gold=new LinearGradientBrush(new Rectangle(0,0,32,32),Color.FromArgb(255,230,102),Color.FromArgb(255,169,32),90f))
   using(var blush=new SolidBrush(Color.FromArgb(245,128,71)))
   using(var pen=new Pen(Color.FromArgb(104,53,19),2.1f)){
    pen.StartCap=pen.EndCap=LineCap.Round;
    g.FillEllipse(gold,1,1,30,30);
    g.FillEllipse(blush,4,16,6,4);g.FillEllipse(blush,22,16,6,4);
    g.DrawArc(pen,7,10,6,7,195,150);g.DrawArc(pen,19,10,6,7,195,150);
    g.DrawArc(pen,9,12,14,12,20,140);
   }
  }
 }
 static void WelcomeCorners(Control c){
  int d=Px(24),x=c.Width-d,y=c.Height-d;
  using(var path=new GraphicsPath()){
   path.AddArc(0,0,d,d,180,90);path.AddArc(x,0,d,d,270,90);
   path.AddArc(x,y,d,d,0,90);path.AddArc(0,y,d,d,90,90);
   path.CloseFigure();c.Region=new Region(path);
  }
 }
 void Welcome(){
  using(var f=Dialog("WITAJ DROGI ORGANISTO !!",820,780))
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Kamil.png"))
  using(var photo=Image.FromStream(stream))
  using(var heading=new Font("Segoe UI",15,FontStyle.Bold))
  using(var lead=new Font("Segoe UI",12,FontStyle.Bold))
  using(var bold=new Font("Segoe UI",10,FontStyle.Bold)){
   var blue=Color.FromArgb(15,56,122);
   var ink=Color.FromArgb(30,44,63);
   var work=Screen.FromControl(this).WorkingArea;
   f.AutoScroll=false;
   f.ClientSize=new Size(Math.Min(Px(820),work.Width-Px(24)),Math.Min(Px(780),work.Height-Px(65)));
   int w=f.ClientSize.Width,h=f.ClientSize.Height;
   bool narrow=w<Px(680);
   int top=Px(54),bottom=Px(w<Px(580)?100:64);
   f.BackColor=Color.FromArgb(245,247,251);
   f.Controls.Add(new Label{Text=f.Text,Font=heading,ForeColor=Color.White,BackColor=blue,
    TextAlign=ContentAlignment.MiddleCenter,Bounds=new Rectangle(0,0,w,top)});
   var panel=new Panel{AutoScroll=true,BackColor=Color.White,Bounds=new Rectangle(0,top,w,h-top-bottom)};
   f.Controls.Add(panel);
   int margin=Px(22),right=w-SystemInformation.VerticalScrollBarWidth-margin;
   int pw=Px(narrow?106:160),ph=(int)Math.Round(pw*720.0/548);
   var portrait=new PictureBox{Image=photo,SizeMode=PictureBoxSizeMode.Zoom,Bounds=new Rectangle(margin,margin,pw,ph)};
   panel.Controls.Add(portrait);WelcomeCorners(portrait);
   int capX=narrow?margin+pw+Px(12):margin,capY=narrow?margin+Px(26):portrait.Bottom+Px(8);
   int capW=narrow?right-capX:pw;
   panel.Controls.Add(new Label{Text="Kamil",Font=heading,ForeColor=blue,TextAlign=ContentAlignment.MiddleCenter,
    Bounds=new Rectangle(capX,capY,capW,Px(32))});
   panel.Controls.Add(new Label{Text="Autor Rozlicznika\nOrganisty",ForeColor=ink,TextAlign=ContentAlignment.TopCenter,
    Bounds=new Rectangle(capX,capY+Px(34),capW,Px(56))});
   int Line(Control parent,string text,int x,int y,int width,Font font,Color color){
    bool smile=text.EndsWith("😊",StringComparison.Ordinal);
    int icon=smile?Px(24):0;
    var label=new Label{UseMnemonic=false,AutoSize=true,MaximumSize=new Size(width-icon,0),
     Text=smile?text.Replace("😊","").TrimEnd():text,Location=new Point(x,y),Font=font,ForeColor=color};
    parent.Controls.Add(label);
    var size=label.GetPreferredSize(new Size(width-icon,0));
    if(smile)parent.Controls.Add(new Smile{Bounds=new Rectangle(x+size.Width+Px(2),y+Math.Max(0,(size.Height-Px(22))/2),Px(22),Px(22))});
    return y+Math.Max(size.Height,icon);
   }
   int left=narrow?margin:portrait.Right+Px(24),pos=narrow?portrait.Bottom+Px(16):margin;
   for(int j=0;j<10;j++){
    bool bullet=j>=4&&j<=8;
    if(bullet)Line(panel,"•",left,pos,Px(18),bold,blue);
    int x=left+(bullet?Px(18):0);
    pos=Line(panel,Intro[j],x,pos,right-x,j==0?lead:j==3?bold:f.Font,j==0||j==3?blue:ink)+Px(bullet?3:8);
   }
   var card=new Panel{BackColor=Color.FromArgb(255,246,227),Width=right-margin,
    Location=new Point(margin,Math.Max(pos,capY+Px(90))+Px(8))};
   int inset=Px(16),cw=card.Width-2*inset;
   int y1=Line(card,Intro[10],inset,inset,cw,lead,blue)+Px(6);
   y1=Line(card,Intro[11],inset,y1,cw,f.Font,ink)+Px(10);
   foreach(int j in new[]{12,14}){
    int split=cw<Px(480)?0:Px(148);
    int end=Line(card,Intro[j],inset,y1,split==0?cw:split,bold,ink);
    y1=Math.Max(end,Line(card,Intro[j+1],inset+split,split==0?end:y1,cw-split,bold,ink))+Px(5);
   }
   y1=Line(card,Intro[16],inset,y1+Px(3),cw,bold,blue)+Px(6);
   card.Height=Line(card,Intro[17],inset,y1,cw,f.Font,ink)+inset;
   panel.Controls.Add(card);WelcomeCorners(card);
   panel.AutoScrollMinSize=new Size(0,card.Bottom+margin);
   var hide=new CheckBox{Text="Nie pokazuj tego okna ponownie",Checked=d.UkryjPowitanie,
    Bounds=new Rectangle(margin,h-bottom+Px(13),w-margin-(bottom==Px(64)?Px(250):margin),Px(34))};
   f.Controls.Add(hide);
   var next=new Button{Text="Przejdź do programu",BackColor=blue,ForeColor=Color.White,Font=bold,
    FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK,Bounds=new Rectangle(w-margin-Px(220),h-Px(50),Px(220),Px(36))};
   next.FlatAppearance.BorderSize=0;
   f.Controls.Add(next);f.AcceptButton=next;
   f.ShowDialog(this);
   if(hide.Checked!=d.UkryjPowitanie)Commit(()=>d.UkryjPowitanie=hide.Checked);
  }
 }
}
