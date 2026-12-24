"""Read-only checks for Emberkeep Android builds using Unity's Android module."""
import argparse
import os
from pathlib import Path
import re
import struct
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile


ROOT = Path(__file__).resolve().parents[1]
ANDROID = "{http://schemas.android.com/apk/res/android}"
PAGE = 16384
ACTIVITY = "com.unity3d.player.UnityPlayerGameActivity"
LANDSCAPE = {"6", "11", "sensorLandscape", "userLandscape"}


def field(pattern, text):
    match = re.search(pattern, text, re.MULTILINE)
    if not match:
        raise ValueError(f"Missing build field {pattern}")
    return match[1]


def run(player, *args):
    result = subprocess.run(
        args, capture_output=True, text=True, timeout=120,
        env=dict(os.environ, JAVA_HOME=str(player / "OpenJDK"), LC_ALL="C"))
    if result.returncode:
        raise ValueError(f"{Path(args[0]).name} failed. Check the toolchain and artifact format.")
    return result.stdout


def page_compatible(stream):
    """Check ELF64 PT_LOAD offsets and partially protected writable segments."""
    head = stream.read(64)
    if head[:6] != b"\x7fELF\x02\x01":
        return False
    offset, = struct.unpack_from("<Q", head, 32)
    size, count = struct.unpack_from("<HH", head, 54)
    if size != 56:
        return False
    stream.seek(offset)
    writable, relro = [], []
    loads = 0
    for _ in range(count):
        kind, flags, off, va, _, _, mem, align = struct.unpack("<II6Q", stream.read(size))
        if kind == 1:  # PT_LOAD
            if align < PAGE or (va - off) % PAGE:
                return False
            if flags & 2:
                writable.append((va, va + mem))
            loads += 1
        elif kind == 0x6474E552:  # PT_GNU_RELRO
            relro.append(va + mem)
    return loads > 0 and not any(
        end % PAGE and start < end < stop
        for end in relro for start, stop in writable)


def apk_checks(player, file, check):
    tools = player / "SDK" / "build-tools"
    versions = [d for d in tools.iterdir() if re.fullmatch(r"\d+\.\d+\.\d+", d.name)]
    if not versions:
        raise ValueError("Missing stable Android SDK Build Tools")
    tools = max(versions, key=lambda p: tuple(map(int, p.name.split("."))))
    data = run(player, tools / "aapt2", "dump", "badging", file)
    signers = run(player, tools / "apksigner", "verify", "--print-certs", file)
    check("Android Debug" not in signers, "Non-debug certificate", "APK uses an Android debug certificate")
    run(player, tools / "zipalign", "-c", "-P", "16", "4", file)
    check(True, "APK ZIP alignment")
    check("application-debuggable" not in data, "Debuggable flag off")
    tree = run(player, tools / "aapt2", "dump", "xmltree", file, "--file", "AndroidManifest.xml")
    # Only examine the Unity activity. SDKs can declare other activities.
    components = re.split(r"^\s*E: ", tree, flags=re.MULTILINE)
    unity = next((part for part in components if part.startswith("activity ") and
                  f'android:name(0x01010003)="{ACTIVITY}"' in part), "")
    value = re.search(r'android:screenOrientation\([^)]*\)="?(\w+)', unity)
    check(value and value[1] in LANDSCAPE, "Both landscape directions only",
          "Check the Unity activity and disable both portrait directions")
    return (field(r"^package: name='([^']+)'", data), int(field(r"versionCode='(\d+)'", data)),
            int(field(r"^targetSdkVersion:'(\d+)'", data)),
            re.findall(r"^uses-permission[^:]*: name='([^']+)'", data, re.MULTILINE))


def bundle_checks(player, file, check):
    jdk = player / "OpenJDK" / "bin"
    jars = list((player / "Tools").glob("bundletool-all-*.jar"))
    if len(jars) != 1:
        raise ValueError("Expected one bundletool-all JAR in AndroidPlayer/Tools")
    tool = [jdk / "java", "-jar", jars[0]]
    source = f"--bundle={file}"
    run(player, *tool, "validate", source)
    check(True, "Bundle structure verified by bundletool")
    data = ET.fromstring(run(player, *tool, "dump", "manifest", source))
    app = data.find("application")
    sdk = data.find("uses-sdk")
    if app is None or sdk is None:
        raise ValueError("Missing base application or SDK declaration")
    check(app.get(ANDROID+"debuggable", "false") == "false", "Debuggable flag off")
    unity = next((item for item in app.findall("activity")
                  if item.get(ANDROID+"name") == ACTIVITY), None)
    check(unity is not None and unity.get(ANDROID+"screenOrientation") in LANDSCAPE,
          "Both landscape directions only", "Check the Unity activity and disable both portrait directions")
    config = run(player, *tool, "dump", "config", source)
    extraction = app.get(ANDROID+"extractNativeLibs")
    if extraction == "true" or (extraction is None and "PAGE_ALIGNMENT_" not in config):
        print("REVIEW  Verify native library compression and ZIP alignment on Play-generated APKs.")
    else:
        check("PAGE_ALIGNMENT_16K" in config, "16 KB delivery alignment requested")
    sig = run(player, jdk / "jarsigner", "-J-Duser.language=en", "-verify",
              "-verbose:summary", "-certs", file)
    check("jar verified." in sig and "unsigned entries" not in sig and
          "Android Debug" not in sig, "Bundle signature verified",
          "Bundle needs a complete, verifiable non-debug upload signature")
    return (data.attrib["package"], int(data.attrib[ANDROID+"versionCode"]),
            int(sdk.attrib[ANDROID+"targetSdkVersion"]),
            [p.get(ANDROID+"name", "") for p in data if p.tag.startswith("uses-permission")])


def inspect(args):
    file = args.artifact.resolve(strict=True)
    if file.suffix not in (".apk", ".aab") or not zipfile.is_zipfile(file):
        raise ValueError("Expected a built .apk or .aab")
    version = field(r"^m_EditorVersion: (\S+)", (ROOT/"ProjectSettings/ProjectVersion.txt").read_text())
    player = args.android_player or Path("/Applications/Unity/Hub/Editor") / version / "PlaybackEngines/AndroidPlayer"
    settings = (ROOT/"ProjectSettings/ProjectSettings.asset").read_text()
    identifiers = field(r"^  applicationIdentifier:\n((?:    .+\n)+)", settings)
    expected = field(r"^    Android: (\S+)", identifiers)
    expected_code = int(field(r"^  AndroidBundleVersionCode: (\d+)", settings))
    failures = []

    def check(ok, label, failure=None):
        if not ok:
            failures.append(label)
        print("PASS   " if ok else "BLOCK  ", (label if ok else failure or label).rstrip())

    print(f"{file.name}   {file.stat().st_size / 1e6:.1f} MB on disk")
    bundle = file.suffix == ".aab"
    check(bundle, "Android App Bundle for Play", "Build an Android App Bundle (.aab) for Play")
    package, code, target, permissions = (bundle_checks if bundle else apk_checks)(player, file, check)
    check(package == expected, f"Package {package}", f"Package {package} differs from project {expected}")
    check(0 <= args.last_code < code <= 2100000000 and code == expected_code,
          f"Code {code} matches project and exceeds previous upload {args.last_code}",
          f"Code {code} must match project {expected_code} and exceed previous upload {args.last_code}")
    check(target >= 36, f"Target API {target} (December 2026 phone minimum 36)")
    print("REVIEW  Manifest permissions:", ", ".join(sorted(set(permissions))) or "none")
    if re.search(r"^  cloudProjectId: +\S+", settings, re.MULTILINE):
        print("REVIEW  Unity Cloud ID present. Verify Android profile diagnostics and Data safety.")
    if any(path.stat().st_mtime > file.stat().st_mtime for path in (ROOT/"Assets/Emberkeep").rglob("*.cs")):
        print("REVIEW  Newer C# source found. Verify the build revision before sharing.")
    with zipfile.ZipFile(file) as archive:
        names = archive.namelist()
        libs = [n for n in names if re.fullmatch(r"(?:[^/]+/)?lib/[^/]+/[^/]+\.so", n)]
        abis = {n.split("/")[-2] for n in libs}
        check("arm64-v8a" in abis and ("x86" not in abis or "x86_64" in abis),
              "64-bit ABI coverage " + ", ".join(sorted(abis)))
        wide = [n for n in libs if n.split("/")[-2] in {"arm64-v8a", "x86_64"}]
        bad = []
        for name in wide:
            with archive.open(name) as stream:
                if not page_compatible(stream):
                    bad.append(name)
        check(wide and not bad, f"16 KB LOAD and RELRO for {len(wide)} native libraries " + ", ".join(bad))
        for font in ["Lilita-OFL.txt", "Lato-OFL.txt"]:
            original = (ROOT / "Documentation" / font).read_bytes()
            check(any(n.endswith("/"+font) and archive.read(n) == original for n in names),
                  f"Packaged {font} matches project notice", f"Missing or outdated {font}")
    if failures:
        print(f"{len(failures)} local release checks blocked. See Documentation/GooglePlay.md.")
    else:
        print("Local checks passed. Verify the upload certificate, device behavior and Play Console separately.")
    return int(bool(failures))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("artifact", type=Path)
    parser.add_argument("--last-code", type=int, default=0, help="highest code used on any Play track")
    parser.add_argument("--android-player", type=Path, help="Unity AndroidPlayer folder for a custom installation")
    try:
        sys.exit(inspect(parser.parse_args()))
    except (OSError, ValueError, KeyError, subprocess.TimeoutExpired, zipfile.BadZipFile,
            struct.error, ET.ParseError) as error:
        parser.error(str(error))
