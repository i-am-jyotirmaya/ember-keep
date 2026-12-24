"""Build an Android development APK with the pinned gameplay test units in the open Unity editor."""
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
asset = ROOT / "Assets/Emberkeep/Resources/Emberkeep/Ads.json"
profile = ROOT / "Tools/LevelPlayGameplayTest.json"
apk = Path("Builds/Android/Emberkeep-GameplayAds.apk")


def unity(*args):
    subprocess.run(["unity", "command", *args, "--caller", "plugin", "--skill",
                    "levelplay-unity-integration", "--format", "json"], cwd=ROOT, check=True)


def refresh():
    unity("script", "eval", 'UnityEditor.AssetDatabase.ImportAsset("Assets/Emberkeep/Resources/Emberkeep/Ads.json", '
          'UnityEditor.ImportAssetOptions.ForceSynchronousImport); return "Ads imported";')


def build():
    original = asset.read_bytes()
    if json.loads(original)["mode"] != "LocalTest":
        raise SystemExit("Expected the offline LocalTest defaults.")
    test = profile.read_bytes()
    previous = (ROOT / apk).stat().st_mtime_ns if (ROOT / apk).exists() else None
    try:
        asset.write_bytes(test)
        refresh()
        unity("build", "run", "--target", "Android", "--options", '["Development","DetailedBuildReport"]',
              "--output-path", str(apk), "--confirm", "--wait")
    finally:
        if asset.read_bytes() == test:
            asset.write_bytes(original)
            refresh()
    if (ROOT / apk).stat().st_mtime_ns == previous:
        raise SystemExit("No fresh APK produced.")
    subprocess.run([sys.executable, "Tools/check_test_ads.py", "--gameplay", str(apk)], cwd=ROOT, check=True)


if __name__ == "__main__":
    build()
