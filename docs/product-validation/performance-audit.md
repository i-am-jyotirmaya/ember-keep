# Technical and device audit

**Scope** — Local runs on 25 December 2026. See [test record](implementation-progress.md) for provenance. Hardware scores remain provisional.

## Environment and method

- Host reported Apple M6, 24 GiB RAM, macOS 27.0 build 26A425, arm64. Unity 6000.7.1f1, StandaloneOSX target, CLI 1.4.0 and Pipeline 1.2.0. `SampleScene` was already loaded. Editor tests ran in Play Mode. Combat clocks in simulations are independent of wall time.
- Existing `Builds/Android/Emberkeep-TestShop.apk`, package `com.littlehavocgames.emberkeep.testshop`, v1.0 code 3. AAPT reports minimum API 26, target 36, arm64-v8a. SHA-256 `7c33563cd77375e5c436020d822d3a3b0bda9966ee16f0339ca621424c2e29df`. Filename and behavior match the recent local work. Source equivalence has not been established.
- Temporary Android 17 API 37 ARM64 AVD, headless, no audio output, one guest CPU visible, MemTotal 4,009,484 KiB, 300 dpi, emulator reported ANGLE/SwiftShader. The same AVD ran 1600×720 then a 1200×900 size override. The latter tests layout only. Evidence comes from ADB taps and swipes, `am start -W`, timestamped `screencap`, `dumpsys meminfo`, `top`, logcat and SurfaceFlinger layer time statistics.
- No physical handset, iOS, real tablet, thermal test, GPU counter, Unity profiler trace, network intercept or manual finger-to-photon measurement. Reported settings and prior repository QA do not establish compatibility.

## Results

| Check | Observation | Limits and next action |
|---|---|---|
| Startup G1 | First cold Activity reported 1,755 ms. Android's first-use fullscreen prompt intercepted focus. After dismissal I restarted the process before answering age. Second cold Activity reported 175 ms. The sample at +6.459 s showed loading and the next at +8.130 s showed age. [Samples](evidence/emulator-startup.csv) | Activity time is not time to play. Screenshots perturb timing. Measure clean install, cold process and warm resume separately. |
| Pacing T1 | Retry SurfaceView at 1600×720 averaged 9.705 FPS over 50 samples. Median and p95 presentation buckets were 102/114 ms. Checkpoint restore at 1200×900 averaged 10.509 FPS over 104 samples, 94/102 ms. [Nonzero buckets](evidence/emulator-frame-buckets.csv) | Short software-rendered windows with different workload and sampling overhead. The first includes screenshot and CPU sampling. Do not compare resolutions as an intervention. The main loop caps time at 80 ms per update, so long frames can also slow simulated time. |
| CPU and memory T1 | Three `top` samples were 96% each on the one-vCPU guest. PSS was 281,616 KiB at age choice, 290,285 KiB in Cinder, 287,168 KiB after the 4:3 restart and fight. | Different process states, no leak conclusion. Guest graphics accounting returned zero. GPU use, energy and pressure on low-memory devices remain unknown. |
| Rendering and physics T1 | Target 60 FPS. Android sets URP render scale 0.85 and 2× MSAA when the current asset is URP. UI stays at display resolution. `Inlay` reuses overlay images, expanding at demand peaks. `Siege` substeps to at most 10 ms. Dragon contact uses pose-dependent ellipsoid tests with 1.16× radii. | Profile canvas rebuilds, translucent overdraw, rig projection and pool high-water marks during paired storms. Do not replace the collision system without a measured cost or unfair misses. |
| Allocation and I/O T1 | `Lookout.Initialize` and `Soundtrack.Initialize` synchronously request multiple resources. `Hud.Render` formats dynamic strings. `ProgressBook.Observe` can flush an award then call `Wallet.Earn` once per gem. `SkyProgress.Save` serializes a full profile. | Plausible spikes only. Measure GC.Alloc, PlayerPrefs time, import settings and peak memory before changing persistence. Preserve reward and checkpoint ordering. |
| Size T1 | APK 221,214,594 bytes, about 211 MiB. Compressed ZIP entries under `assets/bin` contribute 184,212,973 bytes and ARM64 libraries 32,542,485. Source `Assets/Emberkeep` occupies about 248 MiB including 37 MiB of audio in Resources. | APK is not a Play download estimate. Get a build report and identify the largest textures and audio by delivered size. Compare readable text and art after any compression change. |
| Audio G4 | 60 WAV assets found. Twelve sampled clips including Guard, Return, Damage, Launch, Warn, Splat and both new battle tracks had no full-scale samples. Damage peaked near −0.64 dBFS. | Clip peaks do not prove a clean mix. Check speakers, low volume, interruptions, mute persistence, simultaneous warning and impact audibility. |
| Display and lifecycle G4 | Real Android UI via injected events worked for net, aim, guard, loss and retry. Home → relaunch showed [Paused](evidence/resume.jpg). After force-stop, a [checkpoint](evidence/continue.jpg) led to [Cinder](evidence/restore.jpg) with five hearts, five eggs and four diamonds. No Unity:E or AndroidRuntime:E entries appeared in the sampled log. | One route only. Check cutouts, gesture bars, left-handed layout, concurrent touches, canceled touch, orientation, mid-reward suspension, audio focus and memory reclaim. `LandscapeGate` blocks a viewport narrower than its height. |
| Offline and privacy A1 | All 15 `Tools/check_test_ads.py --offline` checks passed on this file. No internet or network-state permissions, known ad initializers, AD_ID or configured verifier. The no-answer route showed no ad. | Static archive checks cannot verify every SDK behavior. Repeat for the actual candidate, including traffic accounting, before changing privacy statements. |

## Save integrity

**P0 F1, reproducible with synthetic data.** In Unity I constructed `SkyProgress(new ProgressBook(false), snapshot)`, then a level-zero `Siege` with seed 1234, the new wallet and that profile. No real save file was edited. The synthetic constructor loads the same profile type used by the persistent JSON path.

| Snapshot | Result |
|---|---|
| `{}` | Arrival |
| `{"purchases":{"crafted":[]}}` | IndexOutOfRangeException |
| `{"purchases":{"crafted":[0]}}` | IndexOutOfRangeException |
| `{"purchases":{"crafted":[0,0,0,0,0,0]}}` | Arrival |

`SkyProgress.cs:123–130` normalizes several arrays. `KeeperGoods.cs:101` reads `Paid.crafted[(int)slot]` unconditionally. `Expedition.cs:53` requests armor when the duel begins. Incoming server balances have a length check, cached balances can bypass it. The exception was caught by the probe. It demonstrates an encounter blocker for these inputs, without establishing an OS crash, a broken normal save or an incidence rate.

Preserve original data for recovery. Normalize malformed cached ranks before any access, copy known valid indices, never promote unknown ownership, keep unrelated wallet and progress fields intact. Exercise zero to five slots, null, missing, six, extra slots, a pending spend, an older legitimate save and repeated reloads. Verify a crafted purchase survives and no free rank appears. Keep remote verification strict.

## Device gates for Checkpoints 2 and 4

Use the same candidate, encounter seed, ambient conditions and recording policy before and after. Sample at least one physical 3–4 GB ARM64 phone if available, a mainstream phone with cutout and a 4:3 tablet. Include an older supported OS and current Android. If unavailable, record an open gate.

1. Repeat cold and warm starts five times per device. Report the median and range to interactive control. Trace the studio, scene load and menu separately.
2. Capture 60 seconds each of early combat, a paired volley, dense elemental effects and repeated result/atlas navigation. Use Unity CPU, GPU, Memory and Rendering Profiler on a development build, then confirm release pacing with Android frame traces. Report frame p50/p95/p99, long-frame fraction, GC bytes/frame, CPU/GPU time, batches, pool growth and PSS.
3. Provisional floor on a supported low-end device is sustained 30 FPS, p95 ≤40 ms and no recurring >100 ms interaction stalls. Aim for 60 on mid-range. Inspect slow sessions separately using [Android vitals guidance](https://developer.android.com/topic/performance/vitals/slow-session). Film 20 releases and guards with a high-speed camera and separate designed cooldown from input-to-first-feedback.
4. Repeat a 20-minute warm loop on battery at fixed brightness. Log temperature trend, drain, clock throttling and memory after five returns to the same screen. Check system kill and reload at tutorial, forge, reward, Night Watch and revive. Reconcile inventory and check for duplicate payouts. No graphics downgrade, save debounce or battery claim is justified yet.
