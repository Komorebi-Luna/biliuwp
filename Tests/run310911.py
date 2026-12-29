"""Offline checks of production methods with a fake network, touch-free and account-free."""
from pathlib import Path
import os,subprocess,tempfile,shutil
from xml.etree import ElementTree as ET
tests=Path(__file__).resolve().parent
app=tests.parent/'BiliBili.UWP'
def read(f): return (app/f).read_text(encoding="utf-8-sig")
def extract(f,a,b):
    text=read(f)
    start=text.index(a)
    return text[start:text.index(b,start+len(a))]
def name(e): return e.get("{http://schemas.microsoft.com/winfx/2006/xaml}Name")
root=ET.parse(app/'Views/AttentionPage.xaml')
nodes={name(n):n for n in root.iter() if name(n)}
assert all(key in nodes for key in ('leftPanel','liveList','draft','followGrid','strip','ls_dynamic','rightPanel','hotList'))
assert nodes['strip'].get('HorizontalScrollMode')=='Enabled'
assert nodes['draft'].get('AcceptsReturn')=='True'
assert nodes['send'].get('Click')=='Publish'
assert 'ls_dynamic.SetWide(SettingHelper.DynamicWide)' in read('Pages/User/UserCenterPage.xaml.cs')
assert 'zh,en,ja,ko' in read('Helper/SettingHelper.cs')
assert 'item.IsAuto' not in extract('Pages/PlayerPage.xaml.cs','private void LoadSubTitleMenu','SubtitleModel subtitles;')
assert 'SubtitleTracks.Language(track.lan)' in read('Pages/PlayerPage.xaml.cs')
print("PASS XAML controls, scroll, settings and player bindings")
cache=Path(os.environ.get('NUGET_PACKAGES',Path.home()/'.nuget/packages'))
with tempfile.TemporaryDirectory() as d:
    tmp=Path(d)
    shutil.copy(cache/'newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll',tmp)
    methods=extract('Views/AttentionPage.xaml.cs','private async void LoadFollows','private void StripChanged')
    feed=extract('Views/AttentionPage.xaml.cs','private async void GetFeed','private void MoreFeed')
    resume=extract('Modules/Home/RecommendVM.cs','internal async Task<bool> ResumeAsync','public async Task LoadRecommend')
    models=extract('Helper/PlayurlHelper.cs','public class HasSubtitleModel','public class QualityModel')
    src=(tests/'Regression310911.cs.in').read_text(encoding='utf-8-sig')
    src=src.replace('/* METHODS */',methods+feed+resume).replace('/* MODELS */',models)
    (tmp/'cases.cs').write_text(src,encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC','csc.exe'),'/nologo','/codepage:65001','/r:Newtonsoft.Json.dll','/out:cases.exe',
        'cases.cs',str(app/'Helper/SubtitleTracks.cs')],cwd=tmp,check=True)
    subprocess.run([tmp/'cases.exe'],cwd=tmp,check=True)
