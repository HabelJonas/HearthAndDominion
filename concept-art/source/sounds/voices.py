"""All spoken lines of the game. Piper speaks them, then every role gets its own pitch, throat and room.
   usage: voices.py [out folder] [only these roles ...]      needs Piper and its four voices in the work folder, see getvoices.sh"""
import sys, os, wave, subprocess, multiprocessing as mp, numpy as np, zlib, unicodedata
S = os.environ.get('HD_SOUNDS', '/tmp/hearth-sounds'); OUT = sys.argv[1] if len(sys.argv) > 1 else S + '/say'; ONLY = set(sys.argv[2:]); RATE = 22050
EVENTS = os.environ.get('EVENTS', '').split() # adds lines without speaking all the others again: EVENTS='douse fire' voices.py, then pack.py
SPEAKERS = [int(n) for n in os.environ.get('SPEAKERS', '').split()] # the same for new voices: SPEAKERS='4 5' voices.py say villager
MAN, MOOD, WOMAN, GREEK = 'de_DE-thorsten-medium', 'de_DE-thorsten_emotional-medium', 'de_DE-kerstin-low', 'el_GR-rapunzelina-medium'; ANGRY, CALM, MERRY = 1, 4, 0
# role: list of speakers (model, mood, pitch, throat, tempo, effect). Throat below 1 is a bigger body.
CAST = {
    'de': dict(villager=[(MAN, None, 1, 1, 1, ''), (MAN, None, 1.17, 1.07, 1.06, ''), (MAN, None, .84, .92, .97, ''), (WOMAN, None, 1.03, 1.01, .92, ''), (WOMAN, None, 1.17, 1.08, .97, '')], hunter=[(MAN, None, .93, .95, .98, '')], spearman=[(MOOD, ANGRY, .98, .98, 1, ''), (MAN, None, .9, .95, 1.05, '')], archer=[(MOOD, ANGRY, 1.1, 1.05, 1.04, '')], rider=[(MAN, None, .88, .93, 1.02, 'helmet')], champion=[(MOOD, ANGRY, .77, .87, .95, 'helmet')],
        monk=[(MAN, None, .82, .93, .86, 'chapel')], sailor=[(MAN, None, .87, .9, 1.06, 'far')], crew=[(MOOD, ANGRY, .9, .93, 1.02, '')], crier=[(WOMAN, None, 1, 1, 1, 'hall')]),
    'gr': dict(villager=[(GREEK, None, .66, .88, 1.04, ''), (GREEK, None, .76, .94, 1.08, ''), (GREEK, None, .57, .84, .98, ''), (GREEK, None, .94, .98, 1.02, ''), (GREEK, None, 1.1, 1.05, 1.06, '')], hunter=[(GREEK, None, .63, .87, 1, '')], spearman=[(GREEK, None, .6, .85, 1.1, ''), (GREEK, None, .67, .88, 1.12, '')], archer=[(GREEK, None, .72, .91, 1.12, '')], rider=[(GREEK, None, .62, .86, 1.1, '')], champion=[(GREEK, None, .54, .82, 1.04, 'helmet')],
        monk=[(GREEK, None, .59, .86, .88, 'chapel')], sailor=[(GREEK, None, .6, .85, 1.1, 'far')], crew=[(GREEK, None, .57, .83, 1.1, '')], crier=[(GREEK, None, 1, 1, 1.02, 'hall')])}
WORK_DE = dict(wood=['Ich hacke Holz.', 'In den Wald!'], stone=['Auf zum Steinbruch!', 'Ich klopfe Steine.'], gold=['Ab in die Mine!', 'Gold! Das glänzt!'], food=['Ich sammle Beeren.', 'Ich hole Essen.'], farm=['Auf das Feld!', 'Die Ernte ruft.'], water=['Ich hole Wasser.', 'Auf zum Brunnen!'], fish=['Ich gehe fischen.', 'Die Fische beißen heute.'], build=['An die Arbeit!', 'Stein auf Stein.', 'Das wird ein schönes Haus.'], repair=['Ich flicke das.', 'Das haben wir gleich.'])
WORK_GR = dict(wood=['Πάω για ξύλα.', 'Στο δάσος!'], stone=['Πάω στο λατομείο.', 'Σπάω πέτρες.'], gold=['Στο ορυχείο!', 'Χρυσάφι!'], food=['Μαζεύω καρπούς.', 'Φέρνω φαγητό.'], farm=['Στο χωράφι!', 'Ώρα για θερισμό.'], water=['Φέρνω νερό.', 'Στο πηγάδι!'], fish=['Πάω για ψάρεμα.', 'Τα ψάρια τσιμπάνε.'], build=['Στη δουλειά!', 'Χτίζω.', 'Πέτρα πάνω στην πέτρα.'], repair=['Το φτιάχνω.', 'Θα γίνει σαν καινούριο.'])
LINES = {
    'de': dict(
        villager=dict(pray=['Ich gehe beten.', 'Auf zur Kirche!', 'Der Herr sei mit uns.'], douse=['Ich lösche!', 'Wasser marsch!', 'Schnell, Wasser!'], select=['Ja?', 'Was gibt es?', 'Ich höre.', 'Was soll ich tun?', 'Guten Tag!', 'Zu Diensten.'], poke=['Schon wieder ich?', 'Lass mich doch arbeiten!', 'Hör auf, mich zu stupsen!'], move=['Ich gehe schon.', 'Bin unterwegs.', 'Wird gemacht.'], fight=['Auf sie!', 'Weg von hier!'], born=['Da bin ich!', 'Bereit zur Arbeit.'], die=['Aah!', 'Oh nein!'], **WORK_DE),
        hunter=dict(douse=['Ich lösche!', 'Schnell, Wasser!'], select=['Leise!', 'Ich bin auf der Pirsch.', 'Ja? Was gibt es?'], poke=['Du verscheuchst das Wild!'], move=['Bin unterwegs.', 'Ich schleiche mich an.'], hunt=['Auf die Jagd!', 'Ich folge der Fährte.'], fight=['Der gehört mir!', 'Gut gezielt!'], wall=['Auf die Mauer!'], born=['Waidmannsheil!'], die=['Aah!']),
        spearman=dict(douse=['Wir löschen das Feuer!', 'Schnell, Wasser!'], select=['Bereit!', 'Zu Befehl!', 'Jawohl!', 'Was befehlt Ihr?'], poke=['Ich bin im Dienst!'], move=['Vorwärts!', 'Marsch!', 'Wir rücken vor!'], fight=['Zum Angriff!', 'Für Herd und Heimat!', 'Drauf!'], hold=['Wir halten stand!'], wall=['Auf die Mauer!'], born=['Melde mich zum Dienst!'], die=['Aah!', 'Argh!']),
        archer=dict(douse=['Ich hole Wasser!', 'Ich lösche!'], select=['Der Bolzen liegt!', 'Bereit!', 'Wohin soll ich zielen?'], poke=['Vorsicht, die ist geladen!'], move=['Wir ziehen weiter!', 'Schon unterwegs!'], fight=['Legt an!', 'Schuss!', 'Den treffe ich!'], hold=['Ich bleibe hier!'], wall=['Auf die Mauer!', 'Von oben trifft man besser!'], born=['Die Armbrust ist gespannt!'], die=['Aah!']),
        rider=dict(select=['Ihr ruft?', 'Mein Schwert gehört Euch.', 'Mein Ross ist gesattelt.'], poke=['Finger weg von der Rüstung!'], move=['Im Galopp!', 'Folgt mir!', 'Auf die Pferde!'], fight=['Lanzen nieder!', 'Attacke!', 'Reitet sie nieder!'], hold=['Hier kommt keiner vorbei.'], born=['Ein Ritter zu Euren Diensten.'], die=['Aah!']),
        champion=dict(douse=['Wir löschen das Feuer!', 'Der Orden hilft!'], select=['Der Orden hört!', 'Eisen, Stein und Glaube!', 'Sprecht!'], poke=['Geduld ist eine Tugend!'], move=['Schritt für Schritt!', 'Der Orden marschiert!'], fight=['Für den Orden!', 'Kein Zurück!', 'Kniet nieder!'], hold=['Wir weichen nicht!'], born=['Der Orden ist bereit!'], die=['Aah!']),
        monk=dict(select=['Friede sei mit dir.', 'Ja, mein Kind?', 'Gesegnet seist du.'], poke=['Herr, gib mir Geduld.'], move=['Ich wandere.', 'In aller Ruhe.'], heal=['Sei geheilt.', 'Halte still, mein Sohn.'], convert=['Höre auf mich!', 'Kehre um!'], pray=['Lasst uns beten.', 'Ora et labora.'], relic=['Ein Heiligtum!'], born=['Gelobt sei der Herr.'], die=['Aah!']),
        sailor=dict(select=['Ahoi!', 'Alles klar an Bord.', 'Wohin geht die Fahrt?'], poke=['Mir wird gleich schlecht!'], move=['Leinen los!', 'Setzt die Segel!', 'Volle Fahrt!'], fight=['Klar zum Gefecht!', 'Versenkt sie!'], board=['Alle Mann an Bord!'], land=['Land in Sicht!'], born=['Das Schiff ist bereit!']),
        crew=dict(select=['Was sollen wir brechen?', 'Geladen und gespannt!', 'Das Gerät ist bereit!'], poke=['Finger weg vom Hebel!'], move=['Schiebt an!', 'Hau ruck!', 'Langsam, langsam!'], fight=['Reißt die Mauer ein!', 'Los, werft!', 'Alle zugleich!'], born=['Frisch aus der Werkstatt!'], die=['Weg hier!']),
        crier=dict(fire=['Feuer! Holt Wasser!', 'Es brennt! Wir brauchen Wasser!'], alarm=['Wir werden angegriffen!', 'Zu den Waffen!'], wood=['Nicht genug Holz!'], food=['Nicht genug Nahrung!'], water=['Nicht genug Wasser!'], stone=['Nicht genug Stein!'], gold=['Nicht genug Gold!'], faith=['Nicht genug Glaube!'], houses=['Wir brauchen mehr Häuser!'], age=['Ein neues Zeitalter beginnt!'], hunger=['Die Leute hungern!'], thirst=['Die Leute haben Durst!'], victory=['Der Sieg ist unser!'], defeat=['Alles ist verloren.'], wall=['Die Mauer ist gefallen!'], gate=['Das Tor ist gefallen!'], tower=['Ein Turm ist gefallen!'], landing=['Feinde landen an unserer Küste!'])),
    'gr': dict(
        villager=dict(pray=['Πάω να προσευχηθώ.', 'Πάμε στον ναό!', 'Οι θεοί να μας ακούσουν.'], douse=['Σβήνω τη φωτιά!', 'Νερό, γρήγορα!', 'Φέρνω νερό!'], select=['Ναι;', 'Τι θέλεις;', 'Σε ακούω.', 'Τι να κάνω;', 'Χαίρε!', 'Στη διάθεσή σου.'], poke=['Πάλι εγώ;', 'Άσε με να δουλέψω!', 'Μη με σκουντάς!'], move=['Πηγαίνω.', 'Αμέσως!', 'Έφυγα!'], fight=['Πάνω τους!', 'Φύγετε από εδώ!'], born=['Εδώ είμαι!', 'Έτοιμος για δουλειά.'], die=['Αα!', 'Όχι!'], **WORK_GR),
        hunter=dict(douse=['Σβήνω τη φωτιά!', 'Νερό, γρήγορα!'], select=['Ησυχία!', 'Ακολουθώ τα ίχνη.', 'Ναι;'], poke=['Θα τρομάξεις τα ελάφια!'], move=['Πηγαίνω.', 'Περπατάω σιγά.'], hunt=['Στο κυνήγι!', 'Η Άρτεμις είναι μαζί μας.'], fight=['Είναι δικός μου!', 'Καλή βολή!'], wall=['Στα τείχη!'], born=['Καλό κυνήγι!'], die=['Αα!']),
        spearman=dict(douse=['Σβήνουμε τη φωτιά!', 'Νερό, γρήγορα!'], select=['Έτοιμος!', 'Στις διαταγές σου!', 'Μάλιστα!', 'Τι διατάζεις;'], poke=['Είμαι σε υπηρεσία!'], move=['Εμπρός!', 'Προχωράμε!', 'Κρατήστε τη φάλαγγα!'], fight=['Επίθεση!', 'Για την πόλη μας!', 'Αλαλά!'], hold=['Κρατάμε τη θέση!'], wall=['Στα τείχη!'], born=['Ο οπλίτης είναι έτοιμος!'], die=['Αα!', 'Ωχ!']),
        archer=dict(douse=['Φέρνω νερό!', 'Σβήνω τη φωτιά!'], select=['Το τόξο είναι έτοιμο!', 'Πού να σημαδέψω;', 'Έτοιμος!'], poke=['Πρόσεχε τα βέλη!'], move=['Προχωράμε!', 'Ελαφρά και γρήγορα!'], fight=['Ρίξτε!', 'Τα βέλη στον ουρανό!', 'Τον βλέπω!'], hold=['Μένω εδώ!'], wall=['Στα τείχη!', 'Από ψηλά βλέπω καλύτερα!'], born=['Τα βέλη είναι έτοιμα!'], die=['Αα!']),
        rider=dict(select=['Με κάλεσες;', 'Το άλογό μου είναι έτοιμο.', 'Γρήγορος σαν τον άνεμο!'], poke=['Μην τρομάζεις το άλογο!'], move=['Στα άλογα!', 'Καλπάστε!', 'Ακολουθήστε με!'], fight=['Έφοδος!', 'Πάνω τους!', 'Κυνηγήστε τους!'], hold=['Κανείς δεν περνάει.'], born=['Ο ιππέας είναι εδώ!'], die=['Αα!']),
        champion=dict(douse=['Σβήνουμε τη φωτιά!', 'Νερό, γρήγορα!'], select=['Οι εταίροι ακούνε!', 'Διέταξε!', 'Θάλασσα, μάρμαρο και θεοί!'], poke=['Υπομονή!'], move=['Η σφήνα προχωρά!', 'Μαζί μου, εταίροι!'], fight=['Για τη δόξα!', 'Σπάστε τη γραμμή τους!', 'Έφοδος!'], hold=['Δεν υποχωρούμε!'], born=['Οι εταίροι είναι έτοιμοι!'], die=['Αα!']),
        monk=dict(select=['Ειρήνη μαζί σου.', 'Ναι, παιδί μου;', 'Οι θεοί ακούνε.'], poke=['Θεοί, δώστε μου υπομονή.'], move=['Με την ησυχία μου.', 'Οι θεοί με οδηγούν.'], heal=['Να γιατρευτείς.', 'Μείνε ακίνητος.'], convert=['Άκουσε τους θεούς!', 'Έλα μαζί μας!'], pray=['Ας προσευχηθούμε.', 'Μεγάλε Δία, άκουσέ μας.'], relic=['Ιερό κειμήλιο!'], born=['Οι θεοί με έστειλαν.'], die=['Αα!']),
        sailor=dict(select=['Καπετάνιε;', 'Όλα καλά στο πλοίο.', 'Η θάλασσα μας καλεί.'], poke=['Θα με ζαλίσεις!'], move=['Ανοίξτε τα πανιά!', 'Κουπιά στο νερό!', 'Λύστε τα σχοινιά!'], fight=['Στη μάχη!', 'Βυθίστε τους!'], board=['Όλοι στο πλοίο!'], land=['Στεριά!'], born=['Το πλοίο είναι έτοιμο!']),
        crew=dict(select=['Τι να γκρεμίσουμε;', 'Έτοιμο και γεμάτο!', 'Η μηχανή περιμένει!'], poke=['Μην αγγίζεις τον μοχλό!'], move=['Σπρώξτε!', 'Όλοι μαζί!', 'Σιγά, σιγά!'], fight=['Γκρεμίστε το τείχος!', 'Τώρα, ρίξτε!', 'Όλοι μαζί, τώρα!'], born=['Η μηχανή είναι έτοιμη!'], die=['Φύγετε!']),
        crier=dict(fire=['Φωτιά, φέρτε νερό!', 'Πιάσαμε φωτιά, χρειαζόμαστε νερό!'], alarm=['Μας επιτίθενται!', 'Στα όπλα!'], wood=['Δεν έχουμε αρκετό ξύλο!'], food=['Δεν έχουμε αρκετό φαγητό!'], water=['Δεν έχουμε αρκετό νερό!'], stone=['Δεν έχουμε αρκετή πέτρα!'], gold=['Δεν έχουμε αρκετό χρυσάφι!'], faith=['Δεν έχουμε αρκετή πίστη!'], houses=['Χρειαζόμαστε περισσότερα σπίτια!'], age=['Μια νέα εποχή αρχίζει!'], hunger=['Ο λαός πεινάει!'], thirst=['Ο λαός διψάει!'], victory=['Η νίκη είναι δική μας!'], defeat=['Όλα χάθηκαν.'], wall=['Το τείχος έπεσε!'], gate=['Η πύλη έπεσε!'], tower=['Ένας πύργος έπεσε!'], landing=['Εχθροί αποβιβάζονται στην ακτή μας!']))}
HER = {'Έτοιμος για δουλειά.': 'Έτοιμη για δουλειά.'} # what women say differently
CRIES = {'de': ['Für Herd und Heimat!', 'Zum Angriff!'], 'gr': ['Αλαλά!', 'Για την πόλη μας!']} # many throats at once
EFFECT = {'': '', 'helmet': 'aecho=.9:.55:3.1|7.3:.42|.2,equalizer=f=1350:t=q:w=1.1:g=5,equalizer=f=260:t=q:w=1:g=-3', 'chapel': 'aecho=.85:.7:41|67|97|139|193|271|373:.34|.3|.25|.2|.15|.1|.06', 'hall': 'aecho=.9:.7:23|47|83|127:.22|.16|.1|.06', 'far': 'aecho=.9:.6:61|113:.16|.08,highpass=f=170'}
def read(f):
    with wave.open(f) as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(np.float32) / 32768
def write(f, x):
    with wave.open(f, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
def tidy(x, loud=-17.0, tail=.05):
    """cuts the silence, evens the loudness and keeps peaks below the limit"""
    n = int(.01 * RATE); e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, 'same')); on = np.nonzero(e > max(e.max() * .025, 1e-4))[0]; a, b = max(0, on[0] - int(.008 * RATE)), min(len(x), on[-1] + int(tail * RATE)); x = x[a:b].copy(); k = min(len(x) // 4, int(.004 * RATE)); x[:k] *= np.linspace(0, 1, k); k = min(len(x) // 3, int(tail * RATE)); x[-k:] *= np.linspace(1, 0, k) ** 1.5
    e = np.sqrt(np.convolve(x ** 2, np.ones(n * 2) / (n * 2), 'same')); g = 10 ** (loud / 20) / np.sqrt(np.mean(x[e > e.max() * .2] ** 2)); x = x * g; return np.tanh(x * 1.05) / np.tanh(1.05) * .97 if np.abs(x).max() > .7 else x
def treat(job):
    raw, out, (model, mood, pitch, throat, tempo, effect), rate = job[:4]; f = [f'aresample={RATE}']
    if throat != 1: f += [f'asetrate={RATE * throat:.0f}', f'aresample={RATE}']
    if pitch != 1 or tempo != 1 or throat != 1: f += [f'rubberband=pitch={pitch / throat:.4f}:tempo={tempo / throat:.4f}:formant=preserved:pitchq=quality:window=short']
    f += ['highpass=f=95', 'equalizer=f=3000:t=q:w=1:g=2.5', 'acompressor=threshold=.09:ratio=3:attack=4:release=90:makeup=2'];
    if EFFECT[effect]: f += ['apad=pad_dur=0.4', EFFECT[effect]]
    tmp = out + '.tmp.wav'; subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', raw, '-af', ','.join(f), '-ac', '1', '-ar', str(RATE), tmp], check=True); x = tidy(read(tmp), tail=.05 if effect in ('', 'helmet') else .22); os.remove(tmp); write(out, x); return os.path.basename(out), len(x) / RATE
def jobs():
    for people, cast in CAST.items():
        for role, speakers in cast.items():
            for v, sp in enumerate(speakers):
                for event, lines in LINES[people][role].items():
                    for i, text in enumerate(lines): yield people, role, v, event, i, HER.get(text, text) if role == 'villager' and v > 2 else text, sp
        for i, text in enumerate(CRIES[people]):
            for k in range(9): r = np.random.default_rng(k + i * 50); base = CAST[people]['spearman'][k % 2]; yield people, 'cry', k, 'cry', i, text, (base[0], base[1], base[2] * r.uniform(.86, 1.16), base[3] * r.uniform(.94, 1.05), base[4] * r.uniform(.95, 1.05), '')
def expected(text): return .22 + .062 * sum(c.isalpha() for c in text) + .16 * sum(c in ',.!?;' for c in text[:-1])
TAKES = 6
def cut(x, rate, text):
    """The Greek voice babbles on after very short lines. The text itself always comes first, so everything after the pause that fits its length best is dropped."""
    e = np.sqrt(np.convolve(x ** 2, np.ones(220) / 220, 'same')); on = np.nonzero(e > e.max() * .05)[0]; ends = [on[k] for k in np.nonzero(np.diff(on) > .055 * rate)[0]] + [on[-1]]; want = expected(text) * 1.25; best = min(ends, key=lambda q: abs(np.log(max(q - on[0], 1) / rate / want))); return x[:min(len(x), best + int(.05 * rate))]
def speak(args):
    """says every text several times; the takes with the most natural length are used, a different one for each speaker"""
    model, todo = args; import onnxruntime; from piper import PiperVoice, SynthesisConfig; path = f'{S}/voices/{model}/{model}.onnx'; v = PiperVoice.load(path); o = onnxruntime.SessionOptions(); o.intra_op_num_threads = 2; o.inter_op_num_threads = 1; v.session = onnxruntime.InferenceSession(path, sess_options=o, providers=['CPUExecutionProvider']); done = []; texts = {}
    if '\u0327' not in v.config.phoneme_id_map: whole = v.phonemize; v.phonemize = lambda t: [list(unicodedata.normalize('NFC', ''.join(p))) for p in whole(t)] # the ch of "ich" arrives in two pieces, and this voice only knows it as one
    for t in todo: texts.setdefault((t[5], t[6][1]), []).append(t)
    for (text, mood), users in texts.items():
        takes = []
        for k in range(TAKES):
            raw = f'{RAW}/{model}-{zlib.crc32(text.encode())}-{mood}-{k}.wav'
            with wave.open(raw, 'wb') as w: v.synthesize_wav(text, w, syn_config=SynthesisConfig(speaker_id=mood, noise_scale=.667 if model == WOMAN else .5, noise_w_scale=.6 if model == WOMAN else .36))
            x = read(raw)
            if model == GREEK and len(text.split()) < 4: x = cut(x, v.config.sample_rate, text); write(raw, x)
            e = np.sqrt(np.convolve(x ** 2, np.ones(200) / 200, 'same')); on = np.nonzero(e > e.max() * .04)[0]; d = (on[-1] - on[0]) / v.config.sample_rate; gap = np.diff(np.nonzero(e > e.max() * .04)[0]).max() / v.config.sample_rate; takes.append((abs(np.log(d / expected(text))) + max(0, gap - .3) * 3, raw, d))
        if users[0][3] == 'die': takes = [(-t[2] if t[2] < .9 else 9, t[1], t[2]) for t in takes]
        takes.sort(); good = [t for t in takes if t[0] < .45] or takes[:1]
        for n, (people, role, k, event, i, text, sp) in enumerate(users): t = good[n % len(good)]; done.append((t[1], f'{OUT}/{people}-{role}{"" if role == "cry" else k + 1}-{event}-{i + 1}{"-" + str(k) if role == "cry" else ""}.wav', sp, v.config.sample_rate, t[0], text))
    return done
RAW = S + '/raw'
if __name__ == '__main__':
    import time; t0 = time.time(); os.makedirs(OUT, exist_ok=True); os.makedirs(RAW, exist_ok=True); all_ = [j for j in jobs() if (not ONLY or j[1] in ONLY) and (not EVENTS or j[3] in EVENTS) and (not SPEAKERS or j[2]+1 in SPEAKERS)]; by = {}
    for j in all_: by.setdefault((j[6][0], zlib.crc32(j[5].encode()) % (4 if j[6][0] == GREEK else 2)), []).append(j)
    with mp.get_context('spawn').Pool(8) as pool: done = [d for part in pool.map(speak, [(k[0], v) for k, v in by.items()]) for d in part]
    t1 = time.time(); odd = sorted({(round(d[4], 2), d[5]) for d in done if d[4] > .45}, reverse=True); print('lines without a natural take:', odd)
    with mp.Pool(6) as pool: made = pool.map(treat, done, chunksize=4)
    # a crowd that shouts together
    for people in CAST:
        for i in range(len(CRIES[people])):
            if ONLY and 'cry' not in ONLY or EVENTS and 'cry' not in EVENTS: continue
            files = [f'{OUT}/{people}-cry-cry-{i + 1}-{k}.wav' for k in range(9)]; r = np.random.default_rng(i); parts = [read(f) for f in files]; n = max(map(len, parts)) + int(.5 * RATE); mix = np.zeros(n)
            for x in parts: at = int(r.uniform(0, .13) * RATE); mix[at:at + len(x)] += x * r.uniform(.5, 1)
            for d, g in ((.031, .3), (.067, .22), (.121, .14), (.19, .08)): k = int(d * RATE); mix[k:] += mix[:-k] * g
            write(f'{OUT}/{people}-cry-{i + 1}.wav', tidy(mix / np.abs(mix).max(), -14, .3)); [os.remove(f) for f in files]
    lens = [d for _, d in made]; print(len(made), 'lines,', round(sum(lens)), 's of speech, spoken in', round(t1 - t0, 1), 's, treated in', round(time.time() - t1, 1), 's; longest', max(made, key=lambda m: m[1]), 'shortest', min(made, key=lambda m: m[1]))
