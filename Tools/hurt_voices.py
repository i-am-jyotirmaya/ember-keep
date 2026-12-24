"""Rebuild the twelve original one-shot pain calls. Run with Python 3 and NumPy."""
from pathlib import Path
import wave
import numpy as np


RATE = 32000
AUDIO = Path(__file__).resolve().parents[1] / 'Assets/Emberkeep/Resources/Emberkeep/Audio'
TAU = 2 * np.pi
# Leave the first few milliseconds clear for the existing impact cues.
ONSET = .036


def smooth(x):
    x = np.clip(x, 0, 1)
    return x*x*(3-2*x)


def air(t, rng, low, high):
    """Band-limited turbulence, also used at low rates to break up regular pulses."""
    f = np.fft.rfftfreq(t.size, 1/RATE)
    rolloff = np.sqrt((1+(f/high)**6) * (1+(low/np.maximum(f, 1))**6))
    y = np.fft.irfft(np.fft.rfft(rng.standard_normal(t.size))/rolloff, n=t.size)
    return y / y.std()


def resonance(source, center, width):
    """Moving resonator for an opening or closing vocal tract."""
    pole = np.exp((1j*TAU*center - np.pi*width) / RATE)
    out = np.empty_like(source)
    prev = 0j
    for i, (x, p) in enumerate(zip(source.tolist(), pole.tolist())):
        prev = p * prev + x
        out[i] = prev.imag
    return out/np.std(out)


def voice(t, rng, pitch, rasp):
    # Two vocal folds of unequal tension. A little breath escapes between closures.
    phase = TAU*np.cumsum(pitch*(1+.032*air(t, rng, 6, 25) + rasp*.18*air(t, rng, 30, 140))) / RATE
    glottis = np.exp((np.cos(phase)-1) * 19)
    pulses = (glottis-glottis.mean())/glottis.std()
    flutter = .25*air(t, rng, 3, 74) + .38*np.sin(phase*.5)
    return pulses*(1+rasp*flutter) + air(t, rng, 70, 6800)*(.13+.93*rasp)


def dragon(rng, hz, throat, rasp, length, glide, alt):
    t = np.arange(round(RATE*length))/RATE
    u = (t-ONSET)/(length-ONSET)
    # The throat opens quickly on the stressed vowel, then the note breaks
    # and runs out of breath. The shorter reply puts the break earlier.
    peak = .082 if alt else .177
    jaw = smooth((u-.01)/peak)*(1-smooth((u-peak)*1.91))
    pitch = np.interp(u, [0,.06,peak,.26,.44,.54,.86,1],
                      [.53,1.14,1.57,1.11,.74,.88,.41,.21] if alt else
                      [.43,.92,1.35,1.42,1.14,.61,.28,.15])
    pitch *= hz * (1+.05*np.sin(TAU*t*7)+.067*air(t, rng, 3, 12))
    chest = voice(t, rng, .493*pitch, .65)
    call = voice(t, rng, pitch, rasp)
    howl = voice(t, rng, pitch*(1.63+.22*jaw), .41*rasp)
    source = call + .24*chest + (.12+glide)*howl
    color = throat*(1+.03*air(t,rng,5,19))
    y = .42*resonance(chest, 94+63*jaw, 76)
    y += .92*resonance(source, color*(214+167*jaw), 176)
    y += .70*resonance(source, color*(482+329*jaw), 223)
    y += .49*resonance(source, color*(1326+253*jaw), 287)
    y += .22*resonance(source, color*(1950+483*jaw), 535)
    y += .13*air(t, rng, 700, 3800) * (1-jaw)
    y += .39*resonance(howl, color*(476+427*jaw), 87)
    y += .18*resonance(howl, color*(1274+169*jaw), 196)
    y *= .88+.105*np.sin(TAU*t*(23 if alt else 17))+.12*air(t, rng, 5, 37)
    y *= smooth((u-.021)/.086) * (1-smooth((u-.335)/.62))
    y *= 1-(.39 if alt else .24)*np.exp(-((u-(.392 if alt else .508))/.079)**2)
    return t, y


def pip(rng, alt):
    length = .479 if alt else .572
    t = np.arange(round(RATE*length))/RATE
    u = (t-ONSET)/(length-ONSET)
    jaw = smooth((u-.02)*9)*(1-smooth((u-.18)*2.69))
    pitch = np.interp(u, [0,.08,.17,.26,.37,.45,.52,.81,1],
                      [261,791,599,463,314,280,201,182,170] if alt else
                      [212,689,745,491,449,322,265,203,159])
    call = voice(t, rng, pitch*.96, .20)
    y = resonance(call, 587+516*jaw, 293)
    y += .82*resonance(call, 1153+672*jaw, 314)
    y += .22*resonance(call, 2250+156*jaw, 459)
    y += .14*resonance(call, 3100+330*jaw, 494)
    y += .28*air(t,rng,800,3760)*(1-jaw)
    y *= smooth((u-.02)/.068)*(1-smooth((u-.23)*1.58))
    return t, y


def write(folder, name, t, y):
    # Diffuse early reflections from the masonry.
    dry = np.tanh(.49*y)
    wet = dry.copy()
    for delay, level in [(.026,.15),(.049,-.124),(.072,.088),(.093,.059),(.137,-.036)]:
        n = round(RATE*delay)
        wet[n:] += level*dry[:-n]
    wet *= smooth(t/.006)*smooth((t[-1]-t)/.055)
    wet *= .78 / np.max(np.abs(wet))
    with wave.open(str(folder/(name+'.wav')), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'NONE'))
        out.writeframes((wet*32767).astype('<i2').tobytes())


def render(folder):
    # Peak register, throat size, rasp, seconds, upper vocal layer.
    profiles = {'Cinder':(139,.85,.46,.872,.235),
                'Glacia':(232,1.07,.27,.834,.79),
                'Vesper':(294,1.24,.43,.603,.37),
                'Bramble':(99,.747,.49,.813,.14),
                'Volta':(179,.96,.59,.678,.65)}
    for alt, suffix in enumerate(('A','B')):
        for i,(name,(hz,throat,rasp,length,glide)) in enumerate(profiles.items()):
            rng = np.random.default_rng(230+i+alt*10)
            take = dragon(rng,hz*(1-.091*alt),throat,rasp,length*(1-.114*alt),glide,alt)
            write(folder,name+'Hurt'+suffix,*take)
        write(folder,'PipHurt'+suffix,*pip(np.random.default_rng(704+alt),alt))


if __name__ == '__main__':
    render(AUDIO)
