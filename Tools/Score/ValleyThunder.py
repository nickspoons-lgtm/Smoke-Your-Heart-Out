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

