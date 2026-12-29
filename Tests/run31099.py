"""Offline by default. --online checks two public metadata responses only."""
from pathlib import Path
import os,sys,subprocess,tempfile,shutil,json,urllib.request
from xml.etree import ElementTree as ET

tests=Path(__file__).resolve().parent
app=tests.parent/'BiliBili.UWP'
cache=Path(os.environ.get('NUGET_PACKAGES',Path.home()/'.nuget/packages'))
name='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
def named(root,key):
    return next(e for e in root.iter() if e.get(name)==key)

layout=ET.parse(app/'Themes/Generic.xaml')
row=named(layout,'PlaybackCommandRow')
assert [c.get('Width') for c in row[0]]==['*','Auto','*']
group=named(row,'CenteredPlayback')
assert group.get('Grid.Column')=='1' and [b.get(name) for b in group]==['btn_Previous','PlayPauseButton','btn_Next']
assert all(b.get('Width')=='48' for b in group)
assert not list(named(layout,'CompactMode'))
print('PASS playback center layout and compact state')
space=ET.parse(app/'Pages/User/UserCenterPage.xaml')
art=named(space,'spaceArtLayer')
pivot=named(space,'pivot')
assert art.get('Grid.Row')==pivot.get('Grid.Row') and art.get('IsHitTestVisible')=='False'
assert {item.get(name) for item in art}=={'spaceBackdrop','customSpace'}
assert all(item.get('Stretch')=='UniformToFill' for item in art)
assert named(space,'artSlider').get('Maximum')=='100'
print('PASS shared artwork behind both profile tabs')
source=(app/'Helper/PlayurlHelper.cs').read_text(encoding='utf-8-sig')
models=source[source.index('    public class HasSubtitleModel'):source.index('    public class QualityModel')]
with tempfile.TemporaryDirectory() as directory:
    tmp=Path(directory)
    shutil.copy(cache/'newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll',tmp)
    (tmp/'models.cs').write_text('using System.Collections.Generic; namespace BiliBili.UWP.Helper {\n'+models+'}',encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC','csc.exe'),'/nologo','/codepage:65001','/r:Newtonsoft.Json.dll','/out:check.exe',
        'models.cs',str(app/'Helper/PlayerPreferences.cs'),str(app/'Helper/SubtitleTracks.cs'),str(tests/'Regression31099.cs')],cwd=tmp,check=True)
    files=[]
    if '--online' in sys.argv:
        for aid,cid in [('170001','279786'),('117829475238986','44670714125')]:
            url=f'https://api.bilibili.com/x/player/v2?aid={aid}&cid={cid}'
            req=urllib.request.Request(url,headers={'Referer':'https://www.bilibili.com/','User-Agent':'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36'})
            with urllib.request.urlopen(req,timeout=10) as response:
                obj=json.load(response)
            data=obj['data']
            file=tmp/f'{aid}-{cid}.json'
            file.write_text(json.dumps(dict(code=obj['code'],data={key:data[key] for key in ('aid','cid','subtitle')})),encoding='utf8')
            files.append(str(file))
    subprocess.run([str(tmp/'check.exe')]+files,cwd=tmp,check=True)
