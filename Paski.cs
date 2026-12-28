using System;
using System.Drawing;

static class Paski {
 public static Rectangle[] Uklad(int width,float dpi,bool pages){
  Func<int,int> px=n=>(int)Math.Round(n*dpi);
  var cells=new Rectangle[6];
  if(!pages){
   // Match the fixed 98 x 66 toolbar on macOS, with four logical pixels between buttons.
   for(int i=0;i<6;i++)cells[i]=new Rectangle(px(10+i*102),px(7),px(98),px(66));
  }else{
   // Only the name field contracts if the available width is limited.
   int shift=Math.Min(0,width-px(821));
   cells[0]=new Rectangle(px(14),px(3),px(119),px(30));
   cells[1]=new Rectangle(px(133),px(3),px(42),px(30));
   cells[2]=new Rectangle(px(176),px(3),Math.Max(1,px(322)+shift),px(30));
   cells[3]=new Rectangle(px(500)+shift,px(3),px(42),px(30));
   cells[4]=new Rectangle(px(548)+shift,px(3),px(135),px(30));
   cells[5]=new Rectangle(px(685)+shift,px(3),px(126),px(30));
  }
  return cells;
 }
}
