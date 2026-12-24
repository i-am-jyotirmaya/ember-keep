"""Rebuild Marigold's one-shots alongside the other character voices."""
import numpy as np
from hurt_voices import RATE, AUDIO, air, resonance, smooth, voice, write


def cluck(t, rng, start, length, base):
    # Fast rising "b", a wobbling vowel, then the beak snaps shut.
    u = (t-start)/length
    vowel = smooth(u/.085)*(1-smooth((u-.29)/.69))
    pitch = base*.78*np.interp(u,[0,.07,.16,.28,.61,.86,1],[.64,.8,1.06,1.02,.92,.68,.69])
    source = voice(t,rng,pitch,.22)
    note = .84*resonance(source,440+155*vowel,169)
    note += .73*resonance(source,1640-635*vowel,222)
    note += .51*resonance(source,2810-480*vowel,439)
    chatter = air(t,rng,850,7400)
    beak = np.exp(-((u-.78)/.062)**2) + .7*np.exp(-((u-.08)/.057)**2)
    gobble = (.4*source+.31*note)*np.exp(-((t-start+.018)/.014)**2)
    body = .65*note + .59*np.sin(np.cumsum(pitch)*np.pi*2/RATE)
    tremolo = 1+.33*np.sin((t-start)*np.pi*2*43.5)
    return gobble + body*vowel*tremolo + .24*beak*chatter


def wings(t, rng):
    # Three strokes. Low air pressure leads a separate flutter of fine barbs.
    y = np.zeros_like(t)
    for start,scale in [(.004,.9),(.111,.88),(.223,.39)]:
        v = t-start
        y += .4*scale*air(t,rng,118,609)*np.exp(-((v-.04)/.025)**2)
        y += .19*scale*air(t,rng,480,4400)*np.exp(-((v-.066)/.043)**2)
        for i in range(5):
            delay = .038+i*.008+rng.uniform(-.002,.002)
            y += .13*scale*air(t,rng,2300,8600)*np.exp(-((v-delay)/.004)**2)
    return y


def render(folder):
    rng = np.random.default_rng(703)
    for name,duration,notes in [
        ('HenCluck',.248,[(.049,.155,535)]),
        ('HenDouble',.375,[(.051,.106,578),(.182,.142,636)]),
        # The last cluck follows the bright attack of the reward chime.
        ('HenFlutter',.49,[(.277,.150,744)])]:
        t = np.arange(round(RATE*duration))/RATE
        y = sum(cluck(t,rng,*p) for p in notes)
        if name=='HenFlutter':
            y = 1.33*y + wings(t,rng)
        write(folder,name,t,y)


if __name__ == '__main__':
    render(AUDIO)
