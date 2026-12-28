using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using System.Drawing.Printing;
using System.Collections.Generic;
using System.Reflection;
[assembly:AssemblyTitle("Rozlicznik Organisty")]
[assembly:AssemblyVersion("1.6.2.0")]

partial class Organista:Form {
 static readonly string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Rozlicznik Organisty","Dane.xml");
 Dane d=Dane.Odczyt(path);
 const string nazwa="Rozlicznik Organisty";
 [STAThread] static void Main(){
  using(var mutex=new Mutex(true,"RozlicznikOrganistyPC_1",out bool first)){
   if(!first){Info("Program jest już uruchomiony.");return;}
   CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("pl-PL");
   CultureInfo.CurrentUICulture=CultureInfo.CurrentCulture;
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   Application.ThreadException+=(s,e)=>Info(e.Exception.Message);
   try{InitDisplay();
   Application.Run(new Organista());}catch(Exception ex){Info(ex.Message);}
  }
 }
 static Icon ProgramIcon(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Piano.ico"))
  using(var icon=new Icon(stream,SystemInformation.IconSize))return (Icon)icon.Clone();
 }
 static void Info(string msg)=>MessageBox.Show(msg,nazwa,MessageBoxButtons.OK,MessageBoxIcon.Information);
 static Label L(Control parent,string text,int y,int x=18,int w=155)=>Put(parent,new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false},x,y,w,28);
 static Button B(Control parent,string text,int x,int y,int w,Action action){
  var b=Put(parent,new RoundedButton{Text=text},x,y,w,31);
  b.Click+=(s,e)=>{try{action();}catch(Exception ex){Info(ex.Message);}};return b;
 }
 static Form Dialog(string title,int w,int h){
  var form=new Form{AutoScaleMode=AutoScaleMode.None,Text=title,Font=new Font("Segoe UI",10),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,Icon=ProgramIcon()};
  form.ClientSize=UiSize(w,h);
  form.Tag=new Size(w,h);
  form.AutoScroll=true;
  form.Shown+=(s,e)=>{
   var area=Screen.FromControl(form).WorkingArea;
   if(form.WindowState==FormWindowState.Normal && (form.Width>area.Width||form.Height>area.Height)){
    form.Size=new Size(Math.Min(area.Width,form.Width),Math.Min(area.Height,form.Height));
    form.Location=new Point(area.Left+(area.Width-form.Width)/2,area.Top+(area.Height-form.Height)/2);
   }
  };
  return form;
 }
 static void Finish(Form f,Action save,string ok="Zapisz"){
  var design=(Size)f.Tag;int w=design.Width,h=design.Height;
  f.AcceptButton=B(f,ok,w-256,h-50,118,()=>{save();f.DialogResult=DialogResult.OK;});
  f.CancelButton=B(f,"Anuluj",w-128,h-50,110,()=>f.DialogResult=DialogResult.Cancel);
 }
 void Commit(Action change){
  try{change();d.Zapis(path);}catch{d=Dane.Odczyt(path);throw;}
 }
 DataGridView grid=new DataGridView();
 Label title=new Label(),count=new Label(),total=new Label();
 Panel bar=new StripPanel();
 Panel footer=new Panel();
 Button[] buttons=new Button[6];
 int Selected=>grid.SelectedRows.Count==0?-1:grid.SelectedRows[0].Index;
 Organista(){
  Text=nazwa;Icon=ProgramIcon();
  Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;
  AutoScaleMode=AutoScaleMode.None;
  var work=Screen.PrimaryScreen.WorkingArea;
  ClientSize=new Size(Math.Min(Px(1110),work.Width-Px(24)),Math.Min(Px(650),work.Height-Px(50)));
  MinimumSize=new Size(Math.Min(Px(875),work.Width),Math.Min(Px(465),work.Height));
  var menu=new MenuStrip();
  var file=new ToolStripMenuItem(nazwa);
  file.DropDownItems.Add("O autorze",null,(s,e)=>Welcome());
  Shown+=(s,e)=>{if(!d.UkryjPowitanie)Welcome();};
  file.DropDownItems.Add(new ToolStripMenuItem("Preferencje",null,(s,e)=>Prefs(),Keys.Control|Keys.Oemcomma){ShowShortcutKeys=false});
  file.DropDownItems.Add(new ToolStripSeparator());
  file.DropDownItems.Add("Zakończ",null,(s,e)=>Close());
  menu.Items.Add(file);MainMenuStrip=menu;
  title.Dock=DockStyle.Top;title.Height=Px(38);title.Text="   Rozlicznik Organisty   —   Rejestr Mszy";title.TextAlign=ContentAlignment.MiddleLeft;
  bar.Dock=DockStyle.Top;bar.Height=Px(80);
  string[] names={"Dodaj","Edytuj","Usuń","Eksport CSV","Cennik","Wydrukuj"};
  Action[] actions={()=>Edit(-1),()=>Edit(Selected),Delete,Export,Prices,Print};
  for(int i=0;i<6;i++){
   var b=B(bar,names[i],0,0,98,actions[i]);buttons[i]=b;((RoundedButton)b).Role=ButtonRole.Tool;
   b.TextAlign=ContentAlignment.MiddleCenter;b.ImageAlign=ContentAlignment.MiddleCenter;b.TextImageRelation=TextImageRelation.ImageAboveText;
  }
  BindStrip(bar,buttons,false);
  grid.Dock=DockStyle.Fill;grid.ReadOnly=true;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.RowHeadersVisible=false;
  grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.MultiSelect=true;grid.AllowUserToResizeRows=false;
  grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;grid.EnableHeadersVisualStyles=false;
  grid.RowTemplate.Height=Px(31);grid.ColumnHeadersHeight=Px(34);grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
  int[] widths={50,110,260,150,115,158,180};
  for(int i=0;i<7;i++){
   var c=new DataGridViewTextBoxColumn{HeaderText=Dane.Naglowki[i],FillWeight=widths[i],MinimumWidth=Px(Math.Min(85,widths[i])),SortMode=DataGridViewColumnSortMode.NotSortable};

   if(i==2||i==3||i==6)c.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
   grid.Columns.Add(c);
  }
  grid.RowTemplate.MinimumHeight=Px(31);
  grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
  grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)Edit(e.RowIndex);};
  grid.SelectionChanged+=(s,e)=>{
   int n=grid.SelectedRows.Count;
   buttons[1].Enabled=n==1;
   buttons[2].Enabled=n>0;
  };
  footer.Dock=DockStyle.Bottom;footer.Height=Px(52);total.Dock=DockStyle.Right;total.Width=Px(390);
  total.TextAlign=ContentAlignment.MiddleRight;count.Dock=DockStyle.Fill;count.TextAlign=ContentAlignment.MiddleLeft;
  footer.Controls.Add(count);footer.Controls.Add(total);
  Controls.AddRange(new Control[]{grid,footer,PageBar(),bar,title,menu});
  Theme();Reload();
 }
 void Reload(int index=0){
  UpdatePages();
  grid.Rows.Clear();int n=0;
  foreach(var w in d.Biezace)grid.Rows.Add(w.Pola(++n));
  bool any=n!=0;
  buttons[1].Enabled=buttons[2].Enabled=buttons[3].Enabled=buttons[5].Enabled=any;
  if(any){index=Math.Min(n-1,index);grid.CurrentCell=grid[0,index];if(grid.IsHandleCreated)grid.FirstDisplayedScrollingRowIndex=index;}
  count.Text=any?"   Wpisy: "+n+"      Liczba Mszy: "+d.Biezace.Sum(w=>(long)w.Liczba):"   Kliknij „Dodaj”, aby wprowadzić pierwszą Mszę.";
  total.Text="Razem: "+Dane.Kwota(d.Biezace.Sum(w=>w.Razem))+"   ";
 }
 void Delete(){
  var ids=grid.SelectedRows.Cast<DataGridViewRow>().Select(r=>r.Index).OrderByDescending(i=>i).ToArray();
  if(ids.Length==0)return;
  var w=d.Biezace[ids[0]];
  string message=ids.Length==1
   ? $"Usunąć wpis z dnia {w.Data:dd.MM.yyyy}?\n{w.Rodzaj} • {w.Parafia} • {Dane.Kwota(w.Razem)}"
   : $"Usunąć zaznaczone wpisy?\nLiczba wpisów: {ids.Length}\nŁączna kwota: {Dane.Kwota(ids.Sum(i=>d.Biezace[i].Razem))}";
  if(MessageBox.Show(this,message,nazwa,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  Commit(()=>d.UsunWpisy(ids));
  Reload(ids.Last());
  grid.ClearSelection();
 }
 void Export(){
  using(var s=new SaveFileDialog{Filter="Plik CSV|*.csv",FileName=FileTitle()+".csv"})
   if(s.ShowDialog(this)==DialogResult.OK)File.WriteAllLines(s.FileName,d.Csv(),new UTF8Encoding(true));
 }
 static DateTimePicker DateBox(Form f,DateTime value,int x,int y)=>Put(f,new DateTimePicker{Value=value,Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",CalendarFont=new Font("Segoe UI",14)},x,y,175,29);
 void Edit(int i){
  if(i < -1 || i>=d.Biezace.Count)return;
  var old=i<0?null:d.Biezace[i];
  using(var f=Dialog(i<0?"Dodaj Mszę":"Edytuj wpis",650,445)){
   string[] labels={"Data","Rodzaj Mszy","Parafia","Liczba Mszy","Za jedną Mszę (zł)","Razem","Uwagi"};
   for(int j=0;j<labels.Length;j++)L(f,labels[j],20+j*43);
   var date=DateBox(f,old?.Data??DateTime.Today,180,20);
   var kind=Put(f,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=Px(480)},180,63,400,30);
   kind.Items.AddRange(d.Cennik.ToArray());
   kind.SelectedIndex=Math.Max(0,d.Cennik.FindIndex(r=>r.Nazwa==old?.Rodzaj));
   var parish=Put(f,new ComboBox(),180,106,351,30);parish.Items.AddRange(d.Parafie);
   parish.Text=old?.Parafia??d.Parafie[d.Domyslna];
   B(f,"Edytuj",538,104,93,()=>{
    int k=Array.IndexOf(d.Parafie,parish.Text),initial=d.Domyslna;string current=parish.Text;
    if(Parishes(f)){parish.Items.Clear();parish.Items.AddRange(d.Parafie);
     parish.Text=old!=null?current:initial!=d.Domyslna?d.Parafie[d.Domyslna]:k<0?current:d.Parafie[k];}
   });
   var qty=Put(f,new NumericUpDown{Minimum=1,Maximum=9999,Value=old?.Liczba??1},180,149,128,30);
   var price=Put(f,new TextBox(),180,192,210,31);
   var sum=L(f,"",235,180,450);sum.Font=new Font("Segoe UI",11,FontStyle.Bold);sum.ForeColor=Color.DarkBlue;
   var note=Put(f,new TextBox{Text=old?.Uwagi??"",Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical},180,278,450,93);
   Action calc=()=>{try{var v=Dane.Cena(price.Text);sum.Text=v.HasValue?$"{qty.Value} × {Dane.Kwota(v.Value)} = {Dane.Kwota(v.Value*qty.Value)}":"—";}catch{sum.Text="—";}};
   qty.ValueChanged+=(s,e)=>calc();price.TextChanged+=(s,e)=>calc();
   kind.SelectedIndexChanged+=(s,e)=>price.Text=((Stawka)kind.SelectedItem).Cena?.ToString("0.00")??"";
   price.Text=(old?.Stawka??((Stawka)kind.SelectedItem).Cena)?.ToString("0.00")??"";
   calc();
   B(f,"+",585,61,46,()=>{
    var r=NewRate(f);if(r!=null){kind.Items.Add(r);kind.SelectedItem=r;}
   });
   Finish(f,()=>{
    var v=Dane.Cena(price.Text);
    if(!v.HasValue||string.IsNullOrWhiteSpace(parish.Text)||string.IsNullOrWhiteSpace(qty.Text))throw new Exception("Uzupełnij parafię, liczbę Mszy i stawkę.");
    var row=new Wpis{Data=date.Value.Date,Rodzaj=kind.Text,Parafia=parish.Text.Trim(),Stawka=v.Value,Liczba=(int)qty.Value,Uwagi=note.Text.Trim()};
    Commit(()=>{if(i<0)d.Biezace.Insert(0,row);else d.Biezace[i]=row;});
   });
   if(f.ShowDialog(this)==DialogResult.OK)Reload(Math.Max(i,0));
  }
 }
 Stawka NewRate(Form owner){
  using(var f=Dialog("Nowy rodzaj Mszy",575,180)){
   L(f,"Rodzaj Mszy",20);L(f,"Za jedną Mszę (zł)",67);
   var name=Put(f,new TextBox(),180,20,374,30);
   var price=Put(f,new TextBox(),180,67,210,30);
   Stawka value=null;
   Finish(f,()=>{
    string key=name.Text.Trim();
    if(key==""||d.Cennik.Any(x=>string.Equals(x.Nazwa,key,StringComparison.CurrentCultureIgnoreCase)))throw new Exception("Wpisz nową, niepowtarzającą się nazwę.");
    value=new Stawka{Nazwa=key,Cena=Dane.Cena(price.Text)};
    Commit(()=>d.Cennik.Add(value));
   },"Dodaj");
   return f.ShowDialog(owner)==DialogResult.OK?value:null;
  }
 }
 void Prices(){
  using(var f=Dialog("Cennik Mszy",580,528)){
   L(f,"Stawki za jedną Mszę (zł). Zmiany dotyczą nowych wpisów.",12,16,550);
   var list=Put(f,new Panel{AutoScroll=true},14,55,550,402);
   var boxes=new List<TextBox>();
   foreach(var rate in d.Cennik){
    int y=boxes.Count*40+2;
    L(list,rate.Nazwa,y,4,383);
    boxes.Add(Put(list,new TextBox{Text=rate.Cena?.ToString("0.00")??"",TextAlign=HorizontalAlignment.Right},394,y,115,29));
   }
   Finish(f,()=>{
    var prices=boxes.Select(b=>Dane.Cena(b.Text)).ToArray();
    Commit(()=>{for(int j=0;j<prices.Length;j++)d.Cennik[j].Cena=prices[j];});
   });
   f.ShowDialog(this);
  }
 }
 bool Parishes(Form owner){
  using(var f=Dialog("Edytuj parafie",535,227)){
   var fields=new TextBox[3];var radios=new RadioButton[3];
   for(int i=0;i<3;i++){
    fields[i]=Put(f,new TextBox{Text=d.Parafie[i]},20,20+46*i,349,30);
    radios[i]=Put(f,new RadioButton{Text="Domyślna",Checked=i==d.Domyslna},381,20+46*i,135,28);
   }
   Finish(f,()=>{
    var names=fields.Select(x=>x.Text.Trim()).ToArray();
    if(names.Contains("")||names.Distinct(StringComparer.CurrentCultureIgnoreCase).Count()!=3)throw new Exception("Podaj trzy różne nazwy parafii.");
    Commit(()=>{d.Parafie=names;d.Domyslna=Array.FindIndex(radios,x=>x.Checked);});
   });
   return f.ShowDialog(owner)==DialogResult.OK;
  }
 }
 static Image ReadLogo(string data){
  if(string.IsNullOrEmpty(data))return null;
  using(var stream=new MemoryStream(Convert.FromBase64String(data)))
  using(var image=Image.FromStream(stream))return new Bitmap(image);
 }
 static Color[] Palette(int t){
  string[] palettes={
   "C0C0C0 000080 C0C0C0 111111 000080 FFFFFF",
   "D4D0C8 075897 E8E6DF 161616 003887 FFFFFF",
   "EDEBDB 0840AD F7F6EE 162849 0840AD FFFFFF",
   "E8EFFA 1564B4 FFFFFF 192940 005FB8 FFFFFF",
   "171B27 513A90 30374C F2F1FF C3ACFF 202534",
   "E0EDE4 145542 F6FFF8 143D31 126448 F9FFFA",
   "EFE1C5 60271C FFF8E6 4A2E19 822F19 FFFAEC",
   "000076 000000 0000A8 55FFFF FFFF55 000066"};
  return palettes[t].Split(' ').Select(s=>ColorTranslator.FromHtml("#"+s)).ToArray();
 }
 void Theme(int index=-1){
  int t=index<0?d.Motyw:index;
  var c=Palette(t);
  string face=t==7?"Consolas":t==6?"Georgia":t<2?"Tahoma":"Segoe UI";
  BackColor=c[0];title.BackColor=c[1];title.ForeColor=t==7?c[3]:Color.White;
  title.Font=new Font(face,13,FontStyle.Bold);count.ForeColor=c[3];total.ForeColor=c[4];total.Font=new Font(face,15,FontStyle.Bold);
  grid.BackgroundColor=c[5];grid.GridColor=t==7?Color.Teal:t==4?Color.DimGray:Color.LightGray;
  grid.DefaultCellStyle.BackColor=c[5];grid.DefaultCellStyle.ForeColor=c[3];grid.DefaultCellStyle.Font=new Font(face,10);
  grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(7,91,187);grid.DefaultCellStyle.SelectionForeColor=Color.White;
  grid.ColumnHeadersDefaultCellStyle.BackColor=c[2];grid.ColumnHeadersDefaultCellStyle.ForeColor=c[3];grid.ColumnHeadersDefaultCellStyle.Font=new Font(face,9,FontStyle.Bold);
  grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=c[2];
  grid.ColumnHeadersDefaultCellStyle.SelectionForeColor=c[3];
  var align=new[]{DataGridViewContentAlignment.MiddleLeft,DataGridViewContentAlignment.MiddleCenter,DataGridViewContentAlignment.MiddleRight};
  grid.ColumnHeadersDefaultCellStyle.Alignment=align[d.Tabela[0]];
  for(int j=0;j<7;j++)grid.Columns[j].DefaultCellStyle.Alignment=align[d.Tabela[j+1]];
  pageNumber.ForeColor=c[3];
  foreach(RoundedButton b in pageList.Parent.Controls.OfType<RoundedButton>()){
   b.BackColor=b==pageList?c[5]:c[2]==c[0]?ControlPaint.Light(c[2],.22f):c[2];b.ForeColor=c[3];b.Accent=c[4];
   b.Font=new Font(face,9.5f,b==pageList?FontStyle.Bold:FontStyle.Regular);
   b.Invalidate();
  }
  for(int j=0;j<6;j++){
   var b=(RoundedButton)buttons[j];b.Accent=c[4];
   b.BackColor=c[2]==c[0]?ControlPaint.Light(c[2],.22f):c[2];b.ForeColor=c[3];b.Font=new Font(face,9.25f,FontStyle.Regular);
   var old=b.Image;
   b.Image=ToolIcon(t,j);
   b.Invalidate();
   old?.Dispose();
  }
 }
}
