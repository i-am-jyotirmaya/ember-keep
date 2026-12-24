"""Audit an offline APK/AAB or a LevelPlay diagnostic APK using Unity's Android tools."""
import argparse
import json
import re
import subprocess
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RESOURCES = ROOT / "Assets/Emberkeep/Resources/Emberkeep"


def require(ok, message):
    if not ok:
        raise SystemExit("FAIL  " + message)
    print("PASS ", message)


def check(apk, aapt, suite=False, gameplay=False, offline=False):
    settings = json.loads((RESOURCES / "Ads.json").read_text())
    family = json.loads((RESOURCES / "FamilyReview.json").read_text())
    require(settings["mode"] == "LocalTest" and not any(settings[k] for k in (
        "releaseVerified", "privacyVerified", "sdkVerified", "familyDeliveryPermitted",
        "familyInventoryVerified", "androidAppKey", "rewardedId", "interstitialId", "shortInterstitialId",
        "familyInterstitialId")) and not family["certifiedVersions"], "Test-only configuration and empty IDs")
    bundle = apk.suffix.lower() == ".aab"
    if bundle:
        require(not (suite or gameplay), "Only offline profiles are allowed in internal test bundles")
        player = aapt.parents[3]
        jar, = (player / "Tools").glob("bundletool-all-*.jar")
        command = [player / "OpenJDK/bin/java", "-jar", jar, "dump", "manifest", f"--bundle={apk}"]
    else:
        command = [aapt, "dump", "xmltree", apk, "--file", "AndroidManifest.xml"]
    tree = subprocess.check_output(command, text=True)
    if offline:
        require("android.permission.INTERNET" not in tree, "No Android internet permission")
        require("android.permission.ACCESS_NETWORK_STATE" not in tree, "No network state permission")
        require("androidx.emoji2.text.EmojiCompatInitializer" not in tree, "No startup emoji font download")
        require(not list(RESOURCES.glob("PlayVerifier.*")), "No purchase verifier configured")
    require("com.google.android.gms.permission.AD_ID" not in tree and "ACCESS_ADSERVICES_" not in tree,
            "No advertising ID or AdServices permissions in the merged manifest")
    require(not any(x in tree for x in ("AdsSdkInitializer", "IronsourceLifecycleProvider",
                                        "LevelPlayActivityLifecycleProvider")), "No known ad startup providers")
    if suite or gameplay:
        require("com.ironsource.mediationsdk.testSuite.TestSuiteActivity" in tree and
                re.search(r"android:debuggable[^=]*=true", tree), "Development APK contains native test suite")
    else:
        require(not any(x in tree for x in ("com.ironsource.", "com.unity3d.ads.", "com.google.android.gms.ads.")),
                "No ad components in the manifest")
    with zipfile.ZipFile(apk) as package:
        require(package.testzip() is None, "Archive integrity")
        guid = re.search(r"^guid: (\w+)", (RESOURCES / "Ads.json.meta").read_text(), re.M)[1]
        data = package.read(("base/" if bundle else "") + "assets/bin/Data/" + guid)
        start = data.index(b'{\n    "mode"')
        config = json.loads(data[start:data.index(b"}", start)+1])
        expected = settings.copy()
        if gameplay:
            expected.update(mode="LevelPlayGameplayTest", privacyUrl="", androidAppKey="2ae262495", shortBreaks=False,
                            rewardedId="iue0x9b0mw8z9oiq", interstitialId="axazrupzp7ibc5oe")
            require(expected == json.loads((ROOT / "Tools/LevelPlayGameplayTest.json").read_text()),
                    "Pinned gameplay units, no live approvals")
        elif suite:
            expected.update(mode="LevelPlayTest", rewarded=False, automatic=False, shortBreaks=False)
        require(config == expected, "Packaged configuration matches " + expected["mode"])
        pattern = r"[^/]+/dex/classes\d*\.dex" if bundle else r"classes\d*\.dex"
        code = [n for n in package.namelist() if re.fullmatch(pattern, n)]
        require(bool(code), "Android bytecode present")
        if suite or gameplay:
            for term in (b"/testSuite/TestSuiteActivity;", b"/ironsource/unity/androidbridge/", b"/unity3d/ads/UnityAds;"):
                require(any(term in package.read(name) for name in code), f"Native test build includes {term.decode()}")
            return
        for name in code:
            data = package.read(name)
            for term in (b"Lcom/ironsource/", b"Lcom/unity3d/ads/", b"Lcom/unity3d/mediation/",
                         b"Lcom/google/android/gms/ads/identifier/AdvertisingIdClient;"):
                require(term not in data, f"{name} excludes {term.decode()}")


if __name__ == "__main__":
    version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    sdk = Path("/Applications/Unity/Hub/Editor") / version / "PlaybackEngines/AndroidPlayer/SDK"
    parser = argparse.ArgumentParser()
    parser.add_argument("apk", type=Path, nargs="?", default=ROOT / "Builds/Android/Emberkeep-TestAds.apk")
    parser.add_argument("--aapt2", type=Path, default=sdk / "build-tools/36.0.0/aapt2")
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--offline", action="store_true", help="Require an offline package with no internet or network state permissions (build 2 onward)")
    modes.add_argument("--gameplay", action="store_true", help="Verify native gameplay test ads")
    modes.add_argument("--suite", action="store_true", help="Verify an Android LevelPlay development APK")
    args = parser.parse_args()
    check(args.apk, args.aapt2, args.suite, args.gameplay, args.offline)
