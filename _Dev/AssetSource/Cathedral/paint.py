"""Generate tileable painted surfaces and looping wind. Requires NumPy."""
import numpy as np, struct,zlib,wave
from pathlib import Path
out=Path('Assets/Resources/Vespers')
rng=np.random.default_rng(907)
N=512
y,x=np.mgrid[:N,:N]/N
def noise(n,m=None):
    if m is None:m=n
    grid=rng.standard_normal((m,n))
    a=x*n;b=y*m;i=a.astype(int);j=b.astype(int)
    a-=i;b-=j
    return sum(grid[(j+v)%m,(i+u)%n]*(a if u else 1-a)*(b if v else 1-b) for u in range(2) for v in range(2))
def png(name,rgb):
    def chunk(t,data):return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
    scan=b''.join(b'\0'+row.tobytes() for row in np.clip(rgb,0,255).astype('uint8'))
    (out/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',N,N,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(scan,9))+chunk(b'IEND',b''))
def surface(name,v):
    png(name,v[:,:,None]*np.array([1,.99,.96]))
    a,b=[(v-np.roll(v,1,k))*.019 for k in (0,1)]
    vec=np.stack([b,a,np.ones_like(a)],axis=-1)
    png(name+'Relief',128+126*vec/np.linalg.norm(vec,axis=-1,keepdims=True))
stone=174+noise(4)*17+noise(12)*10+noise(35,65)*9+noise(126)*7+noise(512)*4
surface('Stone',stone-32*(abs(noise(5)+noise(42)*.045)<.019))
surface('Metal',198+noise(7)*12+noise(15,240)*8+noise(512)*6-44*(noise(55)>1.65))
surface('Cloth',177+noise(7)*13+noise(128,8)*14+noise(8,128)*14+noise(512)*6)

surface('Glass',186+noise(10)*32+noise(70)*13-76*(abs(noise(6))<.035))
rate=24000
t=np.arange(rate*32)/rate
# Resonant wind under the existing combat playlist, with a periodic amplitude envelope.
freq=np.fft.rfftfreq(len(t),1/rate)
spectrum=np.exp(-((freq-190)/130)**2)+.18*np.exp(-((freq-660)/68)**2)
wind=np.fft.irfft(np.fft.rfft(rng.standard_normal(len(t)))*spectrum)
song=wind*(.65+.21*np.sin(2*np.pi*t/8)+.13*np.sin(2*np.pi*t/3.2))
with wave.open(str(out/'Procession.wav'),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','NONE'));w.writeframes((song*23000).astype('<i2').tobytes())
