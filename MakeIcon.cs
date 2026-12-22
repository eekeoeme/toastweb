using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class MakeIcon {
    [STAThread] static void Main(){
        int[] sizes={16,24,32,48,64,128,256};
        using(var writer=new BinaryWriter(File.Create("cache/toast.ico"))){
            writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)sizes.Length);
            var data=new MemoryStream();
            foreach(int n in sizes){
                var v=new DrawingVisual();
                using(var d=v.RenderOpen()){
                    d.PushTransform(new ScaleTransform(n/64.0,n/64.0));
                    d.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(34,35,38)),null,new Rect(0,0,64,64),15,15);
                    d.PushTransform(new RotateTransform(-9,32,32));
                    var gold=new LinearGradientBrush(Color.FromRgb(255,210,147),Color.FromRgb(234,146,72),90);
                    d.DrawGeometry(gold,null,Geometry.Parse("M12 29 Q5 13 32 11 Q59 13 52 29 L50 31 L50 47 Q50 53 44 53 L20 53 Q14 53 14 47 L14 31 Z"));
                    d.DrawGeometry(null,new Pen(new SolidColorBrush(Color.FromRgb(120,64,29)),3),Geometry.Parse("M21 29 Q16 19 32 19 Q48 19 43 29 L43 43 Q43 46 40 46 L24 46 Q21 46 21 43 Z"));
                    d.Pop(); d.Pop();
                }
                var image=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32); image.Render(v);
                var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(image));
                int start=(int)data.Length; encoder.Save(data);
                writer.Write((byte)n);writer.Write((byte)n);writer.Write((ushort)0);
                writer.Write((ushort)1);writer.Write((ushort)32);writer.Write((int)data.Length-start);writer.Write(6+16*sizes.Length+start);
            }
            writer.Write(data.ToArray());
        }
    }
}
