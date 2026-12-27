"""Rebuild Emberkeep's original loop and cues with Python 3 and NumPy."""
import pathlib
import wave
import numpy as np

root = pathlib.Path(__file__).resolve().parents[1] / 'Assets/Emberkeep/Resources/Emberkeep/Audio'
root.mkdir(exist_ok=True)
sr = 32000
rng = np.random.default_rng(24)
tau = 2 * np.pi

def save(name, samples):
    with wave.open(str(root / (name + '.wav')), 'wb') as out:
        out.setparams((1, 2, sr, 0, 'NONE', 'NONE'))
        out.writeframes((np.tanh(samples * 1.15) * 30500).astype('<i2').tobytes())

def note(midi, sec, voice='lute'):
    t = np.arange(int(sr*sec))/sr
    hz = 440 * 2**((midi-69)/12)
    ph = tau*hz*t
    if voice=='reed':
        ph += .23*np.sin(tau*4.9*t)
        a = .6*np.sin(ph) + .18*np.sin(ph*2+.4) + .075*np.sin(ph*3)
        a *= (1-np.exp(-50*t))*np.exp(-1.32*t)
    elif voice=='pad':
        a = ((np.sin(ph*.997)+np.sin(ph*1.003))*.4+.18*np.sin(ph*1.999))
        a *= np.minimum(1,t*4)*np.minimum(1,(sec-t)*3)
    else:
        a = .7*np.sin(ph)+.26*np.sin(ph*2.002)*np.exp(-6*t)+.11*np.sin(ph*3.003)
        a += .14*np.sin(ph*4.005)*np.exp(-15*t)
        a *= (1-np.exp(-430*t))*np.exp(-5*t)
    return a*np.minimum(1,(sec-t)*14)

def add(track, signal, offset, volume):
    start = round(offset*sr)
    idx = (np.arange(len(signal))+start)%len(track)
    track[idx] += volume*signal

# Waltz-like 6/8, with a short counter-melody on the second pass.
tick = .18
score = np.zeros(round(32*6*tick*sr))
chords = [(50,57,62,65),(50,57,62,65),(46,53,58,62),(48,55,60,64),
          (50,57,62,65),(53,60,65,69),(43,50,58,62),(45,52,57,61),
          (46,53,58,62),(48,55,60,64),(50,57,62,65),(53,60,65,69),
          (46,53,58,62),(43,50,58,62),(45,52,57,61),(45,52,57,61)]
tune = [[69,0,72,74,0,76],[77,0,76,74,0,0],[70,0,74,77,0,0],[76,0,72,67,0,0],
        [65,0,67,69,0,72],[69,0,0,65,0,0],[67,69,70,74,0,70],[69,0,0,0,0,0],
        [70,0,72,74,0,77],[76,0,72,79,0,76],[77,0,76,74,0,0],[72,0,69,65,0,0],
        [62,0,65,70,0,69],[67,0,65,62,0,0],[64,0,67,69,0,73],[76,0,0,73,0,0]]
for i in range(32):
    chord=chords[i%16]
    pos=i*tick*6
    for key in chord:
        add(score,note(key,1.52,'pad'),pos,.071)
    for step,key in enumerate([0,2,3,1,2,3]):
        at=pos+step*tick
        add(score,note(chord[key]-(12 if step==0 else 0),.92),at,.32 if step in (0,3) else .152)
        if step==0 or step==3:
            t=np.arange(round(.24*sr))/sr
            drum=np.sin(tau*(65*t+1.11*(1-np.exp(-51*t))))*np.exp(-17*t)
            add(score,drum,at,.197 if step==0 else .113)
        pitch=tune[i%16][step]
        if pitch:
            dur=.33 if step in (0,3) else .183
            add(score,note(pitch,dur,'reed' if i<16 else 'lute'),at,.24)
            if i>=16:
                add(score,note(pitch+12,.54),at,.093)
                if step==0:
                    add(score,note(chord[3]+7,.754,'reed'),at,.127)
score += .13*np.roll(score,int(.273*sr)) + .059*np.roll(score,int(.411*sr))
save('Cloudstep',score)

def slide(name,duration,f0,f1,noise,decay):
    t=np.arange(int(duration*sr))/sr
    ph=tau*(f1*t+(f0-f1)*.05*(1-np.exp(-t*20)))
    breath=np.convolve(rng.normal(size=len(t)),np.ones(21)/5,'same')
    a=(1-np.exp(-t*320))*np.exp(-decay*t)*np.minimum(1,(duration-t)*18)
    save(name,(.7*np.sin(ph)+.18*np.sin(ph*2.003)+noise*breath)*a)

# Low brass report and a breathing, pitched roar. Isolate the noise generator
# so the other instruments and menu sounds remain reproducible.
def battle_cues():
    dice = np.random.default_rng(1337)

    def band(t, low, high):
        f = np.fft.rfftfreq(len(t), 1/sr)
        roll = 1/np.sqrt((1+(f/high)**6)*(1+(low/np.maximum(f,1))**6))
        samples = np.fft.irfft(np.fft.rfft(dice.normal(size=len(t)))*roll, n=len(t))
        return samples/samples.std()

    def room(name, t, signal, attack):
        signal *= np.minimum(t/attack,1)**2
        signal *= np.minimum((t[-1]-t)/.18,1)**2
        wet = signal.copy()
        for delay, level in [(.046,.19),(.089,.16),(.143,-.12),(.22,.09),(.326,.055)]:
            n = round(delay*sr)
            wet[n:] += signal[:-n]*level
        wet *= np.minimum((t[-1]-t)/.085,1)**2
        save(name, wet * (.98/np.max(np.abs(wet))))

    t = np.arange(round(1.43*sr))/sr
    phase = tau*(44*t+4.3*(1-np.exp(-18*t)))
    blast = (.68*np.sin(phase)+.24*np.sin(2.04*phase)) * np.exp(-9*t)
    blast += .48*band(t,36,127)*np.exp(-4.1*t)
    blast += .37*band(t,115,465)*np.exp(-11*t)
    blast += .17*band(t,380,1800)*np.exp(-24*t)
    blast += .075*band(t,290,1280)*np.exp(-5*t)
    room('Launch', t, blast, .014)

    for name,duration in [('Warn',.78),('Flame',1.18)]:
        t = np.arange(round(duration*sr))/sr
        windup = name=='Warn'
        hz = 51+48*t if windup else 48+57*np.exp(-4*t)
        phase = tau*np.cumsum(hz + 3.7*np.sin(tau*11*t)+band(t,5,28)*2.2)/sr
        voice = sum(np.sin(k*phase+.42*k)*amp for k,amp in
                    [(1,.47),(1.5,.29),(2,.32),(3,.15),(4,.12),(6,.06)])
        voice *= .72+.24*np.sin(phase*.28)+.09*band(t,8,35)
        voice += .25*band(t,67,305)+.086*band(t,362,1060)
        if windup:
            voice *= np.sin(np.pi*t/duration)**.78
        else:
            voice += (.18*band(t,380,1930)+.32*band(t,52,204))*np.exp(-((t-.21)/.23)**2)
            voice *= np.exp(-2.9*t)
        room(name,t,voice,.085 if windup else .042)

battle_cues()

# Keep the original sequence of random numbers for the other cues.
rng.normal(size=int(.185*sr))
slide('Strike',.163,986,261,.39,25)
rng.normal(size=int(.655*sr))
slide('Damage',.49,130,47,.89,7.2)
# Click.wav is a separately edited egg splat. Keep the UI recording intact.
for name,keys,spacing in [('Start',[62,69,74],.095),
                          ('Guard',[69,76,81],.037),('Return',[74,78,81,86],.037),
                          ('Reward',[79,83,86,91],.066),('Lost',[65,64,61,57,50],.191),
                          ('Clear',[62,66,69,74,81,78,81,86],.112)]:
    track=np.zeros(int((len(keys)*spacing+.62)*sr))
    for index,key in enumerate(keys):
        add(track,note(key,.51),spacing*index,.65)
    save(name,track)


# Egg impact. A short shell crack, viscous slap and a spray of pitched drops.
def splat():
    dice = np.random.default_rng(712)
    t = np.arange(round(.36*sr))/sr
    hiss = dice.normal(size=len(t))
    def smooth(width):
        window = np.hanning(width)
        return np.convolve(hiss, window, 'same') / np.sqrt(np.sum(window**2))
    # A rounded, falling plop with a few soft bubbles in the tail.
    y = .43*np.sin(tau*(104*t+1.7*(1-np.exp(-37*t))))*np.exp(-27*t)
    y += .18*smooth(64)*np.exp(-22*t)*(1+.26*np.sin(tau*38*t))
    for delay in np.sort(dice.uniform(.025,.145,9)):
        u = np.maximum(t-delay,0)
        hz = dice.uniform(210,550)
        y += .09*np.sin(tau*hz*u*(1-5*u))*np.exp(-46*u)*(1-np.exp(-165*u))
    return y*np.minimum(1,t/.012)*np.clip((.36-t)/.045,0,1)

save('Splat',splat())

# Short, independent layers for conditions, diamond earnings and recovery.
def elemental_cues():
    dice = np.random.default_rng(491)
    t = np.arange(round(1.2*sr))/sr

    def fizz(width):
        window = np.hanning(width)
        noise = dice.standard_normal(t.shape)
        return np.convolve(noise, window, 'same') / np.sqrt(np.sum(window**2))

    def ring(delay, hz, fade, slide=0):
        u = np.maximum(0, t-delay)
        return np.sin(tau*(hz*u + slide*u*u)) * np.exp(-fade*u) * (1-np.exp(-530*u))

    def cue(name, seconds, y):
        signal = y[:round(seconds*sr)].copy()
        edge = np.clip(np.minimum(t[:len(signal)],seconds-t[:len(signal)])/.012,0,1)
        signal *= edge
        save(name,signal*.73/max(.01,np.abs(signal).max()))

    fire = (.22*fizz(64)+.115*fizz(19))*np.exp(-3*t)
    for d in dice.uniform(.01,.63,52):
        fire += ring(d,dice.uniform(360,2030),dice.uniform(95,189),-3500)*.68
    cue('Kindle', .8, fire)
    ice = .09*fizz(14)*np.exp(-7*t)
    for i,hz in enumerate([1568,2352,3136,1175,2349,3951,1566]):
        ice += ring(.032*i,hz,6+i*.62,-hz*.014)*(.52-i*.046)
    cue('Frost', 1.04, ice)
    arcs = np.maximum(0,np.sin(tau*(13*t+7*t*t)))**4
    cue('Spark',.57,(.4*fizz(11)+np.sin(tau*(754*t-493*t*t)))*(.24+arcs)*np.exp(-6*t))
    cue('Rumble',.98,(fizz(163)+.29*fizz(57)+ring(.04,84,2,-15))*np.exp(-4*t))
    rocks = .47*fizz(89)*np.exp(-6*t)
    for d in dice.uniform(.012,.33,22):
        rocks += ring(d,dice.uniform(135,480),49,-240)*.76
    cue('Shale',.65,rocks)
    cue('Gem',.65,ring(.003,1175,10)+ring(.066,1760,9)*.76+ring(.071,2349,15)*.18)
    cue('Rise',1.2,sum(ring(.087*i,hz,4.6) for i,hz in enumerate([392,494,587,784,988]))+.15*fizz(66)*np.exp(-4*t))

elemental_cues()

# The watch bell shares Cloudstep's D minor key. Each partial has a quiet
# detuned twin, with shorter decay for the high metallic strike.
def bell(midi, seconds):
    t = np.arange(round(sr*seconds)) / sr
    phase = tau * 440 * 2**((midi-69)/12) * t
    signal = np.zeros_like(t)
    for ratio, level, decay in [(.501,.15,1.6), (1,.39,1.35), (1.19,.128,2.2),
                                 (1.498,.09,2.5), (2.002,.21,2.9), (2.73,.073,5.6),
                                 (3.48,.057,5), (4.09,.062,6.9), (5.32,.024,9.2)]:
        pair = .69*np.sin(phase*ratio)+.31*np.sin(phase*ratio*1.003)
        signal += level*np.exp(-decay*t)*pair
    return signal*(1-np.exp(-165*t))*np.minimum(1,(seconds-t)*4)

save('Watchbell', bell(62,2.5))
answer = np.zeros(round(sr*3.25))
for key, start, weight in [(69,0,.61),(72,.27,.53),(74,.54,.65),(62,.54,.81)]:
    add(answer, bell(key,2.55), start, weight)
save('Daybreak', answer)

# The dragons' answering phrase rises up the minor pentatonic scale.
call = np.zeros(round(sr*2.65))
for i,key in enumerate((62,65,67,69,72)):
    add(call, bell(key,1.58), i*.211, .63 if i<4 else .85)
save('FiveNotes',call)

# Marigold swoops up to the octave, wobbles sharp and settles on D.
# Short formant-rich chirps under the note give her a hen's voice.
reply = np.zeros(round(sr*2.2))
for start, length, low, high, level in [(0,.117,368,495,.37),(.159,.108,425,539,.34),(.314,.79,484,587.33,.64)]:
    t = np.arange(round(length*sr))/sr
    hz = high+(low-high)*np.exp(-24*t)+47*np.exp(-((t-.114)/.049)**2)
    hz += 9*np.sin(tau*6.58*t) - 98*(t/length)**11
    ph = tau*np.cumsum(hz)/sr
    env = np.minimum(1,t/.024)*np.minimum(1,(length-t)/.083)
    trill = .56*np.sin(ph)+.213*np.sin(2*ph+.24)+.085*np.sin(3*ph)+.05*np.sin(5*ph)
    add(reply, env*trill, start, level)
add(reply,bell(74,1.52),.658,.48)
save('Marigold',reply)
