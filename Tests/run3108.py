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
    video = read('Helper/NativeVideo.cs')
    code = video[:video.index('    internal static class NativeVideo')] + 'internal static class NativeVideo { ' + part(video,'internal static string Secure','static string Count') + video[video.index('internal static List<string> Sources'):]
    (tmp/'Tracks.cs').write_text(code.replace('using System.Net.Http;',''),encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC','csc.exe'),'/nologo','/codepage:65001','/r:Newtonsoft.Json.dll',
        '/out:tests.exe',str(root/'Regression3108.cs'),'Tracks.cs',str(app/'Helper/ClientData7.cs'),str(app/'Helper/ClientData8.cs')],cwd=tmp,check=True)
    subprocess.run([str(tmp/'tests.exe')],cwd=tmp,check=True)
    if '--online' in sys.argv:
        def get(path):
            request=urllib.request.Request('https://api.bilibili.com/'+path,headers={'User-Agent':'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36','Referer':'https://www.bilibili.com/'})
            with urllib.request.urlopen(request,timeout=15) as response:
                data=json.load(response)
            assert data['code']==0,data['code']
            return data.get('data') or data['result']
        for rid in [23,1]:
            rows=get(f'x/web-interface/newlist?rid={rid}&ps=50&pn=1&order=pubdate')['archives']
            print('region',rid,len(rows))
            assert len({r['aid'] for r in rows})>4
        ids=set()
        for page in [1,2]:
            rows=get(f'x/topic/pub/search?keywords=&page_size=20&page_num={page}&offset={(page-1)*20}')['topic_items']
            ids.update(r['id'] for r in rows)
            print('topics',page,len(ids))
        assert len(ids)>20
        meta=get('pgc/player/web/v2/playurl?avid=247801477&ep_id=402367&cid=332390051&qn=127&fnver=0&fnval=4048&fourk=1&otype=json&module=bangumi&season_type=1')['video_info']
        print('advertised',meta['accept_quality'],'guest tracks',sorted({v['id'] for v in meta['dash']['video']}))
