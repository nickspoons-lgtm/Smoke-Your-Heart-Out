"""Porchlight, 72 bpm in F# minor. Original score and synthesis, no samples.
Render with Python, NumPy and SciPy. All delays wrap around the full take.
"""
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt, oaconvolve
from scipy.io.wavfile import write

root = Path(__file__).resolve().parents[2]
sr = 44100
beat = 60/72
bars = 48
N = round(sr*beat*4*bars)
rng = np.random.default_rng(7146)
rnd = rng.uniform
tau = np.pi*2
lead,keys,bass,kit,air,comp = [np.zeros(N,np.float32) for _ in range(6)]

def space(duration):
    return np.arange(round(sr*duration))/sr

def band(x,low,high):
    filt = butter(2,[low,high],fs=sr,btype="bandpass",output="sos")
    return sosfilt(filt,x).astype(np.float32)

def hz(note):
    return 440*2**((note-69)/12)

def place(bus,start,take):
    pos = round(sr*beat*start)%N
    first = min(len(take),N-pos)
    bus[pos:pos+first] += take[:first]
    bus[:len(take)-first] += take[first:]

def env(t,end,release,attack=.003):
    return (1-np.exp(-t/attack))*np.exp(-np.maximum(t-end,0)/release)

def guitar(at,note,length,bend=0,vel=1,slide=0,clean=False):
    # Pitch is continuous through scoops, bends and the delayed finger vibrato.
    end = length*beat
    t = space(end+.28)
    p = .078*np.exp(-t*26) + slide*np.exp(-t*17)
    rise = min(.46,end*.6)
    p += bend*np.interp(t,[0,.11*rise,.8*rise,rise],[0,0,.94,1])
    vibrato = np.clip((t-.24)/.37,0,1)
    p += vibrato*(.017 if clean else rnd(.061,.123))*np.sin(tau*rnd(4.45,5.38)*t+.26*np.sin(10*t))
    phase = np.cumsum(hz(note+p)*tau/sr)
    pickup = rnd(.101,.144)
    pick = rnd(.107,.195)
    y = np.zeros_like(t)
    for k in range(1, min(17,int(11000/hz(note)))):
        # Pick and pickup positions both suppress partials at their nodes.
        gain = np.sin(np.pi*k*pick)*np.sin(np.pi*k*pickup)/k**1.38
        y += gain*np.cos(k*phase*(1+.000012*k*k))*np.exp(-t*((1.15 if clean else .76)+.024*k*k))
    y *= .90 + 1.38*np.exp(-t*17)
    y += .105*band(rng.normal(size=t.size),1050,5800)*np.exp(-t*115)
    y *= env(t,end,.036)*vel
    place(comp if clean else lead,at+rnd(.012,.038),y)

def rhodes(at,note,length,vel):
    t = space(length*beat+1.5)
    ph = tau*hz(note+rnd(-.035,.035))*t
    y = np.sin(ph+.64*vel*np.exp(-t*3.2)*np.sin(2.002*ph))
    y += .17*np.sin(.997*ph)+.09*np.exp(-4*t)*np.sin(6.98*ph)
    y *= env(t,length*beat,.19,.009)*np.exp(-.79*t)
    place(keys,at,y*vel)

def low(at,note,length,vel=1):
    t = space(length*beat+.32)
    ph = tau*hz(note)*(t+.001*(1-np.exp(-33*t)))
    y = np.sin(ph)+.41*np.sin(2*ph)*np.exp(-2*t)+.21*np.sin(3*ph)*np.exp(-4*t)
    y *= env(t,length*beat,.04,.008)*np.exp(-t*.83)
    place(bass,at+.012,vel*y)

def drum(at,kind,vel):
    t = space(.69)
    noise = rng.normal(size=len(t))
    if kind=="foot":
        y = np.sin(tau*(48*t+1.86*(1-np.exp(-31*t))))*np.exp(-11*t)
        y += .045*band(noise,900,2900)*np.exp(-125*t)
    elif kind=="brush":
        y = .47*band(noise,740,4700)*np.exp(-14*t)
        y += (.45*np.sin(tau*162*t)+.38*np.sin(tau*379*t))*np.exp(-25*t)
        y += .09*band(noise,1900,6300)*np.exp(-6*t)
    else:
        y = band(noise,6000,12400)*np.exp(-t*rnd(23,51))
    place(air if kind=="hat" else kit,at,y*vel*(1-np.exp(-t*710)))

# Bass note, shell voicing, top extensions. Two contrasting eight-bar bridges.
chords = {
 'f':(30,[52,57,61,68]), 'd':(38,[49,54,57,64]), 'a':(33,[52,56,61,71]),
 'e':(28,[50,56,61,66]), 'b':(35,[50,57,61,66]), 'c':(37,[53,59,62,68]),
 'g':(32,[54,59,62,69]), 's':(37,[52,59,64,68]), 'h':(33,[49,55,59,66]),
}
changes = "fdaebdsc" "fdaebdcc" "dsbhdsbc" "fdaebdsc" "dsbhbgec" "fdaebdsc"
for bar,symbol in enumerate(changes):
    at = bar*4
    root_note,voicing = chords[symbol]
    thin = bar in (0,1,2,3,23,32,33,46,47)
    low(at,root_note,2.1 if not thin else 3.4)
    if not thin:
        low(at+2.58,root_note+7,.69,.59)
        if bar%2:
            dest = chords[changes[(bar+1)%bars]][0]
            low(at+3.59,dest-1,.32,.43)
    for j,n in enumerate(voicing):
        rhodes(at+j*.037,n,3.26,rnd(.65,.9))
    if bar%4 in (1,2):
        for j,n in enumerate(voicing[1:]):
            rhodes(at+2.58+j*.026,n,.78,.36)
    # A low, slightly behind-the-beat guitar double slides under the melody.
    # Alternate long, open strums with palm-muted pickups into the backbeat.
    if symbol!='g':
        for j,interval in enumerate((12,19,24)):
            guitar(at+.025+j*.021,root_note+interval,2.74 if thin else 1.72,0,.68-.1*j,0,True)
        if not thin:
            for j,interval in enumerate((12,19)):
                guitar(at+2.04+.03*j,root_note+interval,1.24,0,.53,0,True)
                if bar%4 in (1,3):
                    guitar(at+3.57+.023*j,root_note+interval,.23,0,.33,0,True)
    if 7<bar<44 and not thin:
        for j,n in enumerate(reversed(voicing[1:])):
            guitar(at+1.57+j*.024,n,.69,0,.8,0,True)
        if bar%3==1:
            guitar(at+3.1,voicing[-1],.56,0,.65,-1,True)
    if not thin:
        drum(at,"foot",1)
        drum(at+(2.58 if bar%2 else 2),"foot",.63)
        for k in (1,3):
            drum(at+k+.045,"brush",.64 if k==1 else .71)
        for k in range(4):
            drum(at+k+rnd(-.009,.009),"hat",.76)
            drum(at+k+rnd(.54,.58),"hat",rnd(.22,.55))

# Each phrase gives beats from the start bar, MIDI note, sustain in beats,
# then optional bend in semitones, picking strength and slide-in interval.
def phrase(bar,notes):
    for offset,*args in notes:
        guitar(4*bar+offset,*args)

call = [(1.57,61,.39,0,.74),(2,64,.51),(2.58,66,2.65,0,1.02,-1.9),
        (5.62,69,.38),(6.06,68,.64),(6.83,66,.67,0,.73),(7.57,64,2.81)]
answer = [(.1,64,.51),(.64,66,.42),(1.13,69,1.87,2),(3.11,69,.37),
          (3.62,66,1.49),(5.58,64,.42),(6,61,1.5,0,.84,-2),(8.54,59,.88),
          (9.54,56,.42),(10.07,57,.74),(11,56,1.69),(13.57,53,.35),(14,56,.54),(14.63,61,1.13)]
bridge = [(.61,69,.35),(1.04,73,1.8,0,.93,-3),(3.07,71,.48),
          (3.6,68,2.25),(6,64,.69,0,.63),(7.6,66,1.29),(9.08,69,.48),
          (9.65,71,1.5,2),(11.52,71,.36),(12,69,2.05)]
phrase(0,call)
phrase(4,answer)
phrase(8,call[:4]+[(6.03,71,2.44,2),(8.65,71,.33),(9.02,69,.89),(10.1,68,1.38),(11.64,64,1.63)])
phrase(12,[(.55,61,.35),(1,62,1.55,0,.8,-1),(2.63,61,.35),(3,59,.41),(3.57,57,2.1),
           (6.1,54,1.88),(10.62,56,.32),(11.05,59,.42),(11.57,61,2.32,0,.9,-2)])
phrase(16,bridge)
phrase(20,[(.07,66,1.97),(2.58,69,.39),(3.05,68,1.53),(5,64,.62),(6.09,61,1.52),
           (8.55,62,.32),(9,64,.54),(9.58,66,2.36,0,1,-1.8),(12.05,65,2.8)])
phrase(24,[(.08,66,2.89,0,1,-1)]+call[3:]+[(11.54,61,1.35)])
phrase(28,answer[:6]+[(6,62,1.33),(7.57,61,2.54),(10.54,59,.48),(11.1,56,.42),(12.06,53,2.13)])
phrase(32,[(2.58,57,.48),(3.11,61,2.1),(5.52,59,.62),(6.56,56,.68),(8,54,2.57,0,.76,-2),
           (11.58,57,.48),(12.08,61,.41),(12.58,64,1.8)])
phrase(36,[(.58,66,.4),(1.05,69,1.29),(2.56,71,2.29,2),(5.07,71,.54),(5.64,69,1.47),
           (7.57,68,1.95),(10.06,66,.41),(10.58,64,1.05),(12.09,65,2.94,0,1,-1)])
phrase(40,call)
phrase(44,[(.58,59,.46),(1.1,61,.33),(1.58,62,1.97),(3.64,61,.4),(4.08,57,2.01),
           (6.54,54,.74),(7.59,52,2.19),(11.58,49,2.8,0,.69,-2)])

# Soft asymmetric amp transfer, then cabinet rolloff and a broad presence peak.
def amp(g,d):
    y = band(g,98,5500)
    y = np.tanh(d*y+.135)-np.tanh(.135)
    y = band(y,99,3080)
    return band(y+.26*band(y,630,1460)+.12*band(y,180,390),88,3370)

lead = amp(lead,9.2)
comp = amp(comp,4.6)
keys = band(keys,110,3400)
bass = band(bass,34,940)
echo = band(lead,240,2330)
room = lead*.23+keys*.086+kit*.10+comp*.08
channels = []
for side in [-1,1]:
    # Circular tape echo and diffuse stereo spring tails cross the loop boundary.
    dry = lead*.216 + bass*.285 + kit*.256 + air*.028 + np.roll(comp,round((1+side)*.008*sr))*(.131+side*.022)
    dry += np.roll(keys,round((1+side)*.006*sr))*(.055-side*.008)
    for j,gain in enumerate([.059,.032,.017,.008],1):
        delay = beat*(.74 if side==1 else .53)*j
        dry += np.roll(echo,round(delay*sr))*gain
    t = space(3.2)
    impulse = band(rng.normal(size=len(t)),295,4800)*env(t,.01,.49,.019)
    impulse *= .49/np.linalg.norm(impulse)
    tail = oaconvolve(room,impulse.astype(np.float32))
    tail[:len(impulse)-1] += tail[N:]
    channels.append(dry+tail[:N])

# Keep the original master gain so the bass lift doesn't turn the band down.
mix = np.stack(channels,axis=1)
master = .85/np.tanh(np.max(np.abs(mix))*1.27)
bass_db = 1.5
mix += bass[:,None]*(.285*(10**(bass_db/20)-1))
track = np.tanh(mix*1.27)*master
assert np.max(np.abs(track)) < 1
path = root/"Assets/Resources/Audio/Porchlight.wav"
path.parent.mkdir(exist_ok=True)
write(path,sr,(track*32767).astype(np.int16))
print(path, len(track)/sr, "seconds, dB RMS",20*np.log10(np.mean(track**2)**.5))


# Additional performances share the downbeat and the exact loop length.
# Layer one is a small bowed ensemble. Stagger attacks and bow changes so
# sustained common tones float through the guitar phrases.
strings=np.zeros((N,2),np.float32)
lead=np.zeros(N,np.float32)
for bar,symbol in enumerate(changes):
    _,notes=chords[symbol]
    for voice,note in enumerate(notes):
        for player in range(2):
            t=space(beat*4+2.8)
            detune=rnd(-.065,.065)
            speed=rnd(4.3,5.2)
            drift=.023*np.sin(t*2.34+voice)+.042*np.sin(tau*t*speed+player*3)
            phase=np.cumsum(hz(note+detune+drift))*tau/sr
            bow=sum(np.sin(h*phase+.13*voice)*h**-1.57 for h in range(1,9))
            swell=env(t,beat*3.36,.51,rnd(.35,.84))*np.exp(-np.maximum(t-4,0)**2)
            swell*=.84-.16*np.cos(t*1.95)
            pan=.14+.72*((voice*2+player)/7)
            start=bar*4-.29+rnd(-.075,.075)
            for side,gain in enumerate([np.sqrt(1-pan),np.sqrt(pan)]):
                place(strings[:,side],start,bow*swell*gain*(1 if voice<3 else .52))
    # Answer the lead near the ends of phrases with a second, singing guitar.
    top=notes[2]+12
    if bar%4==2:
        guitar(bar*4+1.61,notes[1]+12,1.01,0,.63,-1.1)
        guitar(bar*4+2.69,top,1.28,0,.72,-.7)
    if bar%4==3:
        guitar(bar*4+.12,notes[-1]-1,2.19,1,.81)
        guitar(bar*4+2.64,notes[2],1.53,0,.67,-.65)
    if bar in (8,16,24,32,40,44):
        guitar(bar*4+.09,notes[1]+12,2.6,0,.72,-1.8)

second=amp(lead,7.4)
duet=np.zeros_like(strings)
for side in range(2):
    strings[:,side]=band(strings[:,side],124,2800)
    duet[:,side]=second*(.64+.32*side)
    for rep in range(1,6):
        delay=round((.63+.16*side)*beat*sr*rep)
        duet[:,side]+=np.roll(second,delay)*(.55**rep)
        strings[:,side]+=.11*np.roll(strings[:,1-side],round(.15*sr*rep))
    duet[:,side]=band(duet[:,side],195,2910)
for name,layer in [("PorchlightStrings",strings),("PorchlightDuet",duet)]:
    layer*=.82/np.max(np.abs(layer))
    write(path.with_name(name+".wav"),sr,(layer*32767).astype(np.int16))
    print(name,"peak",abs(layer).max(),"rms",np.mean(layer**2)**.5)
