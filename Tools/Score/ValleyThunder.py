"""Render the original stereo thunder effect. Requires numpy and scipy."""
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io.wavfile import write

rate=44100
t=np.arange(rate*10)/rate
rng=np.random.default_rng(37519)

def band(lo,hi):
    a=sosfilt(butter(3,[lo,hi],btype="bandpass",fs=rate,output="sos"),rng.normal(size=t.size))
    return a/np.std(a)

def swell(start,rise,tail):
    u=np.maximum(t-start,0)
    return np.sin(np.minimum(1,u/rise)*np.pi/2)**2*np.exp(-u/tail)

# Overlapping pressure waves from sections of the bolt at different distances.
# Keep the foundation centered so it survives headphones and mono speakers.
core=np.zeros_like(t)
body=np.zeros_like(t)
air=np.zeros_like(t)
for start,weight,rise,tail in [
    (0,.31,.27,1.1),(.18,1,.23,1.4),(.44,.70,.17,1.15),(.77,.6,.31,1.45),
    (1.28,.83,.33,1.54),(1.84,.49,.21,1.33),(2.27,.57,.37,1.45),
    (3.21,.45,.4,1.37),(3.92,.28,.36,1.06),(4.9,.21,.48,1.12),
    (5.73,.14,.35,1.3),(6.6,.095,.55,1.03)]:
    env=weight*swell(start,rise,tail)
    core+=env*(.81*band(30,63)+.5*band(56,93))
    body+=env*(.38*band(83,141)+.21*band(127,228))
    air+=weight*swell(start,rise*.68,tail*.52)*(.135*band(194,459)+.045*band(440,1040))

# A broad, descending first report behind the roll, with no sharp click.
for onset,gain in [(.19,.58),(.31,.35),(.83,.23),(1.52,.19)]:
    u=np.maximum(0,t-onset)
    phase=2*np.pi*(42*u+9*(1-np.exp(-u*6)))
    core+=gain*np.sin(phase)*swell(onset,.128,.46)
    air+=gain*band(105,565)*swell(onset,.09,.18)*.31

def bounce(signal,lag,amount):
    offset=int(rate*lag)
    return np.pad(signal[:-offset],(offset,0))*amount

channels=[]
for side in [-1,1]:
    mid=body+air
    # Valley reflections spread the overtones out on either side.
    response=band(85,510)[:2*rate]*swell(.1,.25,.61)[:2*rate]
    reflected=fftconvolve(mid,response)[:t.size]
    reflected*=.25*np.std(mid)/np.std(reflected)
    x=core+mid+reflected+bounce(mid,.41+side*.043,.29)+bounce(body,1.18-side*.071,.21)
    x+=bounce(core,1.15,.23)+bounce(core,2.03,.12)
    channels.append(x)
audio=np.stack(channels,axis=1)
audio=np.tanh(audio*.54)
audio=sosfilt(butter(2,25,fs=rate,btype="highpass",output="sos"),audio,axis=0)
audio*=np.minimum(1,(10-t)/1.4)[:,None]**2
audio*=.875/np.max(np.abs(audio))
out=Path(__file__).resolve().parents[2]/'Assets/Resources/Audio/ValleyThunder.wav'
write(out,rate,np.rint(audio*32767).astype('<i2'))

# Additional rolls. Each arrangement defines the arrivals of the main reports,
# their strengths and the scale of the valley carrying their echoes.


def variation(index):
    global rng,t
    rng=np.random.default_rng(37519+index*1931)
    rand=rng.uniform
    patterns=[
        ((.22,1),(.72,.66),(1.59,.87),(3.47,.29)),
        ((.12,.48),(.59,.87),(1.46,1),(2.78,.62),(4.21,.42)),
        ((.2,1),(.57,.73),(1.04,.49),(2.92,.76),(3.89,.32)),
        ((.15,.72),(.47,1),(.83,.54),(1.19,.68),(1.71,.46)),
        ((.16,.59),(1.18,1),(2.03,.71),(3.2,.46),(4.73,.38)),
        ((.14,.85),(.4,.69),(.77,1),(1.8,.37),(2.21,.64),(4,.23))]
    scale=rand(.80,1.19)
    fall=rand(.85,1.26)
    arrivals=[(max(.1,s*scale+rand(-.1,.1)),gain*rand(.82,1.1)) for s,gain in patterns[(index-1)%6]]
    duration=round(arrivals[-1][0]+fall*4.6+rand(.5,1.4),2)
    t=np.arange(round(duration*rate))/rate
    bass,body,hiss=np.zeros((3,t.size))
    pitch=rand(.92,1.16)
    weight=rand(.84,1.16)
    bass+=.17*band(34,76)*swell(0,.31,1.6)
    for start,gain in arrivals:
        rise=rand(.14,.34)
        length=fall*rand(1.05,1.64)
        # Different paths from the channel to the listener create smaller
        # pulses around each main arrival, followed by a long diffuse tail.
        for lag,level in [(0,1),(rand(.13,.29),.51),(rand(.37,.68),.32)]:
            amp=level*gain
            env=amp*swell(start+lag,rise,length)
            bass+=env*(.78*band(30*pitch,61*pitch)+.49*band(54*pitch,93*pitch))
            body+=weight*env*(.39*band(81,143)+.22*band(137,224))
            hiss+=amp*swell(start+lag,rise*.74,length*.46)*(.14*band(181,462)+.045*band(440,1050))
        u=np.maximum(0,t-start)
        phase=2*np.pi*(rand(37,49)*u+rand(6,11)*(1-np.exp(-u*rand(5,8))))
        bass+=gain*rand(.32,.67)*np.sin(phase)*swell(start,.137,.47)
        hiss+=gain*.13*band(110,541)*swell(start,.1,.23)
    first,second=rand(.31,.59),rand(.96,1.59)
    bass+=bounce(bass,second,.23)+bounce(bass,second+rand(.54,1.28),.14)
    channels=[]
    mid=body+hiss
    for side in (-1,1):
        ir=band(83,498)[:2*rate]*swell(.095,.22,.66)[:2*rate]
        room=fftconvolve(mid,ir)[:t.size]
        room*=rand(.19,.3)*np.std(mid)/np.std(room)
        channels.append(bass+mid+room+bounce(mid,first+side*.042,.31)+bounce(body,second-side*.068,.24))
    data=np.stack(channels,axis=1)
    data=np.tanh(data*(.245/np.std(data)))
    data=sosfilt(butter(2,25,fs=rate,btype='highpass',output='sos'),data,axis=0)
    data*=np.clip((duration-t)/1.55,0,1)[:,None]**2
    data*=min(.875/np.max(np.abs(data)),.169/np.std(data))
    return np.rint(32767*data).astype('<i2')

for index in range(1,25):
    dest=out.with_name(f'ValleyThunder{index+1:02}.wav')
    write(dest,rate,variation(index))

