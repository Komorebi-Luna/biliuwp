"""Exercise the actual settings text and the separate startup summary (offline)."""
from pathlib import Path
from xml.etree import ElementTree as ET
import os, re, subprocess, tempfile

root = Path(__file__).resolve().parents[1]
app = root / 'BiliBili.UWP'
version = ET.parse(app/'Package.appxmanifest').find('{*}Identity').get('Version')
helper = (app/'Helper/AppHelper.cs').read_text(encoding='utf-8-sig')
view = (app/'Views/SettingPage.xaml.cs').read_text(encoding='utf-8-sig')
block = helper[helper.index('public static string GetLastVersionStr()'):]
end = '", SettingHelper.GetVersion());'
block = block[:block.index(end) + len(end)]
statement = next(line.strip() for line in view.splitlines() if 'txt_Ver.Text = AppHelper.verStr' in line)
code = '''using System;
using System.IO;
class SettingHelper {public static string GetVersion(){return "VERSION";}}
class AppHelper {
    HELPER
    class Display {public string Text;}
    static void Main(){
        var txt_Ver = new Display();
        ASSIGN
        File.WriteAllText("history.txt", txt_Ver.Text);
        File.WriteAllText("summary.txt", GetLastVersionStr());
    }
}
'''.replace('VERSION',version).replace('HELPER',block).replace('ASSIGN',statement)

with tempfile.TemporaryDirectory() as tmp:
    work = Path(tmp)
    (work/'Settings.cs').write_text(code.replace('\n','\r\n'),encoding='utf-8-sig')
    subprocess.run([os.getenv('CSC','csc.exe'),'/nologo','/out:Settings.exe','Settings.cs'],cwd=work,check=True)
    subprocess.run([str(work/'Settings.exe')],cwd=work,check=True)
    history = (work/'history.txt').read_text(encoding='utf-8-sig')
    summary = (work/'summary.txt').read_text(encoding='utf-8-sig')
    assert summary == history.split('\nVer ',1)[0].strip()
    assert summary.startswith('Ver '+version+' ')
    print('PASS startup dialog contains only',version)
    headers = re.findall(r'^Ver (3\.10\.9\.\d+) ',history,re.M)
    expected = ['3.10.9.'+str(i) for i in range(10,-1,-1)]
    assert [h for h in headers if h in expected] == expected,headers
    print('PASS settings shows .10 to .0 exactly once, in order')
    def entries(v):
        section = history.split('\nVer '+v+' ',1)[1].split('\nVer ',1)[0]
        return re.findall(r'^\d{2}、(.+)$',section,re.M)
    doc = (root/'docs/versions/3.10.9.5/CHANGELOG.md').read_text(encoding='utf-8-sig')
    original = re.findall(r'^- (.+)$',doc.split('\n# 3.10.9.4')[0],re.M)
    assert len(original)==10 and entries('3.10.9.5')==original
    print('PASS all ten 3.10.9.5 entries match the archived release notes')
    six = entries('3.10.9.6')
    assert len(six)==1 and '整页宽度' in six[0]
    print('PASS 3.10.9.6 has its own layout fix')
