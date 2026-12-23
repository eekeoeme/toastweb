using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Downsample the original premultiplied colour and alpha together. A separable
// Lanczos filter preserves the inner mark without dark fringes at the edges.
class MakeIcon {
    class Taps {
        public int First;
        public double[] Weights;
        static double Sinc(double x){return Math.Abs(x)<1e-9?1:Math.Sin(x*Math.PI)/(x*Math.PI);}
        public Taps(int index,int output,int input,double centre,double span){
            double scale=span/output;
            double pos=centre+((index+.5)/output-.5)*span;
            First=Math.Max(0,(int)Math.Ceiling(pos-2*scale));
            int last=Math.Min(input-1,(int)Math.Floor(pos+2*scale));
            Weights=new double[last-First+1];
            double sum=0;
            for(int i=0;i<Weights.Length;i++){
                double d=(First+i-pos)/scale;
                sum+=Weights[i]=Sinc(d)*Sinc(d/2);
            }
            for(int i=0;i<Weights.Length;i++)Weights[i]/=sum;
        }
    }
    static BitmapSource Scale(byte[] src,int w,int h,double cx,double cy,double span,int n){
        var tmp=new float[h*n*4];
        var dst=new byte[n*n*4];
        for(int x=0;x<n;x++){
            var taps=new Taps(x,n,w,cx,span);
            for(int y=0;y<h;y++){
                int p=(y*w+taps.First)*4,j=(y*n+x)*4;
                double b=0,g=0,r=0,a=0;
                foreach(double f in taps.Weights){
                    b+=src[p++]*f;g+=src[p++]*f;r+=src[p++]*f;a+=src[p++]*f;
                }
                tmp[j]=(float)b;tmp[j+1]=(float)g;tmp[j+2]=(float)r;tmp[j+3]=(float)a;
            }
        }
        for(int y=0;y<n;y++){
            var taps=new Taps(y,n,h,cy,span);
            for(int x=0;x<n;x++){
                int j=(y*n+x)*4;
                for(int k=3;k>=0;k--){
                    int p=(taps.First*n+x)*4+k;double value=0;
                    foreach(double f in taps.Weights){value+=tmp[p]*f;p+=n*4;}
                    int limit=k==3?255:dst[j+3];
                    dst[j+k]=(byte)Math.Min(limit,Math.Max(0,Math.Round(value)));
                }
                if(dst[j+3]<5)Array.Clear(dst,j,4);
            }
        }
        return BitmapSource.Create(n,n,96,96,PixelFormats.Pbgra32,null,dst,n*4);
    }
    [STAThread] static void Main(){
        int[] sizes={16,20,24,28,30,32,36,40,44,48,56,60,64,72,80,96,128,160,192,256};
        var logo=new BitmapImage(new Uri(Path.GetFullPath("art/toast-logo.png")));
        int w=logo.PixelWidth,h=logo.PixelHeight;
        var pixels=new byte[w*h*4];
        new FormatConvertedBitmap(logo,PixelFormats.Pbgra32,null,0).CopyPixels(pixels,w*4,0);
        int l=w,r=0,t=h,b=0;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int i=(y*w+x)*4;
            if(pixels[i+3]<24){Array.Clear(pixels,i,4);continue;}
            if(pixels[i+3]<200)continue;
            l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
        }
        if(l>=r||t>=b)throw new InvalidDataException("No visible icon");
        using(var writer=new BinaryWriter(File.Create("cache/toast.ico"))){
            writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);
            var data=new MemoryStream();
            foreach(int n in sizes){
                double span=(1+Math.Max(r-l,b-t))/(n<32?.935:.90);
                var image=Scale(pixels,w,h,(l+r)/2.0,(t+b)/2.0,span,n);
                int start=(int)data.Length;
                if(n==256){
                    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));encoder.Save(data);
                }else{
                    // Classic 32-bit DIB with a transparency mask for Explorer,
                    // taskbar and older shell icon extraction implementations.
                    var straight=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
                    byte[] raw=new byte[n*n*4];straight.CopyPixels(raw,n*4,0);
                    int stride=((n+31)/32)*4;
                    var dib=new BinaryWriter(data);
                    dib.Write(40);dib.Write(n);dib.Write(n*2);dib.Write((ushort)1);dib.Write((ushort)32);
                    dib.Write(0);dib.Write(n*n*4+stride*n);dib.Write(0);dib.Write(0);dib.Write(0);dib.Write(0);
                    for(int row=n-1;row>=0;row--)dib.Write(raw,row*n*4,n*4);
                    for(int row=n-1;row>=0;row--){
                        byte[] mask=new byte[stride];
                        for(int x=0;x<n;x++)if(raw[(row*n+x)*4+3]<16)mask[x/8]|=(byte)(128>>(x%8));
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
