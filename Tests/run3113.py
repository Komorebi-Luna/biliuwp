"""Unit tests for pure update logic extracted from Helper/UpdateService.cs."""
from pathlib import Path
import os, shutil, subprocess, tempfile

root = Path(__file__).resolve().parent
app = root.parent/'BiliBili.UWP'
cache = Path(os.environ.get('NUGET_PACKAGES', Path.home()/'.nuget/packages'))

with tempfile.TemporaryDirectory() as folder:
    tmp = Path(folder)
    shutil.copy(cache/'newtonsoft.json/13.0.3/lib/net45/Newtonsoft.Json.dll', tmp)
    src = (app/'Helper/UpdateService.cs').read_text(encoding='utf-8-sig')
    models = src[src.index('    public class UpdateReleaseInfo'):src.index('    public static class UpdateService')]
    pure_start = src.index('        #region 纯逻辑（可单元测试）') + len('        #region 纯逻辑（可单元测试）')
    pure_end = src.index('        #endregion', pure_start)
    pure = src[pure_start:pure_end]
    # SelectPendingReleases uses IsFourPartTag? no; ParseManifest etc pure. GetMsixCandidates/GetExpectedSha256 also pure.
    extra_start = src.index('        public static List<string> GetMsixCandidates(')
    extra_end = src.index('        public static async Task<string> MeasureBestLinkAsync', extra_start)
    extra = src[extra_start:extra_end]
    header = '''using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;
''' + models + '''
namespace BiliBili.UWP.Helper
{
    public static class UpdateService
    {
        public const string RepoOwner = "Komorebi-Luna";
        public const string RepoName = "biliuwp";
        public const string PackageName = "BiliUWP.NativeRepair";
        public const string PackagePublisher = "CN=BiliUWP Native Repair";
'''
    footer = '\n    }\n}\n'
    (tmp/'PureUpdate.cs').write_text(header + pure + '\n' + extra + footer, encoding='utf-8-sig')
    subprocess.run([os.environ.get('CSC', 'csc.exe'), '/nologo', '/codepage:65001', '/r:Newtonsoft.Json.dll',
        '/out:tests.exe', str(root/'Regression3113.cs'), 'PureUpdate.cs'], cwd=tmp, check=True)
    subprocess.run([str(tmp/'tests.exe')], cwd=tmp, check=True)
