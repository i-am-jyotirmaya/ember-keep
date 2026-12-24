"""Rebuild the Shattered Sky score, environments and page turn with Python 3 and NumPy.

Run from any directory. Pass --out <directory> to audition without updating Unity.
The original menu theme and its musical cues remain in score.py.
"""
import argparse
import wave
from functools import lru_cache
from pathlib import Path

import numpy as np


RATE = 32000
TAU = 2 * np.pi
ROOT = Path(__file__).resolve().parents[1] / "Assets/Emberkeep/Resources/Emberkeep/Audio"


def time(seconds):
    return np.arange(round(RATE * seconds)) / RATE


def band(t, lo, hi, seed):
    rng = np.random.default_rng(seed)
    freq = np.fft.rfftfreq(len(t), 1/RATE)
    filt = 1/np.sqrt((1 + (freq/hi)**6) * (1 + (lo / np.maximum(1, freq))**6))
    signal = np.fft.irfft(np.fft.rfft(rng.normal(size=len(t))) * filt, n=len(t))
    return signal/signal.std()


def edge(t, attack, release):
    return np.minimum(1, t/attack) * np.minimum(1, (t[-1]-t)/release)


def mix(track, pos, signal, gain):
    # Notes and room tails spilling over the bar line belong at the loop head.
    start = round(pos * RATE) % len(track)
    n = min(len(track)-start, len(signal))
    track[start:start+n] += gain * signal[:n]
    if n < len(signal):
        track[:len(signal)-n] += gain * signal[n:]


def hall(dry, seconds, level):
    t = time(seconds)
    response = band(t, 145, 4600, 110) * edge(t, .046, .12) * np.exp(-6*t/seconds)
    response[:round(.021*RATE)] = 0
    response /= np.linalg.norm(response)
    for delay, gain in ((.033, .4), (.052, -.26), (.087, .32), (.112, .28)):
        response[round(delay*RATE)] += gain
    wet = np.fft.irfft(np.fft.rfft(dry) * np.fft.rfft(response, n=len(dry)), n=len(dry))
    return dry + wet * (level * dry.std()/wet.std())


def export(out, name, signal, rms=.15, loop=True):
    signal = signal - signal.mean()
    signal = .90 * np.tanh(signal * (rms/.86/signal.std()))
    if not loop:
        signal *= edge(np.arange(len(signal))/RATE, .003, .025)
    pcm = (signal * 32767).round().astype("<i2")
    with wave.open(str(out / (name+".wav")), "wb") as f:
        f.setparams((1, 2, RATE, 0, "NONE", "NONE"))
        f.writeframes(pcm.tobytes())
    print(f"{name:18s} {len(pcm)/RATE:5.2f} s   {20*np.log10(signal.std()):5.1f} dB RMS")


@lru_cache(maxsize=512)
def note(kind, midi, length):
    t = time(length)
    f = 440 * 2**((midi-69)/12)
    p = TAU * f * t
    bend = np.sin(TAU * (4.86 + midi%5*.12) * t) * np.minimum(1, t*4)
    if kind in ("harp", "glass"):
        decay = 2.65 if kind == "harp" else 1.41
        upper = 3.009 if kind == "harp" else 2.727
        tone = .59*np.sin(p) + .32*np.sin(p*1.0024)
        tone += .38*np.sin(2.001*p)*np.exp(-2*t) + .2*np.sin(upper*p)*np.exp(-5*t)
        tone += .16*np.sin(4.021*p)*np.exp(-14*t)
        return tone * edge(t, .006, .16) * np.exp(-decay*t)
    if kind == "pipe":
        p += .19*bend - .84*(1-np.exp(-34*t))
        tone = np.sin(p) + .13*np.sin(2*p) + .22*np.sin(3*p)
        tone += .057*band(t, 1200, 5400, midi)
        return tone * edge(t, .079, .17) * (.83+.11*bend) * np.exp(-.82*t)
    if kind == "fiddle":
        # Alternating down- and up-bows with a small scoop and a resin attack.
        p += .12*bend - .36*(1-np.exp(-91*t))
        tone = np.zeros_like(t)
        for i in range(1, min(13, int(13000/f))):
            harmonic = (np.sin(i*p+.26*i) + np.sin(i*p*1.004) + np.sin(i*p*.996+1.14))/3
            tone += harmonic * (1.11 / i**.91)
        tone += .058*band(t, 1380, 7050, midi)*np.exp(-26*t)
        return tone * edge(t, .012, .068)*np.exp(-3.38*t)
    if kind in ("horn", "brass"):
        p += .085*bend - 1.5*(1-np.exp(-46*t))
        s = p * 1.004
        bright = 1.3 if kind == "brass" else .6
        color = bright*(.35 + .65*(1-np.exp(-37*t))) * np.exp(-1.15*t)
        tone = np.sin(p) + .41*np.sin(s)
        tone += .61*np.sin(2*p)*(.5+color) + .3*np.sin(2*s)
        tone += color*(.66*np.sin(3*p) + .43*np.sin(4*s) + .25*np.sin(5*p) + .16*np.sin(6*p))
        return tone * edge(t, .047, .11) * (.80+.06*bend) * np.exp(-.36*t)
    # A bowed section, from short repeated strokes to a soft sustained chord.
    sharp = kind == "stroke"
    attack, release = (.008, .064) if sharp else (.24, .32)
    tone = np.zeros_like(t)
    for i, detune in enumerate((-.0059, .0004, .0047)):
        x = p*(1+detune) + .16*bend + i*1.73
        x += .17*np.sin(TAU*(3.9+i*.28)*t+i*.31)
        tone += .31*np.sin(x) + .14*np.sin(2*x) + .085*np.sin(3*x) + .06*np.sin(4*x)
        tone += (.99 if sharp else .47)*(.07*np.sin(5*x)+.045*np.sin(7*x)+.041*np.sin(8*x))
    if sharp:
        tone = (tone + .08*band(t, 750, 5400, midi)*np.exp(-20*t)) * np.exp(-6*t)
    else:
        tone *= .85+.12*np.sin(4*t + midi)
    return tone * edge(t, attack, release)


@lru_cache(maxsize=48)
def drum(kind, variation):
    t = time(1.63)
    f = {"boom": 54, "tom": 92, "rim": 161, "snare": 189, "wash": 402}[kind] + variation*.74
    top = band(t, 4200, 10800, variation+821)
    if kind == "wash":
        return (top*.26 + .16*band(t, 2150, 7700, variation+64)) * edge(t, .003, .15)*np.exp(-3.4*t)
    if kind == "snare":
        rattle = band(t, 530, 6100, variation+918)
        tone = np.sin(TAU*f*t)*np.exp(-36*t)
        tone += (.45*rattle+.21*top)*np.exp(-17*t)
    else:
        decay = {"boom": 6.6, "tom": 9, "rim": 16}[kind]
        p = TAU * (f*t + 1.65*(1-np.exp(-42*t)))
        body = .92*np.sin(p) + .36*np.sin(1.48*p) + .23*np.sin(2.09*p)
        tone = body*np.exp(-decay*t)
        tone += .37*band(t, 160, 780, variation+14)*np.exp(-20*t)
        tone += .28*band(t, 820, 4900, variation+24)*np.exp(-64*t)
    return tone * edge(t, .002, .13)


# Voicings are root, fifth, octave, third/tension. All pieces share a home
# near D minor, so the five-note bell cue still fits the illustrations.
CHORDS = {
    "d": (38, 45, 50, 53), "B": (34, 41, 50, 53), "C": (36, 43, 48, 52),
    "F": (41, 48, 53, 57), "g": (31, 38, 46, 50), "A": (33, 40, 49, 52),
    "a": (33, 40, 48, 52), "E": (39, 46, 51, 55), "s": (33, 40, 50, 55),
    "D": (38, 45, 50, 54), "h": (34, 41, 49, 52), "f": (29, 36, 45, 48),
}


def reading(night):
    # Each entry is one slow bar, with a melody over the broken chord.
    # The title's A-C-D phrase becomes a question answered by the flute.
    if not night:
        sequence = "dBCFdgsABFCdgBad"
        melody = ((69,0,72,74),(77,0,74,0),(76,0,72,67),(69,0,0,0),
                  (65,0,67,69),(70,0,74,0),(72,0,67,0),(64,0,0,0),
                  (62,65,69,70),(72,0,69,0),(67,0,72,76),(74,0,0,0),
                  (70,0,67,62),(65,0,62,0),(60,0,64,67),(62,0,0,0))
    else:
        sequence = "gBdsgECAdEgdBgsA"
        melody = ((74,0,70,0),(69,0,65,0),(62,0,65,69),(67,0,0,0),
                  (62,0,67,70),(75,0,0,74),(72,0,67,0),(69,0,0,0),
                  (65,0,69,0),(67,0,63,0),(62,0,58,60),(62,0,0,0),
                  (70,0,69,65),(67,0,62,0),(64,0,62,0),(61,0,0,0))
    beat = .86 if night else .79
    track = np.zeros(round(RATE*beat*4*len(sequence)))
    for bar, name in enumerate(sequence):
        start = bar * 4 * beat
        chord = CHORDS[name]
        for i, key in enumerate(chord):
            mix(track, start-.18, note("veil", key+12, beat*4+.46), .105 if i else .18)
        for i, degree in enumerate((0, 1, 2, 3, 2, 1)):
            mix(track, start+i*beat/2, note("harp", chord[degree]+12, 2.1), .21 if not i else .097)
        for i, key in enumerate(melody[bar]):
            if not key:
                continue
            at = start + i*beat + (.025 if i%2 else 0)
            mix(track, at, note("glass", key, 2.96), .17)
            if 4 <= bar < 12:
                mix(track, at+.033, note("pipe", key, beat*(1 if i%2 else 1.38)), .132)
        if bar%4 == 3:
            mix(track, start+beat*3.5, note("glass", chord[1]+36, 2.08), .058)
    return hall(track, 3.6, .48)


# Eighth-note pulses. Four distinct phrases in each march, with new drum
# accents and high answers in the second half. Capital E denotes Eb major.
# (name, pulses/bar, pulse length, progression, drum pattern, lead phrases)
SCORES = [
    ("Windward", 6, .202, "ddBAdgBAEBCdgBAA", "B.tT.t",
     ((62,0,65,69,0,70), (69,0,0,65,0,62), (58,0,62,65,0,62), (61,0,0,64,0,0))),
    ("CinderRush", 8, .182, "dEdABgAAdEBdBgAA", "B.t.SBt.",
     ((62,0,62,65,69,0,67,65), (63,0,67,0,70,0,0,67), (69,0,65,0,62,0,0,0), (61,0,64,0,69,0,73,0))),
    ("NightCurrent", 8, .222, "gBdCgEddBgCdEBsA", "Bt..B.S.",
     ((74,0,70,69,67,0,0,0), (65,0,0,62,65,0,70,0), (69,0,0,65,62,0,0,0), (67,0,72,0,76,0,74,72))),
    ("Chainbreaker", 8, .194, "dEddBghAdgEdBgAA", "B.TSB.tS",
     ((50,0,50,0,57,58,57,0), (51,0,55,0,58,0,63,0), (62,0,57,53,50,0,53,0), (49,0,52,0,57,0,61,0))),
    ("LastEclipse", 7, .224, "dgEAdBghdEBAdgsA", "Bt.BtST",
     ((62,0,0,69,0,65,69), (70,0,67,62,0,67,70), (63,0,62,58,0,55,51), (57,0,52,49,0,52,57))),
]


def battle(piece):
    name, count, tick, chords, pattern, melody = SCORES[piece]
    boss = piece >= 3
    rng = np.random.default_rng(2027+piece)
    track = np.zeros(round(RATE*tick*count*len(chords)))
    # The lead picks up the phrase's contour when the progression changes.
    for bar, name in enumerate(chords):
        start = tick*count*bar
        chord = CHORDS[name]
        keys = tuple(k+12 for k in chord)
        beat = bar%4
        phrase = bar//4
        for key in keys:
            mix(track, start-.08, note("veil", key, count*tick+.25), .104 if boss else .091)
        mix(track, start, note("brass" if boss else "horn", chord[0], tick*3.2), .237)
        if beat == 0:
            mix(track, start, drum("wash", phrase), .26 if boss else .19)
        for i, hit in enumerate(pattern):
            at = start + tick*i + rng.uniform(-.005, .005)
            if hit != ".":
                instrument = {"B":"boom","T":"tom","t":"rim","S":"snare"}[hit]
                level = {"B":.48,"T":.29,"t":.17,"S":.3}[hit]
                mix(track, at, drum(instrument, i%4), level)
            if beat == 3 and i >= count-2:
                for offset in (0, .5):
                    mix(track, at+offset*tick, drum("tom" if not offset else "snare", i%4), .21)
            # Bowed ostinato. A lower open fifth replies off the beat.
            degree = ((0,1,2,0,3,1), (0,0,2,1,0,1,3,2), (0,1,2,3,1,2,3,1),
                      (0,0,1,2,0,1,3,2), (0,2,1,0,2,3,1))[piece][i]
            mix(track, at, note("stroke", keys[degree], tick*1.24), .28 if i%2==0 else .18)
            if phrase in (1,3) or boss:
                mix(track, at+tick*.51, note("stroke", keys[1], tick*.71), .12)
            # The first violin holds a pedal against the moving lower voices.
            # Broken semitones between D and Eb warn of an approaching boss.
            if phrase != 2 or boss:
                key = keys[3 if i%3 == 0 else 2] + 12
                if boss and i%3:
                    key = 74 if i%2 else (75 if name in "dEg" else 73)
                mix(track, at-.007, note("fiddle", key, tick*.96), .18 if boss else .126)
                if i%3 == 1 or boss and i%2 == 0:
                    mix(track, at+tick*.46, note("fiddle", key, tick*.65), .092)
            if (boss or piece==1) and i%2:
                mix(track, at+tick*.48, drum("rim", i%4), .133)
            if i in (0, count//2):
                mix(track, at, note("stroke", chord[0], tick*2.5), .35)
            motif = melody[beat]
            pitch = motif[i]
            if not pitch:
                continue
            # Keep the opening theme, then follow the chord with its answer.
            if name != chords[beat]:
                pitch = min([k+octave for k in keys for octave in (-12,0,12,24)], key=lambda k: abs(pitch-k))
            length = next((j-i for j in range(i+1,count) if motif[j]),count-i)
            lead = ("horn","brass","pipe","brass","brass")[piece]
            if phrase == 2 and not boss:
                lead = "pipe" if piece != 2 else "horn"
            level = .127 if lead=="brass" else .155
            mix(track, at, note(lead, pitch, tick*length+.04), level)
            if phrase in (1,3):
                mix(track, at, note("glass" if not boss else "stroke", pitch+12, tick*2), .095)
    return hall(track, 1.93 if boss else 1.49, .29 if boss else .21)


def ambience(region):
    # Each bed loops quietly behind the pages of a single island.
    t = time(12)
    rng = np.random.default_rng(733+region)
    swell = .65 + .18*np.sin(TAU*t/6) + .12*np.sin(TAU*t/4+.21)
    air = band(t, 120, 490, 770+region)
    y = .21*air*swell + .046*band(t, 1050, 5100, 730+region)
    if region in (0, 3, 8):
        # Small birds around the belfry, briar grove and morning garden.
        for pos in ((.9, 5.42, 8.63) if region!=3 else (.8, 2.9, 4.63, 7.1, 10.3)):
            pitch = rng.uniform(1500, 2310)
            for i in range(int(rng.integers(2, 5))):
                u = time(rng.uniform(.12, .235))
                f = pitch*rng.uniform(.9, 1.16)
                phase = TAU*f*(u+.042*np.sin(14*u)*u-.72*u*u)
                mix(y, pos+i*.24, np.sin(phase)*edge(u, .055, .1), .19)
        if region == 3:
            y += band(t, 480, 2500, 87)*swell**3*.26
        else:
            mix(y, 6.2, note("glass", 74 if region==8 else 62, 3.7), .19)
    elif region == 1:
        # Furnace roar under random, short-lived cinders.
        y += .3*band(t, 42, 152, 712)*swell
        u = time(.09)
        for pos in rng.uniform(0, 12, 88):
            crackle = rng.normal(size=len(u))*np.exp(-161*u)*edge(u,.001,.036)
            mix(y, pos, crackle, rng.uniform(.08, .45))
    elif region == 2:
        for pos, pitch in ((1.6,81),(2.7,86),(3.0,93),(7.6,88),(9.45,84)):
            mix(y, pos, note("glass", pitch, 3.25), .19)
        y += band(t, 540, 640, 72)*swell**4*.13
    elif region == 4:
        u = time(4.4)
        y += band(t, 580, 4700, 881)*swell*.144
        for pos, strength in ((.77, .84),(2.19,.34),(8.02,.67)):
            roll = band(u, 48, 137, round(111*pos))
            mix(y, pos, roll*edge(u, .129, 2.8)*np.exp(-.74*u), strength)
    elif region == 5:
        # A bubbling tide slowly comes in and runs out.
        y += band(t, 340, 2200, 181)*.33*swell**2
        for pos in rng.uniform(0, 12, 31):
            u = time(.19)
            drop = np.sin(TAU*rng.uniform(380,1180)*(u+2.8*u*u))*edge(u,.008,.11)
            mix(y, pos, drop*np.exp(-20*u), rng.uniform(.1,.45))
    elif region == 6:
        for pos, pitch in ((.24,57),(2.6,65),(3.41,62),(8.25,57)):
            mix(y, pos, note("pipe", pitch, 1.74)[::-1], .23)
    elif region == 7:
        y += band(t, 36, 101, 28)*.43*swell
        for pos, pitch in ((.5,50),(3.17,57),(5.8,50),(9.5,62)):
            mix(y, pos, note("glass", pitch, 2.56), .35)
            mix(y, pos+.14, drum("rim", pitch%3), .24)
    return hall(y, 2.33, .35)


def leaf():
    t = time(.49)
    grain = band(t, 680, 6300, 617)
    grain *= .44 + .34*band(t, 30, 110, 51)
    rustle = grain * (np.exp(-((t-.104)/.055)**2) + .44*np.exp(-((t-.238)/.039)**2))
    rustle += .52 * band(t, 220, 810, 191) * np.exp(-((t-.216)/.116)**2)
    return rustle * edge(t, .04, .18)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT)
    out = parser.parse_args().out
    out.mkdir(exist_ok=True, parents=True)
    export(out, "PaperWings", reading(False), .134)
    export(out, "SilverInk", reading(True), .134)
    for index, piece in enumerate(SCORES):
        export(out, piece[0], battle(index), .162 if index < 3 else .173)
    for region in range(9):
        export(out, f"IslandAir{region+1}", ambience(region), .094)
    export(out, "PageTurn", leaf(), .122, loop=False)


if __name__ == "__main__":
    main()
