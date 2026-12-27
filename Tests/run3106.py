"""Run from a VS developer prompt with Python 3 and restored NuGet packages."""
from pathlib import Path
import shutil, sys, subprocess, json, zlib, struct, os, tempfile

root=Path(__file__).resolve().parent
uwp=root.parent/'BiliBili.UWP'
cache=Path(os.environ.get('NUGET_PACKAGES',Path.home()/'.nuget/packages'))
def packet(op,version,payload):
    return struct.pack('>IHHII',16+len(payload),16,version,op,1)+payload
with tempfile.TemporaryDirectory() as directory:
    work=Path(directory)
    for dll in ['zxing.net/0.16.5/lib/net48/zxing.dll','newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll']:
        shutil.copy(cache/dll,work)
    home=(uwp/'Models/BangumiModel.cs').read_text(encoding='utf-8-sig')
    follow=(uwp/'Modules/SeasonFollow.cs').read_text(encoding='utf-8-sig')
    models=home[home.index('public class FollowSeasonModel'):home.index('public class TimeLineModel')]
    models+=follow[follow.index('public class FollowSeasonInfo'):].rstrip()[:-1]
    (work/'rows.cs').write_text('using System;\nusing System.Collections.Generic;\n'+models,encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC','csc.exe'),'/nologo','/codepage:65001','/r:Newtonsoft.Json.dll','/r:zxing.dll',
        '/out:tests.exe',str(root/'Regression3106.cs'),'rows.cs']+
        [str(uwp/'Helper'/f) for f in ['DisplayData.cs','BiliLinks.cs','LivePackets.cs','QrFrame.cs']],cwd=work,check=True)
    msg=packet(5,0,b'{"cmd":"DANMU_MSG","info":[]}')
    (work/'messages.bin').write_bytes(packet(8,1,b'{"code":0}')+packet(5,2,zlib.compress(msg+msg)))
    tests=['messages.bin']
    if '--online' in sys.argv:
        for status in [0,2]:
            file='public'+str(status)+'.json'
            url='https://api.bilibili.com/x/space/bangumi/follow/list?type=1&follow_status='+str(status)+'&pn=1&ps=20&vmid=2'
            subprocess.run(['powershell.exe','-NoProfile','-Command',
                "Invoke-WebRequest -UseBasicParsing -TimeoutSec 15 -Uri '"+url+"' -OutFile "+file],cwd=work,check=True)
            data=json.loads((work/file).read_bytes())
            assert data.get('code')==0,data.get('code')
            (work/file).write_text(json.dumps(data),encoding='utf8')
            tests.append(file)
    subprocess.run([str(work/'tests.exe')]+tests,cwd=work,check=True)
