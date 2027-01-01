"""Render individual Grip instrument samples with Python and NumPy."""
from pathlib import Path
import wave
import numpy as np

root = Path(__file__).resolve().parents[2] / 'Resources' / 'Raw' / 'Grip'
rate = 24000
t = np.arange(rate * 7) / rate
tau = 2 * np.pi

def rhodes(f):
    # Tine strike with quickly decaying bell partials and gentle pickup saturation.
    phase = tau * f * t
    tine = np.sin(phase + 0.63 * np.exp(-6*t) * np.sin(2*phase))
    tine += .24 * np.sin(2*phase+.2) * np.exp(-2.1*t)
    if f * 4.02 < 10800:
        tine += .17 * np.sin(4.02*phase) * np.exp(-7*t)
    body = np.tanh(1.25*tine)
    return body * (1-np.exp(-480*t)) * (.39*np.exp(-4.9*t)+.61*np.exp(-(.32+.00022*f)*t))

def piano(f, rng):
    # Stretched partials and three slightly detuned strings under a felt hammer.
    y = np.zeros_like(t)
    stretch = .00016 + .0000004*f
    for n, amp in enumerate([1,.58,.36,.18,.21,.11,.09,.055,.036,.028,.018,.012], 1):
        hz = f*n*np.sqrt((1+stretch*n*n)/(1+stretch))
        if hz > 10700:
            break
        phase = rng.uniform(-.32,.32)
        strings = sum(weight*np.sin(tau*(hz+offset*n)*t + phase)
                      for weight,offset in [(.66,0),(.19,-.27),(.15,.37)])
        decay = .38+.00043*f+.18*(n-1)
        y += amp * strings * (.62*np.exp(-decay*t)+.38*np.exp(-(3+1.4*n)*t))
    noise = np.convolve(rng.normal(size=len(t)), np.ones(5)/5, mode='same')
    return (y + .16*noise*np.exp(-64*t)) * (1-np.exp(-950*t))

for instrument in ('Rhodes','Acoustic'):
    (root/instrument).mkdir(parents=True,exist_ok=True)
    for octave in range(3,8):
        for note,step in zip('cdega',[0,2,4,7,9]):
            if octave == 7 and step > 2:
                continue
            midi = 12*(octave+1)+step
            f = 440 * 2**((midi-69)/12)
            x = rhodes(f) if instrument=='Rhodes' else piano(f,np.random.default_rng(midi))
            x *= np.clip((7-t)/.65,0,1)**2
            gain = 6600 * (min(1,440/f)**.17) / np.sqrt(np.mean(x[:rate//2]**2))
            x *= min(gain,25200/np.max(np.abs(x)))
            with wave.open(str(root/instrument/f'{note}{octave}.wav'),'wb') as out:
                out.setparams((1,2,rate,0,'NONE','not compressed'))
                out.writeframes(x.round().astype('<i2').tobytes())
