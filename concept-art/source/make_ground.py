# python3 make_ground.py : painted, tiling ground textures. RGB = colour (sRGB), A = height for blending and relief.
import numpy as np, os, math, subprocess
N = 1024; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Art', 'Textures'); os.makedirs(OUT, exist_ok=True); R = np.random.default_rng(4)

def noise(freq, seed):
    r = np.random.default_rng(seed); g = r.random((freq, freq)); t = np.arange(N)/N*freq; i = t.astype(int); f = t-i; f = f*f*(3-2*f); j = (i+1) % freq
    a = g[np.ix_(i, i)]*(1-f)[None]+g[np.ix_(i, j)]*f[None]; b = g[np.ix_(j, i)]*(1-f)[None]+g[np.ix_(j, j)]*f[None]; return a*(1-f)[:, None]+b*f[:, None]
def fbm(freq, seed, o=5, gain=.5): return sum(noise(freq*2**k, seed+k)*gain**k for k in range(o))/sum(gain**k for k in range(o))
def norm(a): return (a-a.min())/(a.max()-a.min())
def mix(a, b, t): return a+(b-a)*t[..., None]
def rgb(h): return np.array([int(h[i:i+2], 16) for i in (1, 3, 5)], float)
def save(name, c, h):
    a = np.dstack([np.clip(c, 0, 255), norm(h)*255]).astype('u1'); subprocess.run(['magick', '-size', f'{N}x{N}', '-depth', '8', 'rgba:-', 'PNG32:'+os.path.join(OUT, name+'.png')], input=a.tobytes(), check=True); print(name, c.reshape(-1, 3).mean(0).round())
def blur(a, r): # wraps around
    k = np.exp(-.5*(np.fft.fftfreq(N)*N/r)**2); k /= k.sum(); K = np.fft.fft(k); return np.real(np.fft.ifft2(np.fft.fft2(a)*K[None]*K[:, None]))
def strokes(n, length, width, tone, seed):
    """Short leaf shaped strokes, later ones on top; returns tone and height."""
    r = np.random.default_rng(seed); im = np.full((N, N), 90.); hi = np.full((N, N), 40.); flow = fbm(3, seed+50, 3)
    for k in range(n):
        x, y = r.random(2)*N; a = flow[int(y), int(x)]*9+r.normal(0, .55); L = length*r.uniform(.6, 1.3); w = width*r.uniform(.6, 1.2); u = k/n; q = int(L)+2; g = np.arange(-q, q+1); I, J = int(y)+g, int(x)+g
        dx, dy = J[None]-x, I[:, None]-y; s = dx*math.cos(a)+dy*math.sin(a); o = np.abs(-dx*math.sin(a)+dy*math.cos(a)); half = w*np.clip(np.minimum((s+L*.25)/(L*.25), 1-s/L), 0, 1); m = np.clip(half-o+.5, 0, 1)*(half > 0); ix = np.ix_(I % N, J % N)
        im[ix] += (tone(u, r)-im[ix])*m; hi[ix] += (50+u*170-hi[ix])*m
    return im, hi

# grass is a neutral light and dark pattern (128 = unchanged) because each island tints it
t, h = strokes(26000, 21, 2.6, lambda u, r: 84+u*62+r.normal(0, 13), 1); t = blur(t, .8); patch = fbm(4, 9, 4); v = t+(patch-.5)*34; v += 128-v.mean()
c = np.stack([v*1.02+(patch-.5)*22, v, v*.93-(patch-.5)*14], -1); save('GroundGrass', c, h+(patch-.5)*60)
# sand: soft wind ripples and fine grain
y = np.arange(N)/N; X, Y = np.meshgrid(y, y); warp = fbm(3, 21, 3); rip = .5+.5*np.sin(2*np.pi*(Y*17+warp*3.2+.35*np.sin(2*np.pi*X))); rip = rip**1.6*norm(fbm(3, 33, 3)); grain = R.normal(0, 1, (N, N)); c = mix(rgb('#dcc08a'), rgb('#f0dcae'), norm(rip*.7+fbm(4, 41)*.9))+grain[..., None]*3.4
for k in range(420):
    x, z, r = R.integers(0, N), R.integers(0, N), R.uniform(1.2, 3.4); yy, xx = np.ogrid[-5:6, -5:6]; m = np.clip(r-np.hypot(xx, yy)+.5, 0, 1); I, J = (z+np.arange(-5, 6)) % N, (x+np.arange(-5, 6)) % N; s = c[np.ix_(I, J)]; c[np.ix_(I, J)] = s+(rgb(('#b79c74', '#fff2d2', '#a8a096')[k % 3])-s)*m[..., None]*.75
save('GroundSand', c, rip*.8+fbm(8, 5)*.3)
# rock: layered blocks with cracks
def voronoi(n, seed, sx=1., sy=1.):
    r = np.random.default_rng(seed); g = int(n); jx, jy, val = r.random((g, g)), r.random((g, g)), r.random((g, g)); U = (X+(fbm(5, seed+3, 4)-.5)*.09) % 1*g; V = (Y+(fbm(5, seed+4, 4)-.5)*.09) % 1*g; iu, iv = U.astype(int), V.astype(int); d1 = np.full((N, N), 9.); d2 = d1.copy(); w = np.zeros((N, N))
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            p, q = (iu+a) % g, (iv+b) % g; d = np.hypot((iu+a+jx[q, p]-U)*sx, (iv+b+jy[q, p]-V)*sy); near = d < d1; d2 = np.where(near, d1, np.minimum(d2, d)); w = np.where(near, val[q, p], w); d1 = np.where(near, d, d1)
    return d2-d1, w
e1, w1 = voronoi(5, 3, .6, 1.5); e2, w2 = voronoi(13, 8, .7, 1.3); f = fbm(6, 71, 6, .62); lay = .5+.5*np.sin(2*np.pi*(Y*8+f*1.6)); crack = blur(np.clip(e1*4, 0, 1), 1.5); h = w1*.55+w2*.22+f*.5+lay*.12+crack*.12
c = mix(rgb('#857b70'), rgb('#bcb0a0'), norm(w1*.45+w2*.22+f*1.1+lay*.16)); c *= (.86+.14*crack)[..., None]; g = np.roll(h, 3, 0)-h; c += np.clip(g*160, -26, 26)[..., None]; c = mix(c, rgb('#84875c'), np.clip((fbm(5, 88, 4)-.55)*4, 0, .35)); save('GroundRock', c, h)
# dirt: trodden earth with a few pebbles
f = fbm(5, 101, 6, .62); c = mix(rgb('#86643f'), rgb('#b8956a'), norm(f))+R.normal(0, 3.5, (N, N))[..., None]; h = f*.8
for k in range(620):
    x, z, r, q = R.integers(0, N), R.integers(0, N), R.uniform(2, 8), R.uniform(.6, 1.); g = np.arange(-10, 11); m = np.clip(r-np.hypot(g[None], g[:, None]/q)+.5, 0, 1); ix = np.ix_((z+g) % N, (x+g) % N); lit = (g[None]*-.8-g[:, None])[..., None]*2.2; c[ix] += (rgb(('#a89880', '#8f8272', '#c4b49a')[k % 3])+lit-c[ix])*m[..., None]*.9; h[ix] += m*.35
save('GroundDirt', c, h)
