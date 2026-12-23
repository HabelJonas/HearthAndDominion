"""Small synthesizer for the sounds of Hearth & Dominion. Everything is made from noise, resonances and sine waves."""
import numpy as np, wave, subprocess, os
SR = 44100
def rng(seed): return np.random.default_rng(seed)
def T(d): return np.arange(int(d * SR)) / SR
def noise(d, r): return r.standard_normal(int(d * SR))
def env(d, a=.002, h=0, r=.1, curve=4.0):
    """attack, hold and an exponential fall"""
    t = T(d); e = np.ones_like(t); e = np.where(t < a, t / max(a, 1e-5), e); f = t - a - h; return np.where(f > 0, np.exp(-f * curve / max(r, 1e-4)), e)
def biquad(x, b, a):
    # direct form II, in blocks through a recursive filter written with numpy only
    b = np.asarray(b) / a[0]; a = np.asarray(a) / a[0]; y = np.empty_like(x); z1 = z2 = 0.0; b0, b1, b2 = b; _, a1, a2 = a
    xs = x.tolist(); out = [0.0] * len(xs)
    for i, v in enumerate(xs): o = b0 * v + z1; z1 = b1 * v - a1 * o + z2; z2 = b2 * v - a2 * o; out[i] = o
    return np.array(out)
def _w(f): return 2 * np.pi * min(max(f, 10), SR * .49) / SR
def lp(x, f, q=.707): w = _w(f); al = np.sin(w) / (2 * q); c = np.cos(w); return biquad(x, [(1 - c) / 2, 1 - c, (1 - c) / 2], [1 + al, -2 * c, 1 - al])
def hp(x, f, q=.707): w = _w(f); al = np.sin(w) / (2 * q); c = np.cos(w); return biquad(x, [(1 + c) / 2, -(1 + c), (1 + c) / 2], [1 + al, -2 * c, 1 - al])
def bp(x, f, q=2.0): w = _w(f); al = np.sin(w) / (2 * q); c = np.cos(w); return biquad(x, [al, 0, -al], [1 + al, -2 * c, 1 - al])
def shape(x, curve):
    """multiplies the spectrum with a curve given as {frequency: decibel}"""
    n = len(x); X = np.fft.rfft(x, n * 2); f = np.fft.rfftfreq(n * 2, 1 / SR); ks = sorted(curve); g = np.interp(np.log10(np.maximum(f, 10)), np.log10(ks), [curve[k] for k in ks]); return np.fft.irfft(X * 10 ** (g / 20), n * 2)[:n]
def modes(d, parts, r=None, strike=.0008):
    """struck body: a sum of ringing partials (frequency, loudness, seconds until quiet)"""
    t = T(d); y = np.zeros_like(t); r = r or rng(1)
    for f, a, dec in parts: y += a * np.sin(2 * np.pi * f * t + r.uniform(0, 6.28)) * np.exp(-t * 5 / dec)
    return y * np.minimum(1, t / strike)
def mix(*parts, d=None):
    """parts are (sound, start in seconds, loudness)"""
    n = max(int(s * SR) + len(x) for x, s, _ in parts); n = max(n, int(d * SR)) if d else n; y = np.zeros(n)
    for x, s, g in parts: i = int(s * SR); y[i:i + len(x)] += x * g
    return y
def sat(x, k=1.5): return np.tanh(x * k) / np.tanh(k)
def norm(x, peak=.9): m = np.max(np.abs(x)); return x * (peak / m) if m > 0 else x
def room(x, size=.25, wet=.18, seed=5, bright=5000):
    """a short, soft reverberation"""
    r = rng(seed); n = int(size * SR); ir = r.standard_normal(n) * np.exp(-np.arange(n) / SR * 6 / size); ir = lp(ir, bright); ir[0] = 0; ir /= np.sqrt(np.sum(ir ** 2)); m = len(x) + n; L = 1 << int(np.ceil(np.log2(m))); w = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L)[:m]; y = np.zeros(m); y[:len(x)] = x; return y + w * wet
def sweep(d, f0, f1, power=1.0):
    t = T(d); k = (t / d) ** power; f = f0 * (f1 / f0) ** k; return np.sin(2 * np.pi * np.cumsum(f) / SR)
def tone(f, d): return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(f, (int(d * SR),))) / SR)
def saw(f, d, parts=24):
    ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, (int(d * SR),))) / SR; top = np.max(f); y = np.zeros(len(ph))
    for k in range(1, parts + 1):
        if top * k > SR * .45: break
        y += np.sin(ph * k) / k
    return y
def fade(x, a=.003, b=.02):
    n = len(x); i, j = max(1, int(a * SR)), max(1, int(b * SR)); y = x.copy(); y[:i] *= np.linspace(0, 1, i); y[-j:] *= np.linspace(1, 0, j); return y
def trim(x, floor=.0015):
    m = np.max(np.abs(x)) * floor; k = np.nonzero(np.abs(x) > m)[0]; return x[:k[-1] + 1] if len(k) else x
def save(name, x, peak=.9, folder=None):
    folder = folder or os.path.join(os.environ.get('HD_SOUNDS', '/tmp/hearth-sounds'), 'snd'); os.makedirs(folder, exist_ok=True); x = norm(fade(trim(x)), peak); p = os.path.join(folder, name + '.wav')
    with wave.open(p, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    return p
