"""Exercise real player methods with deterministic stand-ins for WinRT UI and the network."""
import os, re, subprocess, tempfile
from xml.etree import ElementTree as ET
from pathlib import Path

tests = Path(__file__).resolve().parent
app = tests.parent / "BiliBili.UWP"
player = (app / "Pages/PlayerPage.xaml.cs").read_text(encoding="utf-8-sig")
mtc = (app / "Controls/DanmakuMTC.cs").read_text(encoding="utf-8-sig")
# The toolbar must contain the same rates as the settings panel, highest at the top.
settings = ET.parse(app/"Pages/PlayerPage.xaml")
combo = next(e for e in settings.iter() if e.get("{http://schemas.microsoft.com/winfx/2006/xaml}Name") == "cb_Rate")
presets = [float(e.get("Tag")) for e in combo]
preferences = (app/"Helper/PlayerPreferences.cs").read_text(encoding="utf-8-sig")
rates = re.search(r"Defaults = \{ ([0-9., ]+) \}", preferences)
assert "PlayerPreferences.All(SettingHelper.CustomSpeeds)" in mtc and "PlayerPreferences.All(SettingHelper.CustomSpeeds)" in player
assert rates and [float(n) for n in rates[1].split(",")] == sorted(presets, reverse=True)
assert len(set(presets)) == 9 and min(presets) == 0.5 and max(presets) == 4
print("PASS toolbar presets match settings in descending order", flush=True)

def method(marker, source=player):
    start = source.index(marker)
    end = source.index("\n        }", start)
    return source[start:end+10] + "\n"

methods = method("private void SubtitleTimer_Tick") + method("private bool TrySetRateFromText")
methods += method("private async void MediaPlayer_MediaEnded").replace("Task.Delay(3000)", "countdown.Task")
controls = method("public void HideSubtitle", mtc)
controls += method("public void ShowSubtitle", mtc)
controls += method("public void SetRateDisplay", mtc) + method("void UpdateSpeedDisplay", mtc)
methods += method("private void SyncRateControls")
methods += method("private void RateCombo_SelectionChanged")
methods += method("private void RateInput_LostFocus")
methods += method("private void MTC_RateSelected")
for marker in ["private async Task LoadSubtitleMenuAsync", "private void ResetSubtitleMenu",
               "private async Task ChangeQualityAsync", "private async Task LoadQualities"]:
    methods += method(marker)

harness = (tests/"Regression31098.cs").read_text(encoding="utf-8-sig")

harness = harness.replace("// PLAYER",methods).replace("// MTC",controls)
with tempfile.TemporaryDirectory() as folder:
    work = Path(folder)
    (work/"Check.cs").write_text(harness, encoding="utf-8-sig")
    subprocess.run([os.environ.get("CSC","csc.exe"),"/nologo","/nowarn:0649,0169","/codepage:65001","/out:tests.exe","Check.cs"],cwd=work,check=True)
    subprocess.run([str(work/"tests.exe")],cwd=work,check=True)
