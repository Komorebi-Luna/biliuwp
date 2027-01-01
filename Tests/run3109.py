"""Regression checks for 3.10.9.5 helpers extracted from shipped sources."""
from pathlib import Path
import os, sys, shutil, tempfile, subprocess

root = Path(__file__).resolve().parent
app = root.parent/'BiliBili.UWP'
cache = Path(os.environ.get('NUGET_PACKAGES', Path.home()/'.nuget/packages'))
def read(path):
    return (app/path).read_text(encoding='utf-8-sig')
def part(text, start, end):
    return text[text.index(start):text.index(end, text.index(start))]

with tempfile.TemporaryDirectory() as folder:
    tmp = Path(folder)
    shutil.copy(cache/'newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll', tmp)
    dyn = read('Helper/ModernDynamic.cs')
    seg_cls = part(dyn, '    public class DynamicTextSegment', '    public class ModernDynamicItem')
    fix_url = part(dyn, '        internal static string FixUrl', '        static string TimeText')
    parse_seg = part(dyn, '        static List<DynamicTextSegment> ParseSegments', '        static string CleanTitle')
    hist = read('Pages/User/MyHistroryPage.xaml.cs')
    fmt_time = part(hist, '        private static string FormatViewTime', '        long _viewAt = 0;')
    parse_seg = parse_seg.replace('static List<DynamicTextSegment> ParseSegments', 'public static List<DynamicTextSegment> ParseSegments', 1)
    fmt_time = fmt_time.replace('private static string FormatViewTime', 'public static string FormatViewTime', 1)
    fmt_time = fmt_time.replace('private static string FormatProgress', 'public static string FormatProgress', 1)
    code = 'using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing Newtonsoft.Json.Linq;\nnamespace BiliBili.UWP.Helper {\n' \
        + seg_cls + '\npublic static class Harness {\n' + fix_url + '\n' + parse_seg + '\n' + fmt_time + '\n}\n}\n'
    (tmp/'Harness.cs').write_text(code, encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC', 'csc.exe'), '/nologo', '/codepage:65001', '/r:Newtonsoft.Json.dll',
        '/out:tests.exe', str(root/'Regression3109.cs'), 'Harness.cs'], cwd=tmp, check=True)
    subprocess.run([str(tmp/'tests.exe')], cwd=tmp, check=True)
