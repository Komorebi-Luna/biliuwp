using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
enum MediaPlaybackState { Playing, Paused, None }
enum Visibility { Visible, Collapsed }
enum CoreDispatcherPriority { Normal }
class Grid { public Visibility Visibility; }
class TextBlock { public string Text; }
class MenuFlyout { public List<ToggleMenuFlyoutItem> Items = new List<ToggleMenuFlyoutItem>(); public void Hide(){} }
class RoutedEventArgs {}
class SelectionChangedEventArgs {}
class ComboBoxItem { public string Tag; }
class ToggleMenuFlyoutItem { public object Tag; public string Text; public bool IsChecked, IsEnabled; }
class Controls {
    public void HideLog(){}
    public Grid grid = new Grid();
    public TextBlock text = new TextBlock();
    public MenuFlyout CCSelectFlyout = new MenuFlyout();
    public object GetTemplateChild(string name){return name=="grid_subtitle" ? (object)grid : text;}
    public void SetSubtitle(string s){text.Text=s;}
    public string GetSubtitle(){return text.Text;}
    public class SpeedButton {public string Label;}
    public double currentSpeed=1;
    public SpeedButton speedButton=new SpeedButton();
    public List<ToggleMenuFlyoutItem> speedItems=new List<ToggleMenuFlyoutItem>();
    // MTC
}
class MediaPlayer {
    public MediaPlayer PlaybackSession {get{return this;}}
    public MediaPlaybackState PlaybackState;
    public TimeSpan Position;
    public object Source = new object();
    public void Play(){}
}
enum PlayMode { Bangumi, Movie, VipBangumi, Video, QQ, Sohu, Local, FormLocal }
enum UsePlayMode { System, Dash, Playlist }
class AdaptiveMediaSource {}
static class MediaSource {
    public static Uri CreateFromUri(Uri uri){return uri;}
    public static object CreateFromAdaptiveMediaSource(AdaptiveMediaSource source){return source;}
}
class QualityModel {public int qn;public string description;}
static class SettingHelper {public static int Get_NewQuality(){return 80;}}
class Test {
    class Playlist {
        public TaskCompletionSource<Uri> pending=new TaskCompletionSource<Uri>();
        public Task<Uri> SaveAndGetFileUriAsync(){return pending.Task;}
    }
    class StreamInfo {
        public string from,url;
        public UsePlayMode usePlayMode;
        public object mediaSource;
        public Playlist playlist;
    }
    Row txt_site=new Row(),cb_Quity=new Row();
    bool QuityLoading;
    class Row {
        public PlayMode Mode;
        public object ItemsSource,SelectedItem;
        public string Text,rich_vid;
        public bool? IsChecked = false;
        public bool isInteraction;
        public int SelectedIndex, node_id, cid, Aid, Mid;
        public Row edges {get{return this;}}
        public List<Row> choices = new List<Row>();
        public List<int> Items = new List<int>{0,1,2,3};
        public Visibility Visibility {get;set;}
        public double Minimum=0.5, Maximum=4, Value=1, from, to;
        public string content;
        public List<Row> body = new List<Row>();
        public void ClearAll(){}
    }
    static class Utils {public static void ShowMessageToast(string s,int time=0){}}
    static class Dispatcher {public static Task RunAsync(CoreDispatcherPriority p,Func<Task> f){return f();}}
    class Api {
        public Queue<TaskCompletionSource<StreamInfo>> streams=new Queue<TaskCompletionSource<StreamInfo>>();
        public Queue<TaskCompletionSource<List<QualityModel>>> lists=new Queue<TaskCompletionSource<List<QualityModel>>>();
        public Task<StreamInfo> GetVideoUrl(int aid,int cid,int qn){return streams.Dequeue().Task;}
        public Task<StreamInfo> GetBangumiUrl(Row item,int qn){return streams.Dequeue().Task;}
        public Task<string> GetSoHuPlayInfo(string vid,int quality){throw new NotSupportedException();}
        public List<QualityModel> GetDefaultQualities(){return new List<QualityModel>{new QualityModel{qn=64}};}
        public Task<List<QualityModel>> GetAnimeQualities(Row row){return lists.Dequeue().Task;}
        public Task<List<QualityModel>> GetVideoQualities(Row row){return lists.Dequeue().Task;}
        public Queue<TaskCompletionSource<string>> requests = new Queue<TaskCompletionSource<string>>();
        public Task<string> GetHasSubTitle(int aid,int cid){return requests.Dequeue().Task;}
    }
    Api PlayurlHelper = new Api();
    Controls MTC = new Controls();
    Row gv_play=new Row(),playNow=new Row(),nodeInfo=new Row(),danmu=new Row(),gridview_node=new Row(),
        cb_setting_1=new Row(),cb_setting_2=new Row(),slider_Rate=new Row(),subtitles=new Row();
    MediaPlayer mediaPlayer = new MediaPlayer();
    Test mediaElement {get{return this;}}
    MediaPlayer MediaPlayer {get{return mediaPlayer;}}
    TaskCompletionSource<int> countdown=new TaskCompletionSource<int>();
    int playbackGeneration=1, subtitleRequestVersion, qualityGeneration;
    string subtitleVideoKey="A", menu;
    object subtitleTimer=new object();
    string GetSubtitleVideoKey(){return "A";}
    void ClearSubTitle(){subtitleRequestVersion++;MTC.HideSubtitle();}
    void ChangeNode(int id,string cid){}
    void AddLog(string s){}
    void LoadSubTitleMenu(string s){menu=s;}
    bool rateControlSync;
    Row txt_RateInput=new Row(),txt_RateValue=new Row();
    class Combo {
        public object SelectedItem;
        public List<ComboBoxItem> Items = new List<ComboBoxItem> {
            new ComboBoxItem{Tag="1"},new ComboBoxItem{Tag="1.25"},new ComboBoxItem{Tag="2"}
        };
    }
    Combo cb_Rate=new Combo();
    void ApplyRate(){}
    // PLAYER
    int failures;
    void Check(bool ok,string name){Console.WriteLine((ok?"PASS ":"FAIL ")+name);if(!ok)failures++;}
    void End(bool manual,bool replay){
        countdown=new TaskCompletionSource<int>();
        gv_play.SelectedIndex=0;
        mediaPlayer.PlaybackState=MediaPlaybackState.Paused;
        MediaPlayer_MediaEnded(mediaPlayer,null);
        if(manual){gv_play.SelectedIndex=2;playbackGeneration++;}
        if(replay)mediaPlayer.PlaybackState=MediaPlaybackState.Playing;
        countdown.SetResult(1);
        Check(gv_play.SelectedIndex==(manual?2:replay?0:1),manual?"manual selection wins":replay?"replay cancels next":"normal auto-next");
    }
    void Quality(PlayMode mode){
        playNow.Mode=mode;
        var listA=new TaskCompletionSource<List<QualityModel>>();
        var listB=new TaskCompletionSource<List<QualityModel>>();
        PlayurlHelper.lists.Enqueue(listA);
        PlayurlHelper.lists.Enqueue(listB);
        var menuA=LoadQualities(++playbackGeneration);
        var menuB=LoadQualities(++playbackGeneration);
        var selected=new QualityModel{qn=80};
        var current=new List<QualityModel>{selected};
        listB.SetResult(current);menuB.Wait();
        listA.SetResult(null);menuA.Wait();
        Check(cb_Quity.ItemsSource==current && cb_Quity.SelectedItem==selected && !QuityLoading,mode+" quality list ordering");
        var a=new TaskCompletionSource<StreamInfo>();
        var b=new TaskCompletionSource<StreamInfo>();
        var c=new TaskCompletionSource<StreamInfo>();
        PlayurlHelper.streams.Enqueue(a);PlayurlHelper.streams.Enqueue(b);PlayurlHelper.streams.Enqueue(c);
        var stale=ChangeQualityAsync(selected,++qualityGeneration);
        var delayed=ChangeQualityAsync(selected,++qualityGeneration);
        var pending=new Playlist();
        b.SetResult(new StreamInfo{usePlayMode=UsePlayMode.Playlist,playlist=pending});
        var newest=ChangeQualityAsync(selected,++qualityGeneration);
        c.SetResult(new StreamInfo{from="current",url="https://example.invalid/current"});
        newest.Wait();
        a.SetResult(new StreamInfo{from="stale",url="https://example.invalid/stale"});
        stale.Wait();
        Check(txt_site.Text=="current" && ((Uri)mediaPlayer.Source).AbsolutePath=="/current",mode+" late stream ignored");
        pending.pending.SetResult(new Uri("https://example.invalid/late"));
        delayed.Wait();
        Check(((Uri)mediaPlayer.Source).AbsolutePath=="/current",mode+" late playlist ignored");
    }
    int Run(){
        End(false,false);End(true,false);End(false,true);
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        MTC.speedItems.Add(new ToggleMenuFlyoutItem{Tag=1.25});
        MTC.speedItems.Add(new ToggleMenuFlyoutItem{Tag=2.0});
        MTC_RateSelected(null,1.25);
        Check(cb_Rate.SelectedItem==cb_Rate.Items[1] && txt_RateInput.Text=="1.25","toolbar to settings");
        Check(MTC.speedItems[0].IsChecked && !MTC.speedItems[1].IsChecked && MTC.currentSpeed==1.25,"selected speed retained");
        cb_Rate.SelectedItem=cb_Rate.Items[2];RateCombo_SelectionChanged(null,null);
        Check(MTC.speedButton.Label=="2x" && MTC.speedItems[1].IsChecked && !MTC.speedItems[0].IsChecked,"settings to toolbar");
        txt_RateInput.Text="bad";RateInput_LostFocus(null,null);
        Check(txt_RateInput.Text=="2" && slider_Rate.Value==2,"invalid edit restores speed");
        CultureInfo.CurrentCulture=new CultureInfo("fr-FR");
        Check(TrySetRateFromText("1,25") && slider_Rate.Value==1.25,"local decimal comma");
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Check(TrySetRateFromText("1.37") && slider_Rate.Value==1.37,"custom speed");
        Check(cb_Rate.SelectedItem==null && !MTC.speedItems.Any(i=>i.IsChecked) && MTC.speedButton.Label=="1.37x","custom rate clears preset");
        Check(!TrySetRateFromText("NaN") && slider_Rate.Value==1.37,"reject NaN");
        Check(!TrySetRateFromText("Infinity"),"reject infinity");
        Check(TrySetRateFromText("6") && slider_Rate.Value==4,"speed upper bound");
        Check(TrySetRateFromText("0.2") && slider_Rate.Value==0.5,"speed lower bound");
        subtitles.body.Add(new Row{from=1,to=2,content="same"});
        subtitles.body.Add(new Row{from=3,to=4,content="same"});
        mediaPlayer.PlaybackState=MediaPlaybackState.Playing;
        Action<double> tick=t=>{mediaPlayer.Position=TimeSpan.FromSeconds(t);SubtitleTimer_Tick(subtitleTimer,null);};
        tick(1.3);Check(MTC.grid.Visibility==Visibility.Visible && MTC.text.Text=="same","first caption");
        tick(2.5);Check(MTC.grid.Visibility==Visibility.Collapsed,"caption gap");
        tick(3.2);Check(MTC.grid.Visibility==Visibility.Visible && MTC.text.Text=="same","identical cue after gap");
        mediaPlayer.PlaybackState=MediaPlaybackState.Paused;
        tick(5);Check(MTC.grid.Visibility==Visibility.Collapsed,"seek while paused");
        tick(1.5);Check(MTC.grid.Visibility==Visibility.Visible,"paused seek back to caption");
        tick(2);Check(MTC.grid.Visibility==Visibility.Collapsed,"exact end of cue");
        subtitles.body.Add(new Row{from=2,to=2.5,content="next"});
        tick(2);Check(MTC.text.Text=="next","adjacent cues at shared boundary");
        mediaPlayer.Position=TimeSpan.FromSeconds(3.3);
        SubtitleTimer_Tick(new object(),null);
        Check(MTC.text.Text=="next","stale timer ignored");
        var a=new TaskCompletionSource<string>();var b=new TaskCompletionSource<string>();
        PlayurlHelper.requests.Enqueue(a);PlayurlHelper.requests.Enqueue(b);
        var old=LoadSubtitleMenuAsync(playbackGeneration);
        playbackGeneration++;ResetSubtitleMenu();
        var latest=LoadSubtitleMenuAsync(playbackGeneration);
        b.SetResult("new");latest.Wait();a.SetResult("old");old.Wait();
        Check(menu=="new","late subtitle list cannot replace current menu");
        var late=new TaskCompletionSource<string>();
        PlayurlHelper.requests.Enqueue(late);
        var afterClose=LoadSubtitleMenuAsync(playbackGeneration);
        playbackGeneration++;
        late.SetResult("closed");afterClose.Wait();
        Check(menu=="new","closed player ignores result");
        var disabled=new TaskCompletionSource<string>();
        PlayurlHelper.requests.Enqueue(disabled);
        var pendingMenu=LoadSubtitleMenuAsync(playbackGeneration);
        ClearSubTitle();disabled.SetResult("disabled");pendingMenu.Wait();
        Check(menu=="new","cancel pending subtitle request");
        Check(MTC.CCSelectFlyout.Items.Count==1 && !MTC.CCSelectFlyout.Items[0].IsEnabled,"old language entries cleared");
        Quality(PlayMode.Video);Quality(PlayMode.Bangumi);
        return failures==0?0:1;
    }
    static int Main(){return new Test().Run();}
}
