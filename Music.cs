using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Browser {
    static readonly string[] MusicIds={"morning","midnight","afterhours"};
    static readonly string[] MusicNames={"Golden Hour","Midnight café","After Hours"};
    static readonly string[] MusicNotes={"Soft keys, bass and a laid-back beat","Warm electric piano and slow drums","Floating pads and quiet, liminal ambience"};
    MediaPlayer musicPlayer;
    string playingTrack;
    string musicStatus="Off";
    TextBlock musicMessage;
    bool musicOpened;
    void MusicState(string status){
        musicStatus=status;
        if(panel=="Settings"&&section=="Background music"&&musicMessage!=null)musicMessage.Text=status;
    }
    void StopMusic(){
        var old=musicPlayer;musicPlayer=null;musicOpened=false;playingTrack=null;
        if(old!=null){
            try{old.Stop();old.Close();}catch(InvalidOperationException){}
        }
        MusicState("Off");
    }
    void MusicError(){
        StopMusic();data.MusicEnabled=false;Dirty();
        MusicState("This track could not play. Check the bundled music files and Windows audio.");
        if(panel=="Settings"&&section=="Background music")ShowSection();
    }
    void StartMusic(){
        if(leaving)return;
        if(!data.MusicEnabled){StopMusic();return;}
        if(musicPlayer!=null&&playingTrack==data.MusicTrack){
            musicPlayer.Volume=data.MusicVolume/100d;return;
        }
        StopMusic();
        try{
            int n=Array.IndexOf(MusicIds,data.MusicTrack);
            if(n<0)throw new InvalidDataException();
            string file=Path.Combine(Root,data.MusicTrack+".wav");
            if(!File.Exists(file))throw new FileNotFoundException();
            var player=new MediaPlayer{Volume=data.MusicVolume/100d};
            musicPlayer=player;playingTrack=data.MusicTrack;MusicState("Loading "+MusicNames[n]+"…");
            player.MediaOpened+=(s,e)=>{
                if(player!=musicPlayer||leaving)return;
                musicOpened=true;MusicState("Playing "+MusicNames[n]);
            };
            player.MediaEnded+=(s,e)=>{
                if(player!=musicPlayer||!data.MusicEnabled||leaving)return;
                try{player.Position=TimeSpan.Zero;player.Play();}catch(InvalidOperationException){MusicError();}
            };
            player.MediaFailed+=(s,e)=>{if(player==musicPlayer&&!leaving)MusicError();};
            player.Open(new Uri(file,UriKind.Absolute));player.Play();
        }catch(Exception ex){
            if(ex is OutOfMemoryException||ex is AccessViolationException)throw;
            MusicError();
        }
    }
    void MusicSettings(){
        Card("Background music");
        Note("Original instrumental tracks made for ToastWeb. No vocals, streaming or extra requests. Music plays independently of tabs.");
        // Render the switch from the stored choice. The asynchronous media event
        // reports what is actually playing.
        Switch("Play background music",data.MusicEnabled,()=>{data.MusicEnabled=!data.MusicEnabled;StartMusic();});
        musicMessage=new TextBlock{Text=musicStatus,Foreground=Paint("Muted"),FontSize=13,Margin=new Thickness(7,6,7,8),TextWrapping=TextWrapping.Wrap};
        Items.Children.Add(musicMessage);
        Card("Choose a track");
        for(int i=0;i<MusicIds.Length;i++){
            int index=i;bool selected=data.MusicTrack==MusicIds[i];
            var row=Row(MusicNames[i],selected?"Selected":"",()=>{
                data.MusicTrack=MusicIds[index];if(data.MusicEnabled)StartMusic();Dirty();ShowSection();
            },MusicNotes[i]);
            row.Background=selected?Paint("Field"):Brushes.Transparent;
            System.Windows.Automation.AutomationProperties.SetName(row,MusicNames[i]);
            Note(MusicNotes[i]);
        }
        Card("Volume");
        var volumeLabel=new TextBlock{Text=data.MusicVolume+"%",Foreground=Paint("Accent"),Margin=new Thickness(8,5,8,4),FontWeight=FontWeights.SemiBold};
        Items.Children.Add(volumeLabel);
        var slider=new Slider{Minimum=0,Maximum=100,Value=data.MusicVolume,SmallChange=1,LargeChange=10,TickFrequency=5,Margin=new Thickness(10,8,10,8)};
        System.Windows.Automation.AutomationProperties.SetName(slider,"Background music volume");
        slider.ValueChanged+=(s,e)=>{
            data.MusicVolume=(int)Math.Round(slider.Value);volumeLabel.Text=data.MusicVolume+"%";
            if(musicPlayer!=null)musicPlayer.Volume=data.MusicVolume/100d;
            Dirty();
        };
        Items.Children.Add(slider);
        Note("Tracks repeat until you turn music off. The volume and track are saved. If you leave music enabled, it resumes on the next launch.");
    }
}
