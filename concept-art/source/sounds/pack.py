"""Turns the wave files into small OGG files for the game and writes the list of what there is: name, number of takes, and the factor that makes every sound equally loud to the ear.
How loud something shall seem next to the others is written in Rules in Sounds.cs. usage: pack.py <sounds folder> <voices folder> <Assets/Resources>"""
import sys, os, re, glob, subprocess, wave, numpy as np, multiprocessing as mp
REFERENCE = -16.0 # LUFS of the loudest 200 milliseconds
def weights(f, sr):
    """what the ear makes of every frequency: the two filters of ITU-R BS.1770"""
    z = np.exp(2j * np.pi * f / sr); bq = lambda b, a: (b[0] + b[1] / z + b[2] / z ** 2) / (a[0] + a[1] / z + a[2] / z ** 2)
    K, Q = np.tan(np.pi * 1681.974450955533 / sr), .7071752369554196; h = 10 ** (3.999843853973347 / 20); m = h ** .4996667741545416; a0 = 1 + K / Q + K * K; one = bq([(h + m * K / Q + K * K) / a0, 2 * (K * K - h) / a0, (h - m * K / Q + K * K) / a0], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0])
    K, Q = np.tan(np.pi * 38.13547087602444 / sr), .5003270373238773; a0 = 1 + K / Q + K * K; return np.abs(one * bq([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]))
def loudness(x, sr): n = len(x) + sr // 2; y = np.fft.irfft(np.fft.rfft(x, n) * weights(np.fft.rfftfreq(n, 1 / sr), sr), n); w = int(.2 * sr); c = np.concatenate([[0], np.cumsum(y * y)]); return -.691 + 10 * np.log10(((c[w:] - c[:-w]) / w).max() + 1e-12)
def read(p):
    with wave.open(p) as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768, w.getframerate()
def measure(p): x, sr = read(p); return p, loudness(x, sr), np.abs(x).max()
def ogg(job):
    src, dst, q, k = job; x, sr = read(src); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 's16le', '-ar', str(sr), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', str(q), '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', dst], input=(np.clip(x * k, -1, 1) * 32767).astype('<i2').tobytes(), check=True)
if __name__ == '__main__':
    snd, say, out = sys.argv[1:4]; kinds = {}; add = 'add' in sys.argv[4:] # add: everything that is there stays, and only what lies in the two folders is new or replaced
    if not add and not glob.glob(say + '/*.wav') and glob.glob(f'{out}/Voices/*.ogg'): sys.exit('No voices in ' + say + '. Packing everything would delete the voices of the game. Use "add" for new sounds.')
    for folder, name, q in ((snd, 'Sounds', 5), (say, 'Voices', 4)):
        os.makedirs(f'{out}/{name}', exist_ok=True)
        for f in sorted(glob.glob(folder + '/*.wav')): n = os.path.basename(f)[:-4]; m = re.match(r'(.+)-(\d+)$', n); base, i = (m[1], int(m[2])) if m else (n, 1); kinds.setdefault(f'{name}/{base}', []).append((i, f, q))
    with mp.Pool(12) as pool:
        level = {p: (l, peak) for p, l, peak in pool.map(measure, [f for v in kinds.values() for _, f, _ in v], chunksize=8)}; jobs, lines = [], []
        for k, takes in sorted(kinds.items()):
            mean = np.mean([level[f][0] for _, f, _ in takes]); now = []
            for i, f, q in takes: l, peak = level[f]; g = 10 ** ((np.clip(l, mean - 1, mean + 1) - l) / 20); g = min(g, max(1, .97 / peak)); now.append(l + 20 * np.log10(g)); jobs.append((f, f'{out}/{k}-{i}.ogg', q, g)) # takes of one sound differ by two decibels at most
            lines.append(f'{k} {max(i for i, _, _ in takes)} {np.clip(10 ** ((REFERENCE - np.mean(now)) / 20), .3, 3):.2f}\n')
        want = {j[1] for j in jobs}; keep = [l for l in open(f'{out}/SoundList.txt') if l.split(' ')[0] not in kinds] if add else []; lines = sorted(lines+keep)
        for old in glob.glob(f'{out}/Sounds/*.ogg') + glob.glob(f'{out}/Voices/*.ogg'):
            if old not in want and (not add or re.sub(r'.*/(Sounds|Voices)/(.+)-\d+\.ogg$', r'\1/\2', old) in kinds): os.remove(old); os.path.exists(old + '.meta') and os.remove(old + '.meta')
        pool.map(ogg, jobs, chunksize=8)
    open(f'{out}/SoundList.txt', 'w').write(''.join(lines)); print(len(jobs), 'files,', len(kinds), 'kinds,', round(sum(os.path.getsize(j[1]) for j in jobs) / 1e6, 1), 'MB')
