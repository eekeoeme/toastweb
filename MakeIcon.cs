using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class MakeIcon {
    [STAThread] static void Main(){
        int[] sizes={16,24,32,48,64,128,256};
        var logo=new BitmapImage();
        logo.BeginInit();logo.UriSource=new Uri(Path.GetFullPath("art/toast-logo.png"));logo.CacheOption=BitmapCacheOption.OnLoad;logo.EndInit();
        using(var writer=new BinaryWriter(File.Create("cache/toast.ico"))){
            writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)sizes.Length);
            var data=new MemoryStream();
            foreach(int n in sizes){
                var v=new DrawingVisual();
                using(var d=v.RenderOpen()){
                    RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
                    d.DrawImage(logo,new Rect(0,0,n,n));
                }
                var image=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32); image.Render(v);
                int start=(int)data.Length;
                if(n==256){
                    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));encoder.Save(data);
                }else{
                    // Classic 32-bit DIB with a transparency mask for Explorer,
                    // taskbar and older shell icon extraction implementations.
                    var straight=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
                    byte[] pixels=new byte[n*n*4];straight.CopyPixels(pixels,n*4,0);
                    int stride=((n+31)/32)*4;
                    var dib=new BinaryWriter(data);
                    dib.Write(40);dib.Write(n);dib.Write(n*2);dib.Write((ushort)1);dib.Write((ushort)32);
                    dib.Write(0);dib.Write(n*n*4+stride*n);dib.Write(0);dib.Write(0);dib.Write(0);dib.Write(0);
                    for(int row=n-1;row>=0;row--)dib.Write(pixels,row*n*4,n*4);
                    for(int row=n-1;row>=0;row--){
                        byte[] mask=new byte[stride];
                        for(int x=0;x<n;x++)if(pixels[(row*n+x)*4+3]<16)mask[x/8]|=(byte)(128>>(x%8));
                        dib.Write(mask);
                    }
                    dib.Flush();
                }
                writer.Write((byte)n);writer.Write((byte)n);writer.Write((ushort)0);
                writer.Write((ushort)1);writer.Write((ushort)32);writer.Write((int)data.Length-start);writer.Write(6+16*sizes.Length+start);
            }
            writer.Write(data.ToArray());
        }
    }
}
