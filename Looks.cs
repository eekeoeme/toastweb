using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Browser {
    sealed class Look {
        public string Id,Name,Group,Page,Frame,Bar,Field,Ink,Muted,Accent,Line,Selected,End,Picture;
        public bool Light;
        public Look(string id,string name,string group,bool light,string palette,string end=null,string picture=null){
            Id=id;Name=name;Group=group;Light=light;End=end;Picture=picture;
            string[] c=palette.Split(' ');
            Page=c[0];Frame=c[1];Bar=c[2];Field=c[3];Ink=c[4];Muted=c[5];Accent=c[6];Line=c[7];Selected=c[8];
        }
    }
    static readonly Look[] Looks={
        new Look("dark","Original Dark","Classics",false,"#17181A #131416 #202124 #151618 #F2F3F4 #ADAFB6 #F2B572 #36383C #303237"),
        new Look("light","Original Light","Classics",true,"#F7F8FA #E5E7EB #FAFAFB #EFF0F2 #202127 #5B616D #974E0E #DADCE1 #FFFFFF"),
        new Look("rose","Rosewater","Colours",true,"#FBEFF3 #F1DCE5 #FFF7FA #F8E7ED #402635 #795266 #9E395F #E2C7D2 #FFFFFF"),
        new Look("matcha","Matcha Garden","Colours",true,"#EFF4E8 #DCE8CF #F5F9F0 #E6EDDD #233421 #52654B #3C6B30 #CBD8C4 #FFFFFF"),
        new Look("ocean","Deep Ocean","Colours",false,"#101F29 #112D3B #183442 #0E2632 #E9F8FC #A3C5D4 #79DDE5 #375564 #224857"),
        new Look("lavender","Lavender Haze","Colours",true,"#F2EDFB #E5D9F5 #F8F3FF #EEE6F9 #342449 #6C567F #7847B1 #D9CBE7 #FFFFFF"),
        new Look("ember","Cocoa & Ember","Colours",false,"#291B19 #35211D #3C2924 #281A17 #FFF1E8 #D3B5A8 #F8A673 #65463B #50352B"),
        new Look("aurora","Northern Lights","Gradients",false,"#12262D #193C44 #1B3139 #13282F #EDFBF9 #ABD1D5 #9CF3D1 #3E626B #254852","#392B56"),
        new Look("peach","Peach Sunset","Gradients",true,"#FFF1E7 #F3D0B9 #FFF7ED #FBE8DE #432C31 #77565D #A04455 #E4C6BC #FFFFFF","#E8C8EA"),
        new Look("twilight","Velvet Twilight","Gradients",false,"#1A1B36 #292A4C #242640 #181B31 #F2F0FF #C2BBE3 #C4A7FF #47476D #36385B","#543052"),
        new Look("night","Midnight Observatory","Scenery",false,"#111B33 #172348 #1C2949 #111B34 #F2F5FF #B9C8E8 #A9CDFF #415477 #2B4068",null,"night.jpg"),
        new Look("day","Cloud Nine","Scenery",true,"#EAF5FF #C9E6FA #F0F8FE #E3F0FA #203951 #49677F #235E9A #BBD5E9 #FFFFFF",null,"day.jpg"),
        new Look("hall","The Quiet Halls","Scenery",false,"#302E1C #504A2E #433D25 #292717 #FFF5D8 #D6CAA2 #F0D889 #676044 #544C2E",null,"hall.jpg")
    };
    static Look FindLook(string id){return Looks.FirstOrDefault(l=>l.Id==id);}
    Look CurrentLook(){return FindLook(data.LookId)??FindLook(data.Light?"light":"dark");}
    static Color Colour(string value){return (Color)ColorConverter.ConvertFromString(value);}
    static BitmapSource Picture(string name){
        using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            if(source==null)throw new FileNotFoundException(name);
            var image=new BitmapImage();
            image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=source;image.EndInit();image.Freeze();return image;
        }
    }
    readonly Dictionary<string,BitmapSource> lookImages=new Dictionary<string,BitmapSource>();
    readonly Dictionary<string,string> lookUrls=new Dictionary<string,string>();
    Brush LookBackground(Look look,bool chrome,bool preview=false){
        string first=chrome?look.Frame:look.Page;
        if(look.Picture!=null){
            BitmapSource bitmap;
            if(!lookImages.TryGetValue(look.Picture,out bitmap)){bitmap=Picture(look.Picture);lookImages[look.Picture]=bitmap;}
            var group=new DrawingGroup();
            var rect=new Rect(0,0,bitmap.PixelWidth,bitmap.PixelHeight);
            group.Children.Add(new ImageDrawing(bitmap,rect));
            var tint=Colour(first);tint.A=(byte)(preview?15:chrome?105:155);
            group.Children.Add(new GeometryDrawing(new SolidColorBrush(tint),null,new RectangleGeometry(rect)));
            var brush=new DrawingBrush(group){Stretch=Stretch.UniformToFill,AlignmentY=chrome?AlignmentY.Top:AlignmentY.Center};
            brush.Freeze();return brush;
        }
        if(look.End!=null){
            var gradient=new LinearGradientBrush(Colour(first),Colour(look.End),chrome?8:50);
            gradient.Freeze();return gradient;
        }
        return new SolidColorBrush(Colour(first));
    }
    void ApplyLook(){
        var look=CurrentLook();data.Light=look.Light;
        string[] keys={"Page","Frame","Bar","Field","Ink","Muted","Accent","Line","Selected"};
        string[] values={look.Page,look.Frame,look.Bar,look.Field,look.Ink,look.Muted,look.Accent,look.Line,look.Selected};
        for(int i=0;i<keys.Length;i++)SetColour(keys[i],Colour(values[i]));
        bool special=look.End!=null||look.Picture!=null;
        shell.Resources["ChromeBackground"]=special?LookBackground(look,true):Paint("Bar");
        shell.Resources["TabBackground"]=special?Brushes.Transparent:Paint("Frame");
        shell.Resources["PageBackground"]=LookBackground(look,false);
    }
    void PickLook(Look look){
        if(look==null)return;
        data.LookId=look.Id;data.Light=look.Light;Theme();
    }
    void LookCards(){
        foreach(string label in Looks.Select(l=>l.Group).Distinct()){
            Card(label);
            var wrap=new WrapPanel{Margin=new Thickness(2,4,0,0)};
            foreach(var look in Looks.Where(l=>l.Group==label)){
                var tile=new StackPanel{Width=142};
                var preview=new Grid{Height=57,ClipToBounds=true};
                var bg=new Border{CornerRadius=new CornerRadius(13),Background=LookBackground(look,true,true)};
                preview.Children.Add(bg);
                var strips=new StackPanel{Margin=new Thickness(8,6,8,0)};
                var tabsDemo=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,5)};
                tabsDemo.Children.Add(new Border{Width=42,Height=10,CornerRadius=new CornerRadius(5),Background=new SolidColorBrush(Colour(look.Selected))});
                tabsDemo.Children.Add(new Border{Width=24,Height=10,Margin=new Thickness(4,0,0,0),CornerRadius=new CornerRadius(5),Background=new SolidColorBrush(Colour(look.Bar))});
                strips.Children.Add(tabsDemo);
                strips.Children.Add(new Border{Width=91,Height=10,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(6),Background=new SolidColorBrush(Colour(look.Field))});
                preview.Children.Add(strips);
                tile.Children.Add(preview);
                tile.Children.Add(new TextBlock{Text=look.Name,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=12,Margin=new Thickness(2,8,0,1),Foreground=Paint("Ink")});
                bool selected=CurrentLook().Id==look.Id;
                var button=new Button{Content=tile,FontFamily=new FontFamily("Segoe UI"),Padding=new Thickness(8),Margin=new Thickness(3),Background=Paint("Field"),HorizontalContentAlignment=HorizontalAlignment.Left,ToolTip=look.Name+(look.Id=="hall"?" — a liminal, fluorescent office corridor":"")};
                var outline=new Border{Child=button,CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(2),BorderBrush=selected?Paint("Accent"):Brushes.Transparent};
                System.Windows.Automation.AutomationProperties.SetName(button,look.Name+(selected?" selected":""));
                button.Click+=(s,e)=>{
                    var scroll=UI<ScrollViewer>("SettingScroll");double offset=scroll.VerticalOffset;
                    PickLook(look);ShowSection();scroll.ScrollToVerticalOffset(offset);
                };
                wrap.Children.Add(outline);
            }
            Items.Children.Add(wrap);
        }
    }
    // The owned ToastNet home gets the optional wallpaper only. An exact
    // location check prevents applying it to third-party sites.
    string HomeLookCss(){
        var look=CurrentLook();
        if(look.Id=="dark"||look.Id=="light")return "";
        string image;
        if(look.Picture!=null){
            string uri;
            if(!lookUrls.TryGetValue(look.Picture,out uri)){
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(look.Picture))
                using(var buffer=new MemoryStream()){stream.CopyTo(buffer);uri="data:image/jpeg;base64,"+Convert.ToBase64String(buffer.ToArray());}
                lookUrls[look.Picture]=uri;
            }
            image="url("+uri+")";
        }else image="linear-gradient(135deg,"+look.Page+","+ (look.End??look.Frame)+")";
        // Support the home site's independent light toggle without sacrificing text contrast.
        return "body{background:linear-gradient(rgba(12,17,30,.50),rgba(12,17,30,.70)),"+image+" !important;background-color:"+look.Page+" !important;background-size:cover !important;background-position:center !important;background-attachment:fixed !important;}"+
            "body.light{background:linear-gradient(rgba(248,249,250,.50),rgba(248,249,250,.64)),"+image+" !important;background-size:cover !important;background-position:center !important;background-attachment:fixed !important;}";
    }
    async Task StyleHome(PageTab t){
        var c=t.Core;
        if(c==null||t.Closed||t.Url!=Start||c.IsSuspended)return;
        string css=HomeLookCss();
        string js="(()=>{if(location.href!=="+Json.Serialize(Start)+")return;let s=document.getElementById('toastweb-scenery');let css="+Json.Serialize(css)+";if(!css){if(s)s.remove();return;}if(!s){s=document.createElement('style');s.id='toastweb-scenery';document.head.appendChild(s);}s.textContent=css;})()";
        try{await c.ExecuteScriptAsync(js);}catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
    }
}
