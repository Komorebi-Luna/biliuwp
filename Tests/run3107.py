"""Roslyn regression suite. --online only accesses public data without login."""
from pathlib import Path
import os, sys, shutil, tempfile, json, subprocess, urllib.request

root = Path(__file__).resolve().parent
app = root.parent/'BiliBili.UWP'
cache = Path(os.environ.get('NUGET_PACKAGES', Path.home()/'.nuget/packages'))
def read(path):
    return (app/path).read_text(encoding='utf-8-sig')
def part(text, start, end):
    return text[text.index(start):text.index(end,text.index(start))]
with tempfile.TemporaryDirectory() as folder:
    tmp = Path(folder)
    shutil.copy(cache/'newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll',tmp)
    models = 'using System;\nusing System.Collections.Generic;\n'
    season = read('Pages/BanInfoPage.xaml.cs')
    models += season[season.index('public class BangumiDetailModel'):].rstrip()[:-1]
    models += part(read('Models/BanInfoModel.cs'),'public class episodesModel','public Visibility IsBadge')+'}\n'
    live = read('Modules/LiveRoom.cs')
    for start in ['AllGiftsModel','LiveMyGiftsModel']:
        models += part(live,'public class '+start,'public Visibility vis').replace('public List<Count_mapModel> count_map { get; set; }','')+'}\n'
    (tmp/'Models.cs').write_text(models,encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC','csc.exe'),'/nologo','/codepage:65001','/r:Newtonsoft.Json.dll',
        '/out:tests.exe',str(root/'Regression3107.cs'),'Models.cs',str(app/'Helper/ClientData7.cs')],cwd=tmp,check=True)
    files=[]
    if '--online' in sys.argv:
        for key in ['38260','33378','1407','gift6','gift7734200']:
            gift = key.startswith('gift')
            if gift:
                url='https://api.live.bilibili.com/xlive/web-room/v1/giftPanel/roomGiftList?platform=pc&area_id=0&area_parent_id=0&room_id='+key[4:]
            else:
                url='https://api.bilibili.com/pgc/view/web/season?season_id='+key
            request=urllib.request.Request(url,headers={'User-Agent':'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36','Referer':'https://live.bilibili.com/' if gift else 'https://www.bilibili.com/'})
            with urllib.request.urlopen(request,timeout=15) as response:
                data=json.load(response)
            assert data['code']==0, data['code']
            (tmp/key).write_text(json.dumps(data),encoding='utf-8')
            files.append(key)
    subprocess.run([str(tmp/'tests.exe')]+files,cwd=tmp,check=True)
