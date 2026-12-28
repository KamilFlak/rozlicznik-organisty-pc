using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

partial class Organista {
 // Coordinates in the forms are specified at 96 dpi. Scale once, including
 // the contents of hidden preference panels and dynamically added rows.
 static float scale=1;
 static int Px(int units)=>(int)Math.Round(units*scale);
 static Size UiSize(int width,int height)=>new Size(Px(width),Px(height));
 static void InitDisplay(){
  using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
 }
 static T Put<T>(Control parent,T c,int x,int y,int w,int h) where T:Control{
  int left=Px(x),top=Px(y),width=Px(w),height=Px(h);
  c.Font=parent.Font;
  c.Margin=new Padding(Px(3));
  if(c is TextBox text){
   // Use one native editing surface for both the border and the caret.
   text.BorderStyle=BorderStyle.FixedSingle;
   text.BackColor=SystemColors.Window;
   text.ForeColor=SystemColors.WindowText;
   text.AutoSize=!text.Multiline;
   parent.Controls.Add(text);
   int actual=text.Multiline ? height : text.PreferredHeight;
   text.SetBounds(left,top+Math.Max(0,(height-actual)/2),width,actual);
   return c;
  }
  c.SetBounds(left,top,width,height);
  parent.Controls.Add(c);
  if(c is ComboBox || c is DateTimePicker || c is NumericUpDown){
   c.Top=top+Math.Max(0,(height-c.Height)/2);
   if(c is ComboBox list){
    list.IntegralHeight=true;
    list.MaxDropDownItems=12;
    list.DropDown+=(s,e)=>{
     int needed=list.Width;
     foreach(var item in list.Items)
      needed=Math.Max(needed,TextRenderer.MeasureText(list.GetItemText(item),list.Font).Width+SystemInformation.VerticalScrollBarWidth+Px(18));
     list.DropDownWidth=Math.Min(needed,Screen.FromControl(list).WorkingArea.Width);
    };
   }
  }
  return c;
 }

 static readonly Lazy<Bitmap> atlas=new Lazy<Bitmap>(()=>{
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Ikony.png"))
  using(var png=new Bitmap(stream))return new Bitmap(png);
 });
 static Bitmap ToolIcon(int theme,int command){
  var source=atlas.Value;
  int tile=source.Width/6;
  using(var icon=source.Clone(new Rectangle(command*tile,theme*tile,tile,tile),source.PixelFormat)){
   int side=Px(34);
   var result=new Bitmap(side,side);
   using(var g=Graphics.FromImage(result)){
    g.InterpolationMode=theme==0||theme==1?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    g.DrawImage(icon,new Rectangle(0,0,side,side),0,0,tile,tile,GraphicsUnit.Pixel);
   }
   return result;
  }
 }
}

partial class Organista {
 sealed class StripPanel:Panel {
  public StripPanel(){DoubleBuffered=true;ResizeRedraw=true;}
 }
 enum ButtonRole {Normal,Tool,Previous,List,Next,New,Rename}
 sealed class RoundedButton:Button {
  public ButtonRole Role;
  public Color Accent=Color.RoyalBlue;
  static Color Mix(Color a,Color b,float t){
   return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
  }
  static GraphicsPath Outline(float x,float y,float width,float height,float r){
   var p=new GraphicsPath();
   float d=Math.Min(2*r,Math.Min(width,height));
   p.AddArc(x,y,d,d,180,90);p.AddArc(x+width-d,y,d,d,270,90);
   p.AddArc(x+width-d,y+height-d,d,d,0,90);p.AddArc(x,y+height-d,d,d,90,90);
   p.CloseFigure();
   return p;
  }
  protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
  protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);held=false;Invalidate();}
  protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);held=false;hover=false;Invalidate();}
  bool hover,held;
  public RoundedButton(){
   FlatStyle=FlatStyle.Flat;
   BackColor=Color.FromArgb(224,233,245);
   UseVisualStyleBackColor=false;
   SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);held=e.Button==MouseButtons.Left;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);held=false;Invalidate();}
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);held=false;Invalidate();}
  protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Space){held=true;Invalidate();}}
  protected override void OnKeyUp(KeyEventArgs e){base.OnKeyUp(e);held=false;Invalidate();}
  void PaintStripButton(Graphics g){
   bool tool=Role==ButtonRole.Tool,pressed=Enabled&&held,hot=Enabled&&hover;
   bool focus=Focused&&ShowFocusCues;
   bool active=hot||focus||pressed;
   Color surface=Mix(BackColor,Accent,pressed?.20f:hot?.10f:0);
   Color ink=Enabled?ForeColor:Mix(BackColor,ForeColor,.48f);
   PaintFlat(g,surface,active?Accent:surface,active);
   int cy=Height/2,cx=Width/2;
   var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
   var text=new Rectangle(Px(5),cy-Font.Height/2,Width-Px(10),Font.Height+1);
   if(tool){
    if(Image!=null){
     int top=cy-(Image.Height+Font.Height+Px(3))/2;
     int x=(Width-Image.Width)/2;
     if(Enabled)g.DrawImageUnscaled(Image,x,top);
     else {
      using(var attr=new System.Drawing.Imaging.ImageAttributes()){
       var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=.44f;
       attr.SetColorMatrix(matrix);
       g.DrawImage(Image,new Rectangle(x,top,Image.Width,Image.Height),0,0,Image.Width,Image.Height,GraphicsUnit.Pixel,attr);
      }
     }
     text.Y=top+Image.Height+Px(3);
    }
    TextRenderer.DrawText(g,Text,Font,text,ink,flags|TextFormatFlags.HorizontalCenter);
    return;
   }
   using(var pen=new Pen(Enabled?Accent:ink,1.8f*scale)){
    pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
    if(Role==ButtonRole.Previous||Role==ButtonRole.Next){
     int offset=Role==ButtonRole.Previous?Px(3):-Px(3);
     g.DrawLines(pen,new[]{new Point(cx+offset,cy-Px(5)),new Point(cx-offset,cy),new Point(cx+offset,cy+Px(5))});
     return;
    }
    if(Role==ButtonRole.List){
     int arrow=Width-Px(18);
     g.DrawLines(pen,new[]{new Point(arrow-Px(4),cy-Px(2)),new Point(arrow,cy+Px(2)),new Point(arrow+Px(4),cy-Px(2))});
     text.X=Px(13);text.Width=Math.Max(1,Width-Px(48));
    }else{
     int length=TextRenderer.MeasureText(g,Text,Font,Size.Empty,flags).Width;
     int x=Math.Max(Px(13),cx-(length+Px(23))/2+Px(7));
     if(Role==ButtonRole.New){
      g.DrawLine(pen,x-Px(6),cy,x+Px(6),cy);g.DrawLine(pen,x,cy-Px(6),x,cy+Px(6));
     }else{
      g.DrawPolygon(pen,new[]{new Point(x-Px(6),cy+Px(6)),new Point(x-Px(5),cy+Px(2)),new Point(x+Px(4),cy-Px(7)),new Point(x+Px(7),cy-Px(4)),new Point(x-Px(2),cy+Px(5))});
     }
     text.X=x+Px(15);text.Width=Math.Max(1,Width-text.X-Px(6));
    }
   }
   TextRenderer.DrawText(g,Text,Font,text,ink,flags|TextFormatFlags.Left);
  }
  void PaintFlat(Graphics g,Color surface,Color outline,bool highlighted){
   int inset=highlighted?Px(1):0;
   if(Width<=2*inset||Height<=2*inset)return;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   using(var shape=Outline(0,0,Width,Height,Px(5)))
   using(var brush=new SolidBrush(outline))g.FillPath(brush,shape);
   if(highlighted){
    using(var inner=Outline(inset,inset,Width-2*inset,Height-2*inset,Px(5)-inset))
    using(var brush=new SolidBrush(surface))g.FillPath(brush,inner);
   }
   g.PixelOffsetMode=PixelOffsetMode.Default;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;
   g.Clear(Parent?.BackColor??SystemColors.Control);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   if(Role!=ButtonRole.Normal){PaintStripButton(g);return;}
   bool active=Enabled&&(hover||held||Focused);
   var fill=Mix(BackColor,Accent,held?.18f:hover?.09f:0);
   PaintFlat(g,fill,active?Accent:fill,active);
   var rect=Rectangle.Inflate(ClientRectangle,-Px(4),0);
   var align=TextAlign==ContentAlignment.MiddleLeft?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter;
   TextRenderer.DrawText(g,Text,Font,rect,Enabled?ForeColor:SystemColors.GrayText,
    align|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-Px(4),-Px(4)),ForeColor,fill);
  }
 }
}
