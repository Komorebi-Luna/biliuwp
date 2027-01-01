"""Regression tests for 3.10.9.12 dynamic card parsing and detail hydration."""
from pathlib import Path
import os, shutil, subprocess, tempfile

root = Path(__file__).resolve().parent
app = root.parent/'BiliBili.UWP'
cache = Path(os.environ.get('NUGET_PACKAGES', Path.home()/'.nuget/packages'))

with tempfile.TemporaryDirectory() as folder:
    tmp = Path(folder)
    shutil.copy(cache/'newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll', tmp)
    src = (app/'Helper/ModernDynamic.cs').read_text(encoding='utf-8-sig')
    body = src[src.index('    public class ModernDynamicPage'):src.rindex('\n}')]
    header = '''using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;
namespace Windows.UI { public struct Color { public static Color FromArgb(byte a, byte r, byte g, byte b) { return new Color(); } } }
namespace Windows.UI.Xaml { public enum Visibility { Visible, Collapsed } }
namespace Windows.UI.Xaml.Media { public class SolidColorBrush { public SolidColorBrush(Windows.UI.Color c) { } } }
namespace BiliBili.UWP.Helper {
    public enum LogType { ERROR }
    public static class LogHelper { public static void WriteLog(string msg, LogType t, Exception ex) { System.Console.WriteLine("LOG: " + msg + " -> " + ex); } }
    public static class WebAuth {
        public static Func<string, bool, Task<JObject>> Handler;
        public static Task<JObject> GetJsonAsync(string url, bool wbi = false) { return Handler(url, wbi); }
    }
}
'''
    (tmp/'ModernDynamic.cs').write_text(header + 'namespace BiliBili.UWP.Helper {\n' + body + '\n}\n', encoding='utf-8-sig')
    shutil.copy(root/'Fixtures/dyn_opus_detail.json', tmp)
    shutil.copy(root/'Fixtures/dyn_stub_cards.json', tmp)
    subprocess.run([os.environ.get('CSC', 'csc.exe'), '/nologo', '/codepage:65001', '/r:Newtonsoft.Json.dll',
        '/out:tests.exe', str(root/'Regression3112.cs'), 'ModernDynamic.cs'], cwd=tmp, check=True)
    subprocess.run([str(tmp/'tests.exe'), str(tmp)], cwd=tmp, check=True)
