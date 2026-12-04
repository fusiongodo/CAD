"""Druckwart: arbeitet die Druckqueue (CAD/druckqueue) auf einem oder mehreren P1S ab und zeigt alles auf einer Webseite.

Ablauf je Drucker und Job: hochladen + starten -> Druck (mit Abkühlen + Abschieben am Ende, siehe bambu/dauerdruck)
-> Kamerabild gegen Referenz -> leer: Job nach erledigt/, nächster Job; belegt: einmal nachschieben, dann kalt abräumen,
sonst anhalten, Push aufs Handy, warten auf „Bett ist frei“ auf der Seite.

Eine gemeinsame Queue; den nächsten automatisch druckbaren Job nimmt der Drucker, der zuerst frei ist.

Daten in $DRUCKWART_DATEN (Standard /data):
  config.json                 ntfy_url, ntfy_topic, Schwellen …, "drucker": [{id, name, ip, seriennummer, access_code,
                              bereich, …}] (Werte je Drucker überschreiben die allgemeinen)
  drucker/<id>/zustand.json   Phase, aktueller Job, Modus
  drucker/<id>/referenz.jpg   Kamerabild vom leeren Bett (Knopf auf der Seite)
  drucker/<id>/bilder/        jedes Prüfbild mit Ergebnis
  ereignisse/<Tag>/…          jedes Ereignis mit Bildern + meta.json (Trainingsdaten)
"""
import datetime
import importlib.util
import json
import os
import queue as warteschlange
import re
import shutil
import subprocess
import sys
import threading
import time
import traceback
import urllib.parse
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HIER = Path(__file__).resolve().parent
REPO = HIER.parent
DATEN = Path(os.environ.get('DRUCKWART_DATEN', '/data'))
DATEN.mkdir(parents=True, exist_ok=True)

sys.path.insert(0, str(REPO / 'bambu' / 'dauerdruck'))
import dauerdruck as dd  # noqa: E402
import zusammen as dd_zusammen  # noqa: E402
dd.HIER = str(DATEN)

_spec = importlib.util.spec_from_file_location('dq', REPO / 'druckqueue' / 'queue.py')
dq = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(dq)

KUEHLEN_MIN = dd.STANDARD['kuehlen_min']
VORLAUF_MIN = 6           # hochladen, Bett heizen, Leveln bis zur ersten Schicht (grob)
NACHLAUF_MIN = 4          # Prüfen + Rest Warten auf 28 °C; Kühlen + Schieben stecken schon in der Slicer-Zeit
                          # (02.12. Träger: geschätzt 118 min, echt 124 min)

sperre = threading.RLock()        # Log
git_sperre = threading.RLock()    # git pull/commit/push nur von einem Thread gleichzeitig
start_sperre = threading.Lock()   # Jobauswahl: zwei Drucker dürfen nicht denselben Job nehmen
log_zeilen = []
_ort = threading.local()          # welcher Drucker gerade „dran“ ist (je Ablauf-Thread bzw. Web-Anfrage)


def aktuell():
    return getattr(_ort, 'p', None) or PLAETZE[0]


def log(text):
    p = getattr(_ort, 'p', None)
    zeile = time.strftime('%d.%m. %H:%M:%S ') + ('[%s] ' % p.name if p and len(PLAETZE) > 1 else '') + text
    print(zeile, flush=True)
    with sperre:
        log_zeilen.append(zeile)
        del log_zeilen[:-200]


def config_roh():
    p = DATEN / 'config.json'
    return json.loads(p.read_text()) if p.exists() else {}


def drucker_eintraege():
    roh = config_roh()
    if roh.get('drucker'):
        return roh['drucker']
    # alte Form: ein Drucker direkt in config.json
    return [{'id': 'p1', 'name': 'P1S', **{k: roh.get(k) for k in ('ip', 'seriennummer', 'access_code', 'bereich')
                                         if roh.get(k)}}]


def lade_cfg(p=None):
    p = p or aktuell()
    cfg = dict(dd.STANDARD)
    cfg.update({'use_ams': False, 'ntfy_url': '', 'ntfy_topic': '',
                'nachschieben_auto': False,    # 02.12.: Platte rutscht oft mit, Nachschieben homt Z dann auf der verschobenen Platte
                'hoehe_unbekannt': 240,
                'warte_z': 200,
                'bett_leveln': False})          # Alex 04.12.: nicht vor jedem Druck abtasten, gespeicherte Messung nutzen               # Wartehöhe des Betts (Alex 04.12.: nicht ganz unten, dort hebt der Bieger die Platte)       # Abschieben auf Ansage: Freifahrt bei unbekannter Höhe (KONZEPT 13)
    roh = config_roh()
    cfg.update({k: v for k, v in roh.items() if k != 'drucker'})
    for e in drucker_eintraege():
        if e.get('id') == p.id:
            cfg.update(e)
    return cfg


# ---------------------------------------------------------------- Zustand je Drucker

STANDARD_ZUSTAND = {
    'modus': 'auto',              # auto | pause
    'phase': 'warte_freigabe',    # bereit | druckt | pruefe | belegt | fehler | raeumt | warte_freigabe
    'job': None,                  # Stem der Job-Datei in druckt/
    'hoehe': None,
    'gestartet': None,
    'lief': False,                # Drucker hat den Job angenommen (RUNNING gesehen)
    'meldung': 'Neu gestartet: Bitte bestätigen, dass das Bett frei ist.',
    'pruefung': None,             # letzter Anteil veränderter Pixel
    'fertig_100': None,           # Zeitpunkt, an dem 100 % erreicht wurden (Kühlen läuft)
    'unter_100': False,           # in diesem Druck schon < 100 % gesehen (alte 100 % vom Vorgänger zählen nicht)
    'kuehl': [],                  # Kühlverlauf ab 100 %: [Sekunden, Bett °C]
    'kuehl_text': '',             # Auswertung: hat M190 (Bett ≤ kuehl_temp) gewartet oder nur die feste Zeit?
    # Konzept KONZEPT_ZUSTAND.md (03.12.2026): Start nur bei Automatik an + Phase bereit + Drucker steht + auf_bett leer
    'auf_bett': [],               # KONZEPT 15: was auf dem Bett liegt [{id, art eigen|rest|fremd|unbekannt, name, job, hoehe,
                                  #   seit, versuche, grund, selbst, quelle}]; Start nur bei leerer Liste
    'bett_meldung': '',           # z. B. „Abschieben hat nicht gereicht …“
    'raeumen_zurueck': None,      # Phase nach „Abschieben“ (fehler, wenn ein gestoppter Job wartet)
    'fremd_ok': None,             # letzter fremder Job, nach dem das Bett schon frei war (nicht erneut melden)
    'startet': None,              # Job, der gerade hochgeladen wird (Phase noch bereit)
    'startet_titel': None,
    'material_hand': '',          # eingelegtes Filament, von Alex gesetzt (P1S ohne AMS meldet keins; 04.12.)
    'start_abbruch': False,       # Alex hat den Start während des Hochladens abgebrochen
    'abbruch_bis': None,          # bis dahin den Stop wiederholen (Stop vor Annahme des Startbefehls)
    'abgebrochen': False,         # Phase fehler kommt von „Druck abbrechen“ (Überschrift „Druck abgebrochen“)
}

STEHT = ('IDLE', 'FINISH', 'FAILED')
LAUFEND = ('RUNNING', 'PREPARE', 'PAUSE', 'SLICING')


class Platz:
    """Ein Drucker mit eigenem Zustand, eigener Verbindung, Referenzbild und Kamerabild-Puffer."""

    def __init__(self, eintrag):
        self.id = eintrag['id']
        self.name = eintrag.get('name') or self.id
        self.ordner = DATEN / 'drucker' / self.id
        self.ordner.mkdir(parents=True, exist_ok=True)
        self.zustand = dict(STANDARD_ZUSTAND)
        if (self.ordner / 'zustand.json').exists():
            roh = json.loads((self.ordner / 'zustand.json').read_text())
            self.zustand.update(roh)
            if 'auf_bett' not in roh:
                self.zustand['auf_bett'] = bett_migrieren(self.zustand)
        self.zustand.update(startet=None, startet_titel=None, start_abbruch=False)   # Hochladen überlebt keinen Neustart
        self.sperre = threading.RLock()
        self.bild = {'zeit': 0, 'daten': None}
        self.bild_sperre = threading.Lock()
        self.pruef_sperre = threading.Lock()   # nie zwei Prüffahrten gleichzeitig (Ablauf + Knopf)
        self.drucker = Drucker(self)
        self.aufnahme = Aufnahme(self)


def setze(**kw):
    p = aktuell()
    with p.sperre:
        p.zustand.update(kw)
        (p.ordner / 'zustand.json').write_text(json.dumps(p.zustand, ensure_ascii=False, indent=1))


def bett_eintrag(art, name, job=None, hoehe=None, grund='', selbst=False, quelle=None, versuche=0):
    """Ein Ding auf dem Bett (KONZEPT_ZUSTAND.md 15.1). art: eigen | rest | fremd | unbekannt."""
    return {'id': os.urandom(4).hex(), 'art': art, 'name': name, 'job': job, 'hoehe': hoehe, 'seit': time.time(),
            'versuche': versuche, 'grund': grund, 'selbst': selbst, 'quelle': quelle}


def auf_bett():
    return list(zustand.get('auf_bett') or [])


def bett_blockiert(liste):
    """Startsperre: alles außer „Bett ungeprüft“, das die Kamera vor dem Start selbst prüfen darf."""
    return any(not (e['art'] == 'unbekannt' and e.get('selbst')) for e in liste or [])


def bett_dazu(e):
    liste = auf_bett()
    if e['art'] == 'fremd' and any(x['art'] == 'fremd' and x.get('quelle') == e.get('quelle') for x in liste):
        return
    if e['art'] == 'unbekannt':
        liste = [x for x in liste if x['art'] != 'unbekannt']
    setze(auf_bett=liste + [e])


def bett_leeren():
    """Kamera sieht das Bett leer oder Alex meldet es frei: alle Einträge weg."""
    name = aktuell().drucker.status.get('subtask_name') or None
    setze(auf_bett=[], bett_meldung='', fremd_ok=name if name and not eigener_name(name) else zustand.get('fremd_ok'))


def bett_hoehe():
    """Freifahrhöhe beim Abschieben: nur eigene Teile mit bekannter Höhe → größte Höhe, sonst hoehe_unbekannt (15.3)."""
    liste = auf_bett()
    if liste and all(e['art'] == 'eigen' and e.get('hoehe') for e in liste):
        return max(e['hoehe'] for e in liste)
    return lade_cfg().get('hoehe_unbekannt', 240)


MATERIALIEN = ('PLA', 'PETG', 'TPU', 'ABS', 'ASA', 'PC', 'PA')


def job_material(meta):
    """Material eines Jobs (aus der Druckdatei, sonst aus den Einstellungen), groß geschrieben; '' = unbekannt."""
    m = meta.get('auto_material') or (meta.get('einstellungen') or {}).get('material') or ''
    return ' / '.join(dict.fromkeys(x.strip().upper() for x in re.split(r'[,/]', m) if x.strip()))


def eingelegt(p):
    """Filament im Drucker: was er meldet (AMS/externe Spule mit Typ), sonst Alex' Angabe auf der Karte."""
    return p.drucker.material() or (p.zustand.get('material_hand') or '').upper()


def material_passt(job_mat, mat):
    # ohne AMS: eine Spule, also muss der Job genau dieses eine Material brauchen (Fable-Test 04.12.)
    return not job_mat or not mat or set(job_mat.split(' / ')) == {mat}


def titel_von(stem):
    try:
        pf = job_pfad(stem)[1]
        return dq.parse(pf)[0].get('titel', stem) if pf else stem
    except Exception:
        return stem or ''


# HMS-Codes in Klartext (wiki.bambulab.com/en/hms/error-code)
HMS_TEXT = {0x03004000: 'Z-Referenzfahrt fehlgeschlagen (HMS 0300-4000): meist hängt ein harter Filamentfaden an der '
                        'Düsenspitze (Bett stoppt vor der Düse), Faden abnehmen und nochmal drucken'}


def fehler_text(code):
    if code in (None, ''):
        return 'ohne Fehlercode'
    try:
        c = int(code)
    except (TypeError, ValueError):
        return 'Fehler %s' % code
    if c <= 0:
        return 'ohne Fehlercode' if not c else 'Fehler %s' % c
    return HMS_TEXT.get(c) or 'Fehler %s (HMS %04X-%04X)' % (c, c >> 16, c & 0xFFFF)


def rest_aufs_bett(versuche=0):
    """Gestoppter Job: sein Rest ist ein eigener Bett-Eintrag (15.2), wenn mindestens Schicht 1 lag."""
    stem = zustand.get('job')
    if stem and (zustand.get('stopp_schicht') or 0) >= 1:
        bett_dazu(bett_eintrag('rest', 'Rest von %s' % titel_von(stem), job=stem, hoehe=zustand.get('hoehe_rest'),
                               versuche=versuche))


def teil_blieb_liegen(versuche=1):
    """Druck fertig, Teil liegt noch: Job ist erledigt, das Teil wird Eintrag „eigen“ (15.2)."""
    stem, h = zustand.get('job'), zustand.get('hoehe')
    t = titel_von(stem)
    job_abschliessen('gedruckt %s, Teil blieb liegen' % time.strftime('%d.%m. %H:%M'))
    if stem:
        bett_dazu(bett_eintrag('eigen', t, job=stem, hoehe=h, versuche=versuche))


def ergebnis_ergaenzen(stem, zusatz):
    pull(True)
    with git_sperre:
        s, p = job_pfad(stem, ['erledigt'])
        if p:
            dq.set_field(p, 'ergebnis', str(dq.parse(p)[0].get('ergebnis', '')) + zusatz)
            commit('ergebnis %s' % stem)


def bett_migrieren(z):
    """Einmalig aus dem alten Zustand (bett_ok, fremd, Phase) bauen (15.7). Phase belegt erledigt schritt()."""
    aus = []
    if z.get('phase') == 'fehler' and z.get('job'):
        aus.append(bett_eintrag('rest', 'Rest von %s' % titel_von(z['job']), job=z['job'], hoehe=z['hoehe_rest']))
    if z.get('fremd'):
        aus.append(bett_eintrag('fremd', 'Fremdes Teil: %s' % z['fremd'], quelle=z['fremd']))
    if z.get('phase') == 'bereit' and not z.get('bett_ok') and not aus:
        aus.append(bett_eintrag('unbekannt', 'Bett ungeprüft', grund='Druckwart neu', selbst=True))
    return aus


def eigener_name(name):
    return (name or '').startswith('dw-')


def auftrag_art(name):
    """Lesbarer Name eines Auftrags am Drucker (für die Seite)."""
    n = name or ''
    if n.startswith('dw-abschieben'):
        return 'Abschieben (Druckwart)'
    if n.startswith('dw-nachschieben'):
        return 'Nachschieben (Druckwart)'
    if n.startswith('dw-'):
        return 'Auftrag vom Druckwart'
    return 'Druck von Hand (Bambu Studio)'


class _ZustandVertreter:
    """`zustand[...]` meint immer den Drucker, der gerade dran ist."""

    def __getitem__(self, k):
        return aktuell().zustand[k]

    def get(self, k, d=None):
        return aktuell().zustand.get(k, d)

    def keys(self):
        return aktuell().zustand.keys()


class _DruckerVertreter:
    def __getattr__(self, k):
        return getattr(aktuell().drucker, k)


zustand = _ZustandVertreter()
drucker = _DruckerVertreter()


# ---------------------------------------------------------------- Push aufs Handy

def _tls_kontext():
    """python.org-Python auf dem Mac kennt die System-Zertifikate nicht: certifi nehmen, wenn vorhanden."""
    import ssl
    try:
        import certifi
        return ssl.create_default_context(cafile=certifi.where())
    except ImportError:
        return ssl.create_default_context()


def push(titel, text, bild=None, prio='high'):
    cfg = lade_cfg()
    if not (cfg['ntfy_url'] and cfg['ntfy_topic']):
        return
    if len(PLAETZE) > 1:
        titel = titel.replace('Druckwart', 'Druckwart %s' % aktuell().name, 1)
    q = urllib.parse.urlencode({'title': titel, 'message': text, 'priority': prio, 'tags': 'printer'})
    url = '%s/%s?%s' % (cfg['ntfy_url'].rstrip('/'), cfg['ntfy_topic'], q)
    kopf = {'Filename': 'bett.jpg'} if bild else {}
    try:
        urllib.request.urlopen(urllib.request.Request(url, data=bild or b'', headers=kopf, method='PUT'), timeout=20,
                               context=_tls_kontext())
    except Exception as e:
        log('Push fehlgeschlagen: %s' % e)


# ---------------------------------------------------------------- Drucker

class Drucker(threading.Thread):
    """Hält die MQTT-Verbindung. Nur dieser Thread liest/schreibt den Socket; Befehle kommen über self.auftraege."""

    def __init__(self, platz):
        super().__init__(daemon=True)
        self.platz = platz
        self.status = {}
        self.verbunden = False
        self.fehler = ''
        self.seit = 0
        self.auftraege = warteschlange.Queue()

    def run(self):
        _ort.p = self.platz
        while True:
            cfg = lade_cfg(self.platz)
            if not all(cfg.get(k) for k in ('ip', 'seriennummer', 'access_code')):
                self.fehler = 'config.json unvollständig (ip, seriennummer, access_code)'
                time.sleep(10)
                continue
            try:
                m = dd.Mqtt(cfg)
                self.verbunden, self.fehler, self.seit = True, '', time.time()
                log('Drucker verbunden')
                while True:
                    while not self.auftraege.empty():
                        m.senden(self.auftraege.get())
                    m.warten(1)
                    with self.platz.sperre:
                        self.status = dict(m.status)
            except BaseException as e:  # SystemExit aus dd.Mqtt eingeschlossen
                if self.verbunden:
                    log('Drucker getrennt: %s' % e)
                self.verbunden, self.fehler = False, str(e) or e.__class__.__name__
                time.sleep(15)

    def zustand(self):
        return self.status.get('gcode_state', '?') if self.verbunden else 'OFFLINE'

    def material(self):
        t = (self.status.get('vt_tray') or {}).get('tray_type') or ''
        return t.upper()

    def gcode(self, zeilen):
        self.auftraege.put({'print': {'sequence_id': '0', 'command': 'gcode_line', 'param': zeilen.strip() + '\n'}})

    def stop(self):
        self.auftraege.put({'print': {'sequence_id': '0', 'command': 'stop', 'param': ''}})

    def licht(self, an=True):
        self.auftraege.put({'system': {'sequence_id': '0', 'command': 'ledctrl', 'led_node': 'chamber_light',
                                       'led_mode': 'on' if an else 'off', 'led_on_time': 500, 'led_off_time': 500,
                                       'loop_times': 0, 'interval_time': 0}})

    def starten(self, name, use_ams, leveln=True, platte='Metadata/plate_1.gcode'):
        # platte: G-Code-Pfad in der .gcode.3mf; aus Mehrplatten-Projekten geslicte Dateien heißen plate_<n>.gcode
        self.auftraege.put({'print': {'sequence_id': '0', 'command': 'project_file', 'param': platte,
                                      'url': 'file:///sdcard/' + name, 'subtask_name': name.replace('.gcode.3mf', ''),
                                      'bed_type': 'auto', 'timelapse': False, 'bed_leveling': leveln, 'flow_cali': False,
                                      'vibration_cali': False, 'layer_inspect': False, 'use_ams': bool(use_ams),
                                      'ams_mapping': '', 'profile_id': '0', 'project_id': '0', 'subtask_id': '0',
                                      'task_id': '0'}})


class Aufnahme:
    """Video jedes Schiebevorgangs (Alex 03.12.2026: „Videos von jedem Schiebevorgang, will ich mir angucken“).
    Liest während des Schiebens den Kamerastream (Port 6000) mit, legt die Bilder mit Zeitstempel ab und macht am Ende
    mit ffmpeg eine MP4 in data/videos/<drucker>/. Solange sie läuft, liefert kamerabild() ihre Bilder (eine Verbindung)."""
    MAX_S = 3 * 3600
    BEHALTEN = 80

    def __init__(self, platz):
        self.platz, self.art, self.info, self.faden = platz, None, {}, None
        self.halt = threading.Event()

    @property
    def laeuft(self):
        return bool(self.faden and self.faden.is_alive())

    def start(self, art, **info):
        if self.laeuft:
            return
        self.art, self.info = art, dict(info, start=time.time())
        self.halt.clear()
        self.faden = threading.Thread(target=self._lauf, daemon=True)
        self.faden.start()
        log('Video: Aufnahme %s gestartet' % art)

    def stop(self):
        if self.laeuft:
            self.halt.set()

    def _lauf(self):
        import socket
        import struct
        import tempfile
        _ort.p = self.platz
        tmp = Path(tempfile.mkdtemp(prefix='dw-video-'))
        bilder = []
        try:
            ende = time.time() + self.MAX_S
            self.platz.drucker.licht(True)
            while not self.halt.is_set() and time.time() < ende:
                cfg = lade_cfg(self.platz)
                try:
                    roh = socket.create_connection((cfg['ip'], 6000), timeout=20)
                    so = dd.tls().wrap_socket(roh)
                    so.sendall(struct.pack('<IIII', 0x40, 0x3000, 0, 0)
                               + b'bblp'.ljust(32, b'\0') + cfg['access_code'].encode().ljust(32, b'\0'))
                    while not self.halt.is_set() and time.time() < ende:
                        n = struct.unpack('<I', dd._exakt(so, 16)[:4])[0]
                        daten = dd._exakt(so, n)
                        if daten[:2] != b'\xff\xd8' or daten[-2:] != b'\xff\xd9':
                            continue
                        t = time.time()
                        p = tmp / ('b%06d.jpg' % len(bilder))
                        p.write_bytes(daten)
                        bilder.append((p.name, t))
                        self.platz.bild.update(daten=daten, zeit=t)
                    so.close()
                except Exception as e:
                    if not self.halt.is_set():
                        log('Video: Kamera unterbrochen (%s), verbinde neu' % e)
                        self.halt.wait(3)
            self._speichern(tmp, bilder)
        except Exception as e:
            log('Video %s nicht gespeichert: %s' % (self.art, e))
        finally:
            shutil.rmtree(tmp, ignore_errors=True)

    def _speichern(self, tmp, bilder):
        if len(bilder) < 2:
            log('Video %s: keine Bilder bekommen' % self.art)
            return
        ziel = DATEN / 'videos' / self.platz.id
        ziel.mkdir(parents=True, exist_ok=True)
        name = time.strftime('%Y-%m-%d_%H%M%S', time.localtime(bilder[0][1])) + '_' + self.art
        with open(tmp / 'liste.txt', 'w') as f:
            for (b, t), (_, t2) in zip(bilder, bilder[1:] + [(None, bilder[-1][1] + 1)]):
                f.write("file '%s'\nduration %.3f\n" % (b, max(0.04, t2 - t)))
            f.write("file '%s'\n" % bilder[-1][0])
        r = subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-f', 'concat', '-safe', '0',
                            '-i', str(tmp / 'liste.txt'), '-vf', 'scale=1280:-2,format=yuv420p', '-r', '10',
                            '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '28', '-movflags', '+faststart',
                            str(ziel / (name + '.mp4'))], capture_output=True, text=True, timeout=1800)
        if r.returncode:
            raise RuntimeError('ffmpeg: ' + r.stderr[-300:])
        dauer = bilder[-1][1] - bilder[0][1]
        meta = dict(self.info, art=self.art, datei=name + '.mp4', bilder=len(bilder), dauer_s=round(dauer),
                    fps=round(len(bilder) / max(dauer, 1), 2), ende=bilder[-1][1])
        (ziel / (name + '.json')).write_text(json.dumps(meta, ensure_ascii=False, indent=1))
        log('Video: %s.mp4 (%d Bilder, %d s)' % (name, len(bilder), dauer))
        alle = sorted(ziel.glob('*.mp4'))
        for alt in alle[:-self.BEHALTEN]:
            alt.unlink(missing_ok=True)
            alt.with_suffix('.json').unlink(missing_ok=True)


VIDEO_ART = {'abraeumen': 'Abschieben (Druckwart)', 'nachschieben': 'Nachschieben', 'druck': 'Abschieben (Druckdatei)'}


def videos(platz_id):
    o = DATEN / 'videos' / platz_id
    aus = []
    for j in sorted(o.glob('*.json'), reverse=True)[:40] if o.exists() else []:
        try:
            m = json.loads(j.read_text())
        except Exception:
            continue
        if (o / m.get('datei', '')).exists():
            m['titel'] = VIDEO_ART.get(m.get('art'), m.get('art'))
            m['job_titel'] = titel_von(m['job']) if m.get('job') else ''
            aus.append(m)
    return aus


def kamerabild(max_alter=10):
    p = aktuell()
    if p.aufnahme.laeuft and p.bild['daten'] and time.time() - p.bild['zeit'] < 5:
        return p.bild['daten']        # während der Aufnahme keine zweite Kameraverbindung
    with p.bild_sperre:
        if time.time() - p.bild['zeit'] > max_alter or not p.bild['daten']:
            p.bild['daten'] = dd.kamerabild(lade_cfg(p))
            p.bild['zeit'] = time.time()
        return p.bild['daten']


def referenz_pfad(z=None):
    """Referenzbild für Bett auf Fotohöhe z (referenz_z<z>.jpg); ohne z oder wenn es fehlt: referenz.jpg (= foto_z, 120)."""
    o = aktuell().ordner
    if z is not None and (o / ('referenz_z%d.jpg' % z)).exists():
        return o / ('referenz_z%d.jpg' % z)
    return o / 'referenz.jpg'


def teil_hoehe():
    """Höhe dessen, was auf dem Bett liegen kann (Fotohöhe). Liegt etwas außer eigenen Teilen: unbekannt (15.3)."""
    liste = auf_bett()
    if liste:
        if any(e['art'] != 'eigen' or not e.get('hoehe') for e in liste):
            return None
        return max(e['hoehe'] for e in liste)
    return zustand.get('hoehe')


def foto_stufe(cfg):
    """Bett so weit hoch wie sicher (Bett oben = ganze Platte im Bild): kleinste Stufe >= Teilhöhe + 10 mm,
    für die es ein Referenzbild gibt. Teilhöhe unbekannt → höchste Stufe (Bett am weitesten unten)."""
    hoehe = teil_hoehe()
    o = aktuell().ordner
    da = [int(z) for z in sorted(cfg.get('foto_stufen') or []) if (o / ('referenz_z%d.jpg' % z)).exists()
          or (int(z) == int(cfg['foto_z']) and (o / 'referenz.jpg').exists())] or [int(cfg['foto_z'])]
    if hoehe is None:
        return max(da)
    passend = [z for z in da if z >= hoehe + 10]
    return min(passend) if passend else max(da)


# ---------------------------------------------------------------- Queue (git)

def git(*args, check=True):
    return subprocess.run(['git', '-C', str(REPO)] + list(args), capture_output=True, text=True, check=check)


_letzter_pull = [0]


def pull(erzwingen=False):
    with git_sperre:
        if not erzwingen and time.time() - _letzter_pull[0] < 60:
            return
        _letzter_pull[0] = time.time()
        r = git('pull', '-q', '--rebase', '--autostash', check=False)
        if r.returncode:
            log('git pull: %s' % (r.stderr.strip()[-300:]))


def commit(msg, pfad='druckqueue'):
    """Änderungen (Queue bzw. Stücklisten) committen und pushen; bei Konflikt einmal neu holen und wiederholen."""
    with git_sperre:
        git('add', '-A', '--', pfad, check=False)
        if git('commit', '-q', '-m', 'Druckwart: ' + msg, '--', pfad, check=False).returncode:
            return
        for _ in range(3):
            if git('push', '-q', check=False).returncode == 0:
                return
            git('pull', '-q', '--rebase', check=False)
        log('git push fehlgeschlagen: ' + msg)


def job_pfad(stem, statuses=dq.STATUS):
    for s in statuses:
        p = dq.Q / s / (stem + '.md')
        if p.exists():
            return s, p
    return None, None


# ---------------------------------------------------------------- Produkte (Stücklisten, CAD/produkte/*.json)

PRODUKTE = REPO / 'produkte'
STUFEN = ['fehlt', 'queue', 'druckt', 'gedruckt', 'eingebaut']           # angezeigter Status, aufsteigend
JOB_STUFE = {'offen': 'queue', 'druckt': 'druckt', 'erledigt': 'gedruckt'}


def fertig_uhrzeit(meta):
    """HH:MM, wann ein erledigter Job fertig war: Feld fertig_um, sonst aus dem Ergebnistext („gedruckt 02.12. 21:53, …“)."""
    um = str(meta.get('fertig_um') or '').strip().strip('"')
    if not um:
        m = re.search(r'gedruckt \d\d\.\d\d\. (\d\d:\d\d)', str(meta.get('ergebnis') or ''))
        um = m.group(1) if m else ''
    return um


def job_schluessel(stem):
    """Job ohne Prio-Ziffer: 2-2026-11-30-x -> 2026-11-30-x (Prio-Änderung benennt die Datei um)."""
    return stem[2:] if len(stem) > 2 and stem[1] == '-' and stem[0].isdigit() else stem


def produkte_laden():
    aus = []
    for f in sorted(PRODUKTE.glob('*.json')):
        try:
            d = json.loads(f.read_text())
            d['_datei'] = f.name
            aus.append(d)
        except Exception as e:
            log('Stückliste %s unlesbar: %s' % (f.name, e))
    return aus


def produkte_status():
    """Stücklisten mit angezeigtem Status je Teil (höherer aus Hand-Status und Queue-Jobs) und Fortschritt je Komponente.
    Dazu: Job-Schlüssel -> [„Produkt › Komponente › Teil“] für die Warteschlange."""
    jobs = {}                                   # Schlüssel -> (Ordner, Stem)
    for st in dq.STATUS:
        for pf in dq.jobs(st):
            jobs.setdefault(job_schluessel(pf.stem), (st, pf.stem))
    zugehoerig = {}
    produkte = []
    fertig_zeit = {}                            # Stem -> 'JJJJ-MM-TT HH:MM' (wann der erledigte Job fertig war)

    def job_fertig(stem):
        if stem not in fertig_zeit:
            try:
                m = dq.parse(dq.Q / 'erledigt' / (stem + '.md'))[0]
                fertig_zeit[stem] = ('%s %s' % (m.get('gedruckt_am', ''), fertig_uhrzeit(m) or '00:00')).strip()
            except Exception:
                fertig_zeit[stem] = ''
        return fertig_zeit[stem]

    for pr in produkte_laden():
        p_aus = {'id': pr.get('id'), 'name': pr.get('name'), 'notiz': pr.get('notiz', ''), 'komponenten': []}
        for ko in pr.get('komponenten', []):
            k_aus = {'id': ko.get('id'), 'name': ko.get('name'), 'notiz': ko.get('notiz', ''), 'teile': []}
            for t in ko.get('teile', []):
                hand = t.get('status') or '?'
                hand_am = str(t.get('status_am') or '')    # per Klick gesetzt: gilt gegen alle Jobs, die davor fertig waren
                stufe = STUFEN.index(hand) if hand in STUFEN else -1
                bild, jliste = None, []
                for key in t.get('jobs', []):
                    st, stem = jobs.get(key, (None, None))
                    if not stem:
                        jliste.append({'job': key, 'ordner': 'fehlt'})
                        continue
                    jliste.append({'job': stem, 'ordner': st})
                    zugehoerig.setdefault(key, []).append('%s › %s › %s' % (pr.get('name'), ko.get('name'), t.get('name')))
                    if st in JOB_STUFE:
                        if not (st == 'erledigt' and hand_am and hand in STUFEN and job_fertig(stem) <= hand_am):
                            stufe = max(stufe, STUFEN.index(JOB_STUFE[st]))
                        bild = stem if (bild is None or st != 'offen') else bild
                    elif bild is None:
                        bild = stem             # verworfener Job: wenigstens das Bild
                datei = t.get('druckdatei') if t.get('druckdatei') and (REPO / t['druckdatei']).exists() else None
                if not datei:
                    for key in reversed(t.get('jobs', [])):
                        st, stem = jobs.get(key, (None, None))
                        rel = dq.parse(dq.Q / st / (stem + '.md'))[0].get('datei', '') if stem else ''
                        if rel.endswith('.3mf') and (REPO / rel).exists():
                            datei = rel
                            break
                status = 'entfällt' if hand == 'entfällt' else ('kauf' if t.get('kauf') else
                                                               (STUFEN[stufe] if stufe >= 0 else '?'))
                pinfo = platte_info(datei) if datei else None
                k_aus['teile'].append({'id': t.get('id'), 'name': t.get('name'), 'anzahl': t.get('anzahl'),
                                       'material_hand': (t.get('material') or '').upper(),
                                       'material': job_material({'auto_material': (pinfo or {}).get('material', '')})
                                       or (t.get('material') or '').upper(),
                                       'version': t.get('version', ''), 'notiz': t.get('notiz', ''), 'hand': hand,
                                       'status': status, 'jobs': jliste, 'bild': bild, 'druckdatei': datei,
                                       'platte': pinfo})
            zaehl = [t for t in k_aus['teile'] if t['status'] not in ('entfällt', 'kauf')]
            k_aus['n'] = len(zaehl)
            k_aus['gedruckt'] = sum(t['status'] in ('gedruckt', 'eingebaut') for t in zaehl)
            k_aus['eingebaut'] = sum(t['status'] == 'eingebaut' for t in zaehl)
            k_aus['fehlt'] = sum(t['status'] == 'fehlt' for t in zaehl)
            k_aus['unklar'] = sum(t['status'] == '?' for t in zaehl)
            k_aus['aktiv'] = sum(t['status'] in ('queue', 'druckt') for t in zaehl)
            k_aus['offen'] = k_aus['fehlt'] + k_aus['unklar']
            p_aus['komponenten'].append(k_aus)
        platte = {}                     # gleiche Druckdatei = eine Platte: Vorschau und „Drucken“ gelten für alle
        for ko in p_aus['komponenten']:
            for t in ko['teile']:
                if t['druckdatei']:
                    platte.setdefault(t['druckdatei'], []).append(t['name'])
        for ko in p_aus['komponenten']:
            for t in ko['teile']:
                t['platte_mit'] = [n for n in platte.get(t['druckdatei'], []) if n != t['name']]
        for k in ('n', 'gedruckt', 'eingebaut', 'offen', 'fehlt', 'unklar', 'aktiv'):
            p_aus[k] = sum(ko[k] for ko in p_aus['komponenten'])
        p_aus['summe'] = produkt_summe(pr, p_aus)
        produkte.append(p_aus)
    return produkte, zugehoerig


def produkt_summe(pr, p_aus):
    """Gesamte Druckzeit und Masse eines Produkts: jede Druckplatte einmal (oder `platte_mal` mal), ohne Kauf-
    und entfallene Teile. Platten ohne Zeit (noch nicht geslict) und Teile ohne Druckdatei werden gezählt."""
    mal = pr.get('platte_mal') or {}
    platten, ohne_datei = {}, 0
    for ko in p_aus['komponenten']:
        for t in ko['teile']:
            if t['status'] in ('entfällt', 'kauf'):
                continue
            if t['druckdatei']:
                platten[t['druckdatei']] = t['platte']
            else:
                ohne_datei += 1
    dauer = gramm = 0
    unbekannt, material = 0, set()
    for rel, info in platten.items():
        if not info or not info.get('dauer_min'):
            unbekannt += 1
            continue
        n = int(mal.get(rel, 1))
        dauer += info['dauer_min'] * n
        gramm += (info.get('gramm') or 0) * n
        if info.get('material'):
            material.add(info['material'])
    return {'dauer_min': dauer, 'gramm': gramm, 'material': ' / '.join(sorted(material)),
            'unbekannt': unbekannt, 'ohne_datei': ohne_datei}


def slice_support(pfad):
    import zipfile
    try:
        si = zipfile.ZipFile(pfad).read('Metadata/slice_info.config').decode(errors='ignore')
    except Exception:
        return None
    return 'key="support_used" value="true"' in si


def dauer_datei(meta):
    """Geslicte Druckdatei mit Abschiebeblock eines Jobs (auch wenn auto „nein – Support“ sagt)."""
    import re
    if (meta.get('auto') or '').endswith('.gcode.3mf') and (REPO / meta['auto']).exists():
        return REPO / meta['auto']
    d = REPO / (meta.get('datei') or 'x')
    k = d.parent / (re.sub(r'(\.gcode)?\.3mf$', '', d.name) + '.dauer.gcode.3mf')
    return k if k.exists() else (d if d.name.endswith('.gcode.3mf') and d.exists() else None)


def job_info(stem):
    """Alles für den Vorschau-Dialog: Titel, Teile, Dauer, Material, Support, ob startbar."""
    st, p = job_pfad(stem)
    if not p:
        return {'fehler': 'Job nicht gefunden'}
    meta, body = dq.parse(p)
    dd_datei = dauer_datei(meta)
    info = dd.druckinfo(str(dd_datei)) if dd_datei else {}
    auto = meta.get('auto') or ''
    sperre_support = auto.startswith('nein') and 'Slice baut Support' in auto
    return {'job': stem, 'ordner': st, 'titel': meta.get('titel', stem), 'notiz': body.strip()[:300],
            'gehoert': produkte_status()[1].get(job_schluessel(stem), []),
            'dauer_min': round(info.get('sekunden', 0) / 60), 'gramm': round(info.get('gramm', 0)),
            'material': job_material(meta) or job_material({'auto_material': info.get('material', '')}),
            'material_umstellbar': (meta.get('datei') or '').endswith('.3mf') and not (meta.get('datei') or '').endswith('.gcode.3mf'),
            'support': slice_support(dd_datei) if dd_datei else None,
            'halten': bool(meta.get('halten')), 'wunsch': meta.get('drucker_wunsch', '') or '',
            'startbar': bool(dd_datei) and (not auto.startswith('nein') or sperre_support),
            'geaendert': bool(dd_datei) and (REPO / meta.get('datei', 'x')).exists()
                         and (REPO / meta['datei']).stat().st_mtime > dd_datei.stat().st_mtime + 1,
            'datei': meta.get('datei', ''), 'vorlage': meta.get('vorlage', ''),
            'aus': [{'job': x, 'titel': kurztitel(dq.parse(job_pfad(x)[1])[0].get('titel', x)) if job_pfad(x)[1] else x}
                    for x in [x.strip() for x in (meta.get('aus') or '').split(',') if x.strip()]],
            'grund': auto[4:].strip(' –-') if auto.startswith('nein') and not sperre_support else ''}


def teil_vorbereiten(produkt, teil):
    """Knopf „Drucken“: Job für die Druckplatte des Teils anlegen (slicen + Abschiebeblock), aber HALTEN, bis Alex in
    der Vorschau „Ja, drucken“ drückt. Alle Teile derselben Platte werden mit verknüpft."""
    import argparse
    pull(True)
    alle, _ = produkte_status()
    pr = next((x for x in alle if x['id'] == produkt), None)
    if not pr:
        return {'fehler': 'Produkt nicht gefunden'}
    teile = [t for k in pr['komponenten'] for t in k['teile']]
    t = next((x for x in teile if x['id'] == teil), None)
    if not t or not t['druckdatei']:
        return {'fehler': 'Für dieses Teil gibt es keine Druckdatei'}
    mit = [x for x in teile if x['druckdatei'] == t['druckdatei']]
    datei_mat = job_material({'auto_material': (t.get('platte') or {}).get('material', '')})
    if t.get('material_hand') and datei_mat and not material_passt(datei_mat, t['material_hand']):
        return {'fehler': 'Stückliste will %s, die Druckdatei ist für %s eingestellt. Datei in Bambu Studio auf %s umstellen '
                          '(Cmd+S) oder das Material in der Stückliste ändern.' % (t['material_hand'], datei_mat, t['material_hand'])}
    titel = ', '.join(x['name'] for x in mit)
    titel = titel if len(titel) <= 90 else t['name'] + ' + %d weitere Teile der Platte' % (len(mit) - 1)
    kurz = '%s-%s' % (teil, time.strftime('%H%M'))
    name = '1-%s-%s' % (datetime.date.today().isoformat(), dq.slug(kurz))
    ns = argparse.Namespace(datei=str(REPO / t['druckdatei']), titel=titel, projekt=produkt, prio=1, kurzname=kurz,
                            quelle=None, drucker=None, notiz='Über den Knopf „Drucken“ im Druckwart angelegt.', datum=None,
                            abschieben=True, teil=['%s/%s' % (produkt, x['id']) for x in mit], push=True,
                            **dict({k: None for k in dq.EINST}, material=t.get('material_hand') or None))
    log('Drucken vorbereiten: %s (%s)' % (titel, t['druckdatei']))
    with start_sperre, git_sperre:          # kein Drucker darf den Job greifen, bevor er gehalten ist
        try:
            dq.cmd_neu(ns)
        except SystemExit as e:
            return {'fehler': 'Vorbereiten fehlgeschlagen: %s' % e}
        jp = dq.Q / 'offen' / (name + '.md')
        if not jp.exists():
            return {'fehler': 'Job wurde nicht angelegt'}
        dq.set_field(jp, 'halten', 'ja – wartet auf Bestätigung in der Vorschau')
        dq.set_field(jp, 'vorlage', t['druckdatei'])
        commit('Vorschau %s (gehalten)' % name)
    return job_info(name)


def zusammen_vorbereiten(auswahl):
    """Knopf „Zusammen drucken“: die Druckplatten der ausgewählten Teile (['produkt/teil', …]) zu EINER Platte legen
    (bambu/dauerdruck/zusammen.py), Job anlegen + halten wie bei „Drucken“. Ganze Platten werden gedruckt, also
    werden alle Teile dieser Platten verknüpft."""
    import argparse
    pull(True)
    alle, _ = produkte_status()
    teile = {}            # 'produkt/teil' -> (produkt, teil-dict)
    for pr in alle:
        for k in pr['komponenten']:
            for t in k['teile']:
                teile['%s/%s' % (pr['id'], t['id'])] = (pr['id'], t)
    platten = []
    for key in auswahl or []:
        if key not in teile:
            return {'fehler': 'Teil nicht gefunden: %s' % key}
        pid, t = teile[key]
        if not t['druckdatei']:
            return {'fehler': '%s hat keine Druckdatei' % t['name']}
        if t['druckdatei'] not in platten:
            platten.append(t['druckdatei'])
    if not platten:
        return {'fehler': 'Nichts ausgewählt'}
    if len(platten) == 1:
        pid, t = teile[auswahl[0]]
        return teil_vorbereiten(pid, t['id'])
    mit = [(pid, t) for key, (pid, t) in teile.items() if t['druckdatei'] in platten]
    gewaehlt = [teile[k][1]['name'] for k in auswahl]
    titel = 'Zusammen: ' + ', '.join(gewaehlt)
    if len(titel) > 90:
        titel = 'Zusammen: %s + %d weitere' % (gewaehlt[0], len(gewaehlt) - 1)
    kurz = 'zusammen-%d-platten-%s' % (len(platten), time.strftime('%H%M'))
    name = '1-%s-%s' % (datetime.date.today().isoformat(), dq.slug(kurz))
    ordner = DATEN / 'zusammen'
    ordner.mkdir(parents=True, exist_ok=True)
    ziel = ordner / (dq.slug(kurz) + '.3mf')
    try:
        meldungen = dd_zusammen.zusammenfuehren(str(ziel), [str(REPO / x) for x in platten])
    except SystemExit as e:
        return {'fehler': str(e)}
    projekte = sorted({pid for pid, _ in mit})
    notiz = ('Über „Zusammen drucken“ im Druckwart angelegt. Platten: %s.\n\n%s'
             % (', '.join(Path(x).name for x in platten), '\n'.join('- ' + m for m in meldungen)))
    ns = argparse.Namespace(datei=str(ziel), titel=titel, projekt=projekte[0] if len(projekte) == 1 else 'mehrere',
                            prio=1, kurzname=kurz, quelle='zusammengelegt aus ' + ', '.join(platten), drucker=None,
                            notiz=notiz, datum=None, abschieben=True,
                            teil=['%s/%s' % (pid, t['id']) for pid, t in mit], push=True, **{k: None for k in dq.EINST})
    log('Zusammen drucken vorbereiten: %s (%s)' % (titel, ', '.join(platten)))
    with start_sperre, git_sperre:
        try:
            dq.cmd_neu(ns)
        except SystemExit as e:
            return {'fehler': 'Vorbereiten fehlgeschlagen: %s' % e}
        jp = dq.Q / 'offen' / (name + '.md')
        if not jp.exists():
            return {'fehler': 'Job wurde nicht angelegt'}
        dq.set_field(jp, 'halten', 'ja – wartet auf Bestätigung in der Vorschau')
        commit('Vorschau %s (gehalten)' % name)
    info = job_info(name)
    info['meldungen'] = meldungen
    return info


# ---------------------------------------------------------------- Jobs in der Warteschlange zusammenlegen (KONZEPT 16)

_zus_cache = {}
_zus_sperre = threading.Lock()


def zus_quelle(meta):
    """Ein-Platten-Projekt-3MF eines offenen Jobs zum Zusammenlegen (16.1) + Infos. Gibt (pfad|None, info) zurück;
    info = {ok, grund, material, bett, duese}. Herausgelöste Platten liegen in data/zusammen/quellen/ (Cache)."""
    rel = meta.get('projekt_3mf') or meta.get('datei') or ''
    datei = REPO / rel
    if not rel or not datei.exists():
        return None, {'ok': False, 'grund': 'Druckdatei fehlt', 'material': '', 'bett': '', 'duese': ''}
    if not rel.endswith('.3mf'):
        return None, {'ok': False, 'grund': 'nur fertiger Druckcode, kein Projekt', 'material': '', 'bett': '', 'duese': ''}
    platte = meta.get('platte') or None
    schluessel = (str(datei), datei.stat().st_mtime, platte)
    with _zus_sperre:        # jobliste() läuft parallel in Status-Requests und beiden Drucker-Threads
        if schluessel in _zus_cache:
            return _zus_cache[schluessel]
        import hashlib
        import zipfile
        try:
            namen = zipfile.ZipFile(datei).namelist()
            if 'Metadata/model_settings.config' not in namen:
                raise SystemExit('nur fertiger Druckcode, kein Projekt')
            ms = zipfile.ZipFile(datei).read('Metadata/model_settings.config').decode()
            n_platten = ms.count('<plate>')
            gcode = any(re.fullmatch(r'Metadata/plate_\d+\.gcode', n) for n in namen)
            # immer herauslösen (auch Ein-Platten-Projekte): prüft dabei auch „mehrere Filamente“ (16.1)
            ordner = DATEN / 'zusammen' / 'quellen'
            ordner.mkdir(parents=True, exist_ok=True)
            quelle = ordner / (hashlib.md5(repr(schluessel).encode()).hexdigest()[:12] + '.3mf')
            if not quelle.exists():
                tmp = quelle.with_suffix('.tmp.3mf')
                dd_zusammen.herausloesen(str(datei), str(tmp), int(platte) if platte else (1 if n_platten == 1 and not gcode else None))
                os.replace(tmp, quelle)
            info = dd_zusammen.pruefen(str(quelle))
            info['ok'] = not info['grund']
            erg = (quelle, info)
        except SystemExit as e:
            grund = str(e).replace(str(datei) + ': ', '').replace(str(datei), 'Datei')
            erg = (None, {'ok': False, 'grund': grund, 'material': '', 'bett': '', 'duese': ''})
        except Exception as e:       # nicht cachen: beim nächsten Aufruf nochmal versuchen
            return None, {'ok': False, 'grund': 'Datei nicht lesbar (%s)' % e.__class__.__name__,
                          'material': '', 'bett': '', 'duese': ''}
        _zus_cache[schluessel] = erg
        return erg


def startet_gerade(stem):
    """Lädt ein Drucker diesen Job gerade hoch? Dann nicht trennen/verwerfen (sonst Doppeldruck)."""
    return any(pl.zustand.get('startet') == stem for pl in PLAETZE)


def kurztitel(t):
    return re.split(r' \(|,', t or '', maxsplit=1)[0].strip() or t


def teile_von(stem):
    """'produkt/teil' aller Stücklisten-Teile, die mit diesem Job verknüpft sind."""
    key, aus = job_schluessel(stem), []
    for f in sorted(PRODUKTE.glob('*.json')):
        try:
            d = json.loads(f.read_text())
        except Exception:
            continue
        for k in d.get('komponenten', []):
            for t in k.get('teile', []):
                if key in t.get('jobs', []) and '%s/%s' % (f.stem, t.get('id')) not in aus:
                    aus.append('%s/%s' % (f.stem, t.get('id')))
    return aus


def _zus_platten_lesen(keys):
    """Angehakte Druckplatten aus „Produkte“ (['produkt/teil', …]) für das gemeinsame Zusammenlegen mit Jobs.
    Gibt [(titel, quelle, info, ['produkt/teil' aller Teile der Platte], produkt)] oder {'fehler': …} zurück."""
    if not keys:
        return []
    alle, _ = produkte_status()
    teile = {}
    for pr in alle:
        for k in pr['komponenten']:
            for t in k['teile']:
                teile['%s/%s' % (pr['id'], t['id'])] = (pr['id'], t)
    platten, gesehen = [], set()
    for key in keys:
        if key not in teile:
            return {'fehler': 'Teil nicht gefunden: %s' % key}
        pid, t = teile[key]
        rel = t['druckdatei']
        if not rel:
            return {'fehler': '%s hat keine Druckdatei' % t['name']}
        if rel in gesehen:
            continue
        gesehen.add(rel)
        q, info = zus_quelle({'datei': rel})
        if not q:
            return {'fehler': '%s: %s. Einzeln drucken.' % (t['name'], info['grund'])}
        if not info['ok']:
            return {'fehler': 'Passt nicht: Druckplatte von %s ist zu groß für eine gemeinsame Platte.' % t['name']}
        mit = ['%s/%s' % (p2, t2['id']) for k2, (p2, t2) in teile.items() if t2['druckdatei'] == rel]
        platten.append((t['name'], q, info, mit, pid))
    return platten


def _zus_auswahl_lesen(auswahl):
    """Ausgewählte Jobs prüfen (unter git_sperre). Gibt (jobs, quellen) oder {'fehler': …} zurück."""
    jobs, quellen = [], []
    for stem in auswahl:
        s, p = job_pfad(stem, ['offen'])
        if not p:
            titel = stem
            s2, p2 = job_pfad(stem)
            if p2:
                titel = kurztitel(dq.parse(p2)[0].get('titel', stem))
            return {'fehler': '%s steht nicht mehr in der Warteschlange. Auswahl prüfen und nochmal.' % titel}
        meta, _ = dq.parse(p)
        q, info = zus_quelle(meta)
        if not q:
            if 'lösen' in info['grund'] or 'Platte' in info['grund']:
                return {'fehler': '%s: Platte lässt sich nicht aus der Datei lösen. Einzeln drucken.'
                                  % kurztitel(meta.get('titel', stem))}
            return {'fehler': '%s: %s. Einzeln drucken.' % (kurztitel(meta.get('titel', stem)), info['grund'])}
        if not info['ok']:
            return {'fehler': 'Passt nicht: %s ist zu breit für das Bett.' % kurztitel(meta.get('titel', stem))}
        jobs.append((stem, p, meta, info))
        quellen.append(str(q))
    if not jobs:
        return jobs, quellen
    a0 = jobs[0][3]
    for stem, p, meta, info in jobs[1:]:
        for k in ('material', 'bett', 'duese'):
            if info[k] != a0[k]:
                return {'fehler': 'Nicht zusammen druckbar: %s ist %s, %s ist %s.'
                                  % (kurztitel(jobs[0][2].get('titel')), a0[k], kurztitel(meta.get('titel')), info[k])}
    return jobs, quellen


def jobs_zusammenlegen(auswahl, platten_keys=()):
    """Knopf „Zusammenlegen“ in der Warteschlange (16.4): offene Jobs auf eine Platte, neuer Job gehalten bis zur
    Vorschau, Ausgangsjobs danach nach verworfen/ mit zusammen_in. Bei jedem Fehler bleibt die Warteschlange unverändert."""
    import argparse
    auswahl = list(dict.fromkeys(auswahl or []))
    platten_keys = list(dict.fromkeys(platten_keys or []))
    if len(auswahl) + len(platten_keys) < 2 or not auswahl:
        return {'fehler': 'Mindestens zwei Jobs oder Druckplatten anhaken'}
    pull(True)
    with start_sperre:     # kein Drucker startet einen der Jobs, solange wir umbauen (Slicen ohne git_sperre, 16/Review 7)
        with git_sperre:
            erg = _zus_auswahl_lesen(auswahl)
        if isinstance(erg, dict):
            return erg
        jobs, quellen = erg
        platten = _zus_platten_lesen(platten_keys)       # Druckplatten aus „Produkte“, gemeinsam mit den Jobs
        if isinstance(platten, dict):
            return platten
        a0 = jobs[0][3]
        for pname, q, info, mit, pid in platten:
            for k in ('material', 'bett', 'duese'):
                if info[k] != a0[k]:
                    return {'fehler': 'Nicht zusammen druckbar: %s ist %s, Druckplatte %s ist %s.'
                                      % (kurztitel(jobs[0][2].get('titel')), a0[k], pname, info[k])}
            quellen.append(str(q))
        aus = []
        for stem, p, meta, info in jobs:
            aus += [x.strip() for x in (meta.get('aus') or '').split(',') if x.strip()] or [stem]
        titel_liste = [kurztitel(m.get('titel', st)) for st, _, m, _ in jobs] + [x[0] for x in platten]
        titel = 'Zusammen: ' + ' + '.join(titel_liste)
        if len(titel) > 90:
            titel = 'Zusammen: %s + %d weitere' % (titel_liste[0], len(titel_liste) - 1)
        prio = min([int(m.get('prio') or 2) for _, _, m, _ in jobs] + ([1] if platten else []))
        datum = min((m.get('angelegt') or datetime.date.today().isoformat()) for _, _, m, _ in jobs)
        projekte = sorted({m.get('projekt', '') for _, _, m, _ in jobs} | {x[4] for x in platten})
        wunsch = {m.get('drucker_wunsch', '') or '' for _, _, m, _ in jobs}
        stuetzen = any((m.get('einstellungen') or {}).get('stuetzen', '').strip().lower()
                       not in ('', 'keine', 'nein', 'aus') for _, _, m, _ in jobs)
        teile = []
        for st in [st for st, _, _, _ in jobs] + aus:
            teile += [t for t in teile_von(st) if t not in teile]
        for x in platten:
            teile += [t for t in x[3] if t not in teile]
        kurz = 'zusammen-%d-jobs-%s' % (len(jobs) + len(platten), time.strftime('%H%M'))
        name = '%d-%s-%s' % (prio, datum, dq.slug(kurz))
        ordner = DATEN / 'zusammen'
        ordner.mkdir(parents=True, exist_ok=True)
        ziel = ordner / (dq.slug(kurz) + '.3mf')
        jp = dq.Q / 'offen' / (name + '.md')
        angelegt = [False]

        def zuruecknehmen(grund):
            """Halb angelegten Sammeljob wieder entfernen; Ausgangsjobs bleiben unverändert in offen/."""
            if angelegt[0]:
                with git_sperre:
                    jp.unlink(missing_ok=True)
                    shutil.rmtree(dq.Q / 'dateien' / name, ignore_errors=True)
                    commit('zusammenlegen zurückgenommen: %s' % name)
            log('Zusammenlegen abgebrochen: %s' % grund)
            return {'fehler': grund + ' Die Jobs stehen unverändert in der Warteschlange.'}

        try:
            try:
                meldungen = dd_zusammen.zusammenfuehren(str(ziel), quellen)
            except SystemExit as e:
                t = str(e)
                if t.startswith('Passt nicht auf eine Platte (vorn'):
                    t = ('Passt nicht auf eine Platte: die %d Teile hätten keinen Platz vor der Abschiebe-Grenze. '
                         'Einen Job abwählen und nochmal.' % len(quellen))
                for st, _, m, _ in jobs:       # Cache-Dateinamen durch Titel ersetzen (Review 15)
                    q = str(zus_quelle(m)[0] or '')
                    if q:
                        t = t.replace(q, kurztitel(m.get('titel', st))).replace(os.path.basename(q), kurztitel(m.get('titel', st)))
                return {'fehler': t}
            notiz = ('Im Druckwart zusammengelegt aus: %s\n\n%s'
                     % ('; '.join([m.get('titel', st) for st, _, m, _ in jobs] + ['Druckplatte ' + x[0] for x in platten]),
                        '\n'.join('- ' + x for x in meldungen)))
            ns = argparse.Namespace(datei=str(ziel), titel=titel, projekt=projekte[0] if len(projekte) == 1 else 'mehrere',
                                    prio=prio, kurzname=kurz, quelle='zusammengelegt aus ' + ', '.join(aus),
                                    drucker=None, notiz=notiz, datum=datum, abschieben=False, teil=[], push=False,
                                    **{k: None for k in dq.EINST})
            if stuetzen:
                ns.stuetzen = 'wie Ausgangsjobs'
            log('Zusammenlegen: %s (%s)' % (titel, ', '.join(st for st, _, _, _ in jobs)))
            with git_sperre:      # Job sofort gehalten anlegen: kein Drucker darf ihn vor der Vorschau nehmen
                try:
                    dq.cmd_neu(ns)
                except SystemExit as e:
                    return {'fehler': 'Job ließ sich nicht anlegen: %s. Die Jobs stehen unverändert in der Warteschlange.' % e}
                except Exception as e:
                    angelegt[0] = jp.exists() or (dq.Q / 'dateien' / name).exists()
                    return zuruecknehmen('Job ließ sich nicht anlegen (%s).' % e.__class__.__name__)
                angelegt[0] = True
                if not jp.exists():
                    return zuruecknehmen('Job wurde nicht angelegt.')
                dq.set_field(jp, 'halten', 'ja – wartet auf Bestätigung in der Vorschau')
            # Slicen + Abschiebeblock ohne git_sperre (dauert bis ~2 min, Abläufe laufen weiter)
            try:
                dq.auto_vorbereiten(jp)
            except BaseException as e:
                return zuruecknehmen('Slicen fehlgeschlagen (%s).' % (str(e) or e.__class__.__name__))
            auto = dq.parse(jp)[0].get('auto', '')
            if auto.startswith('nein') and 'Slice baut Support' not in auto:
                return zuruecknehmen('Slicen fehlgeschlagen: %s.' % auto.split('–', 1)[-1].strip())
        finally:
            ziel.unlink(missing_ok=True)
        with git_sperre:
            # Ausgangsjobs in der Zwischenzeit verworfen/umbenannt? Dann nichts ablegen
            for stem, p, meta, info in jobs:
                if not p.exists():
                    return zuruecknehmen('%s wurde inzwischen geändert.' % kurztitel(meta.get('titel', stem)))
            dq.set_field(jp, 'aus', ','.join(aus))
            if len(wunsch) == 1 and list(wunsch)[0]:
                dq.set_field(jp, 'drucker_wunsch', list(wunsch)[0])
            try:
                dq.teil_verknuepfen(name, teile)
            except SystemExit as e:
                log('Zusammenlegen: Stückliste nicht verknüpft: %s' % e)
            # erst jetzt die Ausgangsjobs ablegen (16.5); ein Sammeljob in der Auswahl wird ersetzt
            for stem, p, meta, info in jobs:
                if meta.get('aus'):
                    dq.set_field(p, 'ergebnis', 'ersetzt durch %s' % name)
                    dq.move(p, 'verworfen')
                    for x in meta['aus'].split(','):
                        s2, p2 = job_pfad(x.strip(), ['verworfen'])
                        if p2:
                            dq.set_field(p2, 'zusammen_in', name)
                else:
                    dq.set_field(p, 'zusammen_in', name)
                    if meta.get('ergebnis'):
                        dq.set_field(p, 'ergebnis_vorher', meta['ergebnis'])
                    dq.set_field(p, 'ergebnis', 'zusammengelegt in %s' % name)
                    dq.move(p, 'verworfen')
            commit('zusammengelegt: %s' % name)
            commit('Stückliste zu %s' % name, 'produkte')
    info = job_info(name)
    info['meldungen'] = meldungen
    return info


# ---------------------------------------------------------------- Fertige Jobs nochmal drucken (Alex 04.12.)

NOCHMAL_WEG = ('fertig_um', 'zusammen_in', 'aus', 'ergebnis_vorher', 'beobachtung', 'kuehlen', 'auto_ohne_block')


def _nochmal_anlegen(stem, halten):
    """Kopie eines fertigen Jobs als neuer Job in offen/ (unter git_sperre, ohne Commit). Der fertige Job bleibt, wie er
    ist. Gibt (neuer Stem, Pfad) oder {'fehler': …} zurück."""
    import re
    s, p = job_pfad(stem, ['erledigt'])
    if not p:
        return {'fehler': '%s ist nicht (mehr) unter „Fertig“' % stem}
    text = p.read_text(encoding='utf-8')
    m = re.match(r'---\n(.*?)\n---\n?(.*)', text, re.S)
    if not m:
        return {'fehler': '%s: Jobdatei nicht lesbar' % stem}
    meta, _ = dq.parse(p)
    heute = datetime.date.today().isoformat()
    rest = re.sub(r'-nochmal(-\d+)?$', '', re.sub(r'^\d+-\d{4}-\d\d-\d\d-', '', stem))
    basis = '%s-%s-%s-nochmal' % (meta.get('prio') or '2', heute, rest)
    neu, i = basis, 2
    while job_pfad(neu)[1]:
        neu, i = '%s-%d' % (basis, i), i + 1
    setzen = {'angelegt': heute, 'drucker': '', 'gedruckt_am': '', 'ergebnis': '', 'drucker_wunsch': '',
              'halten': halten or ''}
    zeilen = []
    for z in m.group(1).split('\n'):
        k = z.split(':', 1)[0]
        if not z.startswith((' ', '\t')) and k in NOCHMAL_WEG:
            continue
        if not z.startswith((' ', '\t')) and k in setzen:
            z = ('%s: %s' % (k, setzen.pop(k))).rstrip()
        zeilen.append(z)
    zeilen += [('%s: %s' % kv).rstrip() for kv in setzen.items()]
    body = '\n'.join(z for z in m.group(2).split('\n') if not z.startswith('**Alex ')).strip()
    titel = meta.get('titel', stem)
    kopf = 'Nochmal drucken (angelegt %s) aus erledigt/%s.' % (time.strftime('%d.%m. %H:%M'), stem)
    if meta.get('aus'):
        kopf += ' Enthielt: %s.' % ', '.join(kurztitel(titel_von(x)) for x in meta['aus'].split(',') if x.strip())
    q = dq.Q / 'offen' / (neu + '.md')
    q.write_text('---\n%s\n---\n\n%s\n%s' % ('\n'.join(zeilen), kopf, ('\n' + body + '\n') if body else ''),
                 encoding='utf-8')
    log('Nochmal drucken: %s → %s' % (titel, neu))
    return neu, q


def eigene_datei(q):
    """Vor jeder Änderung an der Druckdatei eines Jobs: liegt sie nicht im eigenen Ordner (Nochmal-Kopie teilt sie mit
    dem Original), Projekt-3MF nach druckqueue/dateien/<stem>/ kopieren und auto* leeren (Fable-Test 04.12.: sonst
    druckt ein anderer Job mit falschem Material). Gibt True zurück, wenn kopiert wurde."""
    meta, _ = dq.parse(q)
    datei = meta.get('datei') or ''
    src = REPO / datei
    if not datei or not src.exists() or src.parent.name == q.stem:
        return False
    ziel = dq.Q / 'dateien' / q.stem / src.name
    ziel.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, ziel)
    dq.set_field(q, 'datei', str(ziel.relative_to(REPO)))
    auto = meta.get('auto') or ''
    if auto and not auto.startswith('nein') and (REPO / auto).exists() and (REPO / auto).parent == src.parent:
        neu = ziel.parent / Path(auto).name          # geslicte Datei mitnehmen, sonst teilt sie der Job weiter
        shutil.copy2(REPO / auto, neu)
        dq.set_field(q, 'auto', str(neu.relative_to(REPO)))
    elif auto.startswith('nein'):          # z. B. „Slice baut Support“: geslicte Datei für Vorschau/Freigabe mitnehmen
        alt = dauer_datei(meta)
        if alt is not None and alt.parent == src.parent and alt != src:
            shutil.copy2(alt, ziel.parent / alt.name)
    log('%s: eigene Druckdatei (war geteilt: %s)' % (q.stem, datei))
    return True


def brim_neu_vorbereiten(q):
    """Druckdatei eines offenen Jobs hat Brim (vor dem 04.12. geslict)? Dann neu vorbereiten: ohne_brim + Prüfung
    (Alex: nie Brim). Auch für „nein – Slice baut Support“: dort steht die Datei in dauer_datei. Gibt '' oder Meldung."""
    meta, _ = dq.parse(q)
    auto = meta.get('auto') or ''
    if auto.startswith('nein') and 'Brim' not in auto and 'Slice baut Support' not in auto:
        return ''
    datei = REPO / auto if auto and not auto.startswith('nein') and (REPO / auto).exists() else dauer_datei(meta)
    if datei is None and 'Brim' not in auto:
        return ''
    if datei is not None:
        try:
            if not dd.brim_pruefen(str(datei)):
                return ''
        except Exception as e:
            log('Brim-Prüfung %s: %s' % (q.stem, e))
    eigene_datei(q)
    for k in ('auto', 'auto_dauer_min', 'auto_gramm', 'auto_material'):
        dq.set_field(q, k, '')
    log('%s: Druckdatei hatte Brim, wird ohne Brim neu vorbereitet' % q.stem)
    try:
        dq.auto_vorbereiten(q)
    except BaseException as e:
        dq.set_field(q, 'auto', 'nein – Neu vorbereiten fehlgeschlagen: %s' % str(e)[:100])
    a2 = dq.parse(q)[0].get('auto') or ''
    if not a2.startswith('nein'):
        return 'ohne Brim neu geslict'
    if 'Slice baut Support' in a2:
        return 'ohne Brim neu geslict (Support: in der Vorschau bestätigen)'
    return 'nicht druckbar: ' + a2[4:].strip(' –-')


_nochmal_brim = brim_neu_vorbereiten


def jobs_nochmal(stems, halten=False):
    """Knopf „Nochmal drucken“ unter „Fertig“: je fertigem Job ein neuer Job in der Warteschlange.
    halten=True: wartet auf die Vorschau (ein Job, Dialog öffnet sich), sonst druckt die Automatik ihn wie jeden Job."""
    stems = list(dict.fromkeys(stems or []))
    if not stems:
        return {'fehler': 'Keinen fertigen Job ausgewählt'}
    pull(True)
    neu, meld = [], []
    with git_sperre:
        for stem in stems:
            erg = _nochmal_anlegen(stem, 'ja – nochmal aus „Fertig“, wartet auf deine Vorschau' if halten else '')
            if isinstance(erg, dict):
                for _, q in neu:
                    q.unlink(missing_ok=True)
                return erg
            neu.append(erg)
    for n, q in neu:      # Neuslicen dauert: außerhalb der git_sperre (wie beim Zusammenlegen)
        m = _nochmal_brim(q)
        if m:
            meld.append('%s: %s' % (kurztitel(dq.parse(q)[0].get('titel', n)), m))
    commit('nochmal: %s' % ', '.join(n for n, _ in neu))
    return {'jobs': [n for n, _ in neu], 'job': neu[0][0], 'meldungen': meld}


def nochmal_zusammenlegen(fertige, auswahl, platten_keys):
    """Fertige Jobs angehakt + „Zusammenlegen“: erst als gehaltene Jobs zurück, dann wie offene Jobs zusammenlegen.
    Klappt das Zusammenlegen nicht, verschwinden die Kopien wieder (Warteschlange wie vorher)."""
    fertige = list(dict.fromkeys(fertige or []))
    if not fertige:
        return jobs_zusammenlegen(auswahl, platten_keys)
    if len(fertige) + len(auswahl or []) + len(platten_keys or []) < 2:
        return {'fehler': 'Mindestens zwei Jobs oder Druckplatten anhaken'}
    pull(True)
    neu = []
    with git_sperre:
        for stem in fertige:
            erg = _nochmal_anlegen(stem, 'ja – nochmal aus „Fertig“, wird zusammengelegt')
            if isinstance(erg, dict):
                for _, q in neu:
                    q.unlink(missing_ok=True)
                return erg
            neu.append(erg)
    def weg():
        with git_sperre:
            for n, _ in neu:
                for st in ('offen', 'verworfen'):
                    (dq.Q / st / (n + '.md')).unlink(missing_ok=True)
    try:     # Kopien werden erst mit dem Sammeljob committet (jobs_zusammenlegen: git add -A druckqueue)
        erg = jobs_zusammenlegen(list(auswahl or []) + [n for n, _ in neu], platten_keys)
    except BaseException:
        weg()
        raise
    if isinstance(erg, dict) and erg.get('fehler'):
        weg()
        commit('nochmal zurückgenommen (Zusammenlegen ging nicht): %s' % ', '.join(n for n, _ in neu))
    return erg


def job_trennen(stem):
    """„Trennen“ (16.6): Ausgangsjobs zurück in die Warteschlange, Sammeljob nach verworfen/."""
    pull(True)
    with git_sperre:
        if startet_gerade(stem):
            return 'Startet gerade auf einem Drucker, Trennen geht nicht mehr'
        s, p = job_pfad(stem, ['offen'])
        if not p:
            return 'Geht nur, solange der Job in der Warteschlange steht'
        meta, _ = dq.parse(p)
        aus = [x.strip() for x in (meta.get('aus') or '').split(',') if x.strip()]
        if not aus:
            return 'Kein zusammengelegter Job'
        gefunden = [(x, job_pfad(x, ['verworfen'])[1]) for x in aus]
        fehlt = [x for x, p2 in gefunden if not p2]
        if fehlt:
            return 'Trennen geht nicht: %d von %d Ausgangsjobs fehlen in verworfen/ (%s). Nichts geändert.' \
                   % (len(fehlt), len(aus), ', '.join(fehlt))
        n = 0
        for x, p2 in gefunden:
            m2 = dq.parse(p2)[0]
            dq.set_field(p2, 'zusammen_in', '')
            dq.set_field(p2, 'ergebnis', m2.get('ergebnis_vorher', ''))
            if 'ergebnis_vorher' in m2:
                dq.set_field(p2, 'ergebnis_vorher', '')
            dq.move(p2, 'offen')
            n += 1
        dq.set_field(p, 'ergebnis', 'getrennt')
        dq.move(p, 'verworfen')
        commit('getrennt: %s' % stem)
    meld = []
    for x, _ in gefunden:      # Kopien aus „Fertig“ tragen evtl. die alte Datei mit Brim (Fable-Test 04.12.)
        q = dq.Q / 'offen' / (x + '.md')
        if not q.exists():
            continue
        if 'wird zusammengelegt' in (dq.parse(q)[0].get('halten') or ''):
            dq.set_field(q, 'halten', 'ja – nochmal aus „Fertig“, wartet auf deine Vorschau')
        m = brim_neu_vorbereiten(q)
        if m:
            meld.append('%s: %s' % (kurztitel(titel_von(x)), m))
    commit('getrennt (nachbereitet): %s' % stem)
    return 'Getrennt: %d Jobs stehen wieder einzeln in der Warteschlange%s' % (n, ''.join(' · ' + m for m in meld))


def ausgangsjobs_nachziehen(meta, ziel):
    """Sammeljob gedruckt/verworfen: seine Ausgangsjobs mitziehen (16.5). Unter git_sperre aufrufen."""
    titel = meta.get('titel', '')
    for x in [x.strip() for x in (meta.get('aus') or '').split(',') if x.strip()]:
        s2, p2 = job_pfad(x, ['verworfen'])
        if not p2:
            continue
        if ziel == 'erledigt':
            dq.set_field(p2, 'gedruckt_am', datetime.date.today().isoformat())
            if meta.get('fertig_um'):
                dq.set_field(p2, 'fertig_um', meta['fertig_um'])
            dq.set_field(p2, 'ergebnis', 'gedruckt zusammen mit %s' % titel)
            dq.move(p2, 'erledigt')
        elif ziel == 'verworfen':
            dq.set_field(p2, 'ergebnis', 'verworfen mit %s' % titel)
        # ziel offen (nochmal drucken): Ausgangsjobs bleiben abgelegt, der Sammeljob kommt wieder


def platte_bambu(rel):
    """Druckplatte einer Stückliste (produkte/dateien/…) in Bambu Studio öffnen; Speichern dort ändert die Vorlage."""
    pf = (REPO / (rel or 'x')).resolve()
    if not str(pf).startswith(str((REPO / 'produkte').resolve())) or not pf.exists():
        return 'Datei nicht in produkte/'
    subprocess.Popen(['open', '-a', 'BambuStudio', str(pf)])
    log('In Bambu Studio geöffnet: %s' % rel)
    return 'ok'


def in_bambu(stem):
    """Druckdatei des Jobs in Bambu Studio öffnen (Druckwart läuft auf dem Mac). Speichern dort = Änderung."""
    st, p = job_pfad(stem, ['offen'])
    if not p:
        return 'Job nicht in der Warteschlange'
    with git_sperre:
        if eigene_datei(p):                 # Speichern in Bambu Studio darf das Original nicht ändern
            commit('eigene Druckdatei %s' % stem)
    datei = REPO / dq.parse(p)[0].get('datei', 'x')
    if not datei.exists():
        return 'Datei fehlt'
    subprocess.Popen(['open', '-a', 'BambuStudio', str(datei)])
    log('In Bambu Studio geöffnet: %s' % datei.name)
    return 'ok'


def job_neu_vorbereiten(stem):
    """Nach Speichern in Bambu Studio: neu slicen + Abschiebeblock, Job bleibt gehalten. Die geänderte Platte wird
    auch zur Vorlage des Teils (produkte/dateien/…), damit spätere Drucke sie nehmen."""
    with start_sperre, git_sperre:
        st, p = job_pfad(stem, ['offen'])
        if not p:
            return {'fehler': 'Job nicht in der Warteschlange'}
        dq.set_field(p, 'halten', 'ja – nach Änderung neu vorbereitet, wartet auf Bestätigung')
        for k in ('auto', 'auto_dauer_min', 'auto_gramm', 'auto_material'):
            dq.set_field(p, k, '')
        meta, _ = dq.parse(p)
        log('Neu vorbereiten nach Änderung: %s' % stem)
        dq.auto_vorbereiten(p)
        vorlage = meta.get('vorlage')
        if vorlage and (REPO / vorlage).parent.exists():
            shutil.copy2(REPO / meta['datei'], REPO / vorlage)
            commit('Druckplatte geändert (Bambu Studio): %s' % vorlage, 'produkte')
        commit('neu vorbereitet %s' % stem)
    return job_info(stem)


def automatik_fuer_freigabe(wunsch):
    """Alex drückt „Ja, drucken“ (04.12.: „ich will einfach drucken“): steht die Automatik am Zieldrucker aus, schalten
    wir sie ein, sonst bliebe der Job liegen. Ohne Wunsch: der erste freie Drucker, falls keiner mit Automatik frei ist.
    Wie der Knopf „Automatik einschalten“: bei leerem Bett prüft die Kamera vor dem Start."""
    frei = lambda p: p.drucker.verbunden and p.zustand['phase'] == 'bereit' and p.drucker.zustand() in STEHT \
        and not p.zustand.get('startet')
    if wunsch:
        ziel = [p for p in PLAETZE if p.id == wunsch]
    elif any(frei(p) and p.zustand['modus'] == 'auto' for p in PLAETZE):
        return
    else:
        ziel = [p for p in PLAETZE if frei(p)][:1]
    for p in ziel:
        if p.zustand['modus'] == 'auto':
            continue
        alt = getattr(_ort, 'p', None)
        _ort.p = p
        try:
            with p.sperre:
                neu = not auf_bett() and zustand['phase'] in ('bereit', 'fehler')
                setze(modus='auto', **({'auf_bett': [bett_eintrag('unbekannt', 'Bett ungeprüft',
                                                                   grund='Automatik war aus', selbst=True)]} if neu else {}))
            log('Automatik an (Freigabe „Ja, drucken“)')
        finally:
            _ort.p = alt


def job_freigeben(stem, wunsch=''):
    import re
    st, p = job_pfad(stem, ['offen'])
    if p:       # alte Datei mit Brim: erst ohne Brim neu slicen (dauert, daher vor den Sperren), dann freigeben
        m = brim_neu_vorbereiten(p)
        if m:
            log('Freigeben %s: %s' % (stem, m))
    with start_sperre, git_sperre:
        st, p = job_pfad(stem, ['offen'])
        if not p:
            return 'Job nicht (mehr) in der Warteschlange'
        meta, _ = dq.parse(p)
        auto = meta.get('auto') or ''
        if auto.startswith('nein') and 'Slice baut Support' in auto:
            # Alex hat den Support in der Vorschau gesehen und bestätigt
            dd_datei = dauer_datei(meta)
            if not dd_datei:
                return 'Druckdatei fehlt'
            text = re.sub(r'(?m)^  stuetzen:.*$', '  stuetzen: Baum (in der Vorschau bestätigt)', p.read_text())
            p.write_text(text)
            info = dd.druckinfo(str(dd_datei))
            dq.set_field(p, 'auto', str(dd_datei.relative_to(REPO)))
            dq.set_field(p, 'auto_dauer_min', round(info['sekunden'] / 60))
            dq.set_field(p, 'auto_gramm', round(info['gramm']))
            dq.set_field(p, 'auto_material', info['material'])
        elif auto.startswith('nein') or not auto:
            return 'Nicht automatisch druckbar: %s' % (auto[4:].strip(' –-') or 'nicht vorbereitet')
        brim = dd.brim_pruefen(str(REPO / dq.parse(p)[0].get('auto', '')))
        if brim:
            dq.set_field(p, 'auto', 'nein – Brim im G-Code (%s). Aus der Projekt-3MF neu vorbereiten' % brim)
            commit('Brim gesperrt %s' % stem)
            return 'Nicht freigegeben: Druckdatei hat Brim (%s)' % brim
        ziel = [x for x in PLAETZE if x.id == wunsch]
        if ziel and not material_passt(job_material(dq.parse(p)[0]), eingelegt(ziel[0])):
            return 'Falsches Filament: Job braucht %s, in %s ist %s eingelegt' \
                   % (job_material(dq.parse(p)[0]), ziel[0].name, eingelegt(ziel[0]))
        dq.set_field(p, 'halten', '')
        dq.set_field(p, 'drucker_wunsch', wunsch if wunsch in [x.id for x in PLAETZE] else '')
        commit('freigegeben %s%s' % (stem, ' für ' + wunsch if wunsch else ''))
    log('Freigegeben: %s%s' % (stem, ' (nur %s)' % platz_von(wunsch).name if wunsch else ''))
    return 'ok'


_platten = {}                     # rel. Pfad -> {mtime, dauer_min, support, fehler}
_platten_sperre = threading.Lock()


def platten_cache_laden():
    f = DATEN / 'plattencache.json'
    if f.exists():
        try:
            _platten.update(json.loads(f.read_text()))
        except Exception:
            pass


def platte_info(rel):
    """Druckzeit + Support einer Druckplatte aus dem Cache (None, solange noch nicht geslict)."""
    d = _platten.get(rel)
    try:
        if d and abs(d['mtime'] - (REPO / rel).stat().st_mtime) < 1:
            return d
    except OSError:
        pass
    return None


def platte_geslict(rel):
    """Ablage der geslicten Platte (für Bild + 3D in der Stückliste)."""
    return DATEN / 'platten' / (rel.replace('/', '__') + '.gcode.3mf')


def platte_rechnen(rel):
    """Platte slicen (Bambu-CLI, ohne Abschiebeblock) und Zeit/Support merken. Geslicte Dateien direkt lesen."""
    import tempfile
    src = REPO / rel
    mtime = src.stat().st_mtime
    vorher = _platten.get(rel)
    d = Path(tempfile.mkdtemp(prefix='dw_platte_'))
    try:
        if src.name.endswith('.gcode.3mf'):
            sliced = src
        else:
            sliced = d / 'sliced.gcode.3mf'
            quelle = src
            try:                                   # wie beim Drucken (dd.vorbereiten): nie Brim (Alex 04.12.)
                quelle = Path(dd.ohne_brim(str(src), str(d))[0])
            except SystemExit:
                pass
            subprocess.run([dd.BAMBU, '--slice', '0', '--outputdir', str(d), '--export-3mf', 'sliced.gcode.3mf', str(quelle)],
                           capture_output=True, text=True, timeout=600)
        if not sliced.exists():
            info = {'mtime': mtime, 'fehler': 'Slicen fehlgeschlagen'}
        else:
            di = dd.druckinfo(str(sliced))
            info = {'mtime': mtime, 'dauer_min': round(di['sekunden'] / 60), 'gramm': round(di['gramm']),
                    'material': di['material'], 'support': slice_support(sliced)}
            platte_geslict(rel).parent.mkdir(parents=True, exist_ok=True)
            if sliced != src:
                shutil.copy(sliced, platte_geslict(rel))
            else:
                shutil.copy(src, platte_geslict(rel))
    finally:
        shutil.rmtree(d, ignore_errors=True)
    if vorher and git('status', '--porcelain', '--', rel, check=False).stdout.strip():
        # in Bambu Studio geändert und gespeichert: ins Repo übernehmen
        commit('Druckplatte in Bambu Studio geändert: %s' % rel, rel)
        log('Druckplatte geändert und übernommen: %s' % rel)
    with _platten_sperre:
        _platten[rel] = info
        (DATEN / 'plattencache.json').write_text(json.dumps(_platten, ensure_ascii=False, indent=1))
    return info


class Vorrechner(threading.Thread):
    """Slict im Hintergrund jede Druckplatte der Stücklisten einmal (und nach jeder Änderung) für die Druckzeit."""

    def __init__(self):
        super().__init__(daemon=True)

    def run(self):
        time.sleep(20)
        while True:
            try:
                for rel in sorted({t['druckdatei'] for pr in produkte_status()[0] for k in pr['komponenten']
                                   for t in k['teile'] if t.get('druckdatei')}):
                    if platte_info(rel) is None or not platte_geslict(rel).exists():
                        platte_rechnen(rel)
            except Exception:
                log('Vorrechner:\n' + traceback.format_exc()[-800:])
            time.sleep(8)               # oft nachsehen: nach Speichern in Bambu Studio soll die Vorschau schnell neu sein


def platte_material(rel, material):
    """Material einer Druckplatte (produkte/dateien/…) umstellen: Filament-Profil in der 3MF tauschen (Alex 04.12.).
    Der Vorrechner slict sie danach von selbst neu (Druckzeit, Bild) und übernimmt sie ins Repo."""
    m = (material or '').strip().upper()
    pf = (REPO / (rel or 'x')).resolve()
    if not pf.is_relative_to((REPO / 'produkte').resolve()) or not pf.exists():
        return 'Datei nicht in produkte/'
    pull(True)
    with git_sperre:
        try:
            alt = dd.material_wechseln(str(pf), m)
        except SystemExit as e:
            return str(e)
        for f in PRODUKTE.glob('*.json'):            # Hand-Material der Teile dieser Platte ist jetzt überholt
            d = json.loads(f.read_text())
            n = 0
            for ko in d.get('komponenten', []):
                for t in ko.get('teile', []):
                    if t.get('druckdatei') == rel and t.pop('material', None):
                        n += 1
            if n:
                f.write_text(json.dumps(d, ensure_ascii=False, indent=2) + '\n')
    commit('Druckplatte auf %s umgestellt: %s' % (m, rel), 'produkte')
    log('Druckplatte %s: Material %s → %s, wird neu geslict' % (rel, alt, m))
    return 'Auf %s umgestellt. Druckzeit und Bild werden neu berechnet (ca. 1 min).' % m


def teil_material_setzen(produkt, teile, material):
    """Material eines Produktteils (oder aller Teile einer Platte) von Hand: Dropdown, wo keins bekannt ist (Alex 04.12.)."""
    m = (material or '').strip().upper()
    if m and m not in MATERIALIEN:
        return 'Unbekanntes Material: %s' % m
    if isinstance(teile, str):
        teile = [teile]
    ids = [str(x) for x in (teile or [])]
    pull(True)
    with git_sperre:
        for f in PRODUKTE.glob('*.json'):
            d = json.loads(f.read_text())
            if d.get('id') != produkt:
                continue
            n = 0
            for ko in d.get('komponenten', []):
                for t in ko.get('teile', []):
                    if t.get('id') in ids:
                        if m:
                            t['material'] = m
                        else:
                            t.pop('material', None)
                        n += 1
            if not n:
                return 'Teil nicht gefunden'
            f.write_text(json.dumps(d, ensure_ascii=False, indent=2) + '\n')
            commit('%s/%s: Material %s' % (produkt, ids[0] if n == 1 else '%d Teile' % n, m or 'offen'), 'produkte')
            return 'Material: %s' % (m or 'offen')
    return 'Teil nicht gefunden'


def job_material_setzen(stem, material):
    """Material eines offenen Jobs: Projekt-3MF → Filament-Profil tauschen und neu slicen (Alex 04.12.);
    fertig geslicte Datei ohne Material → nur einstellungen: material."""
    import re
    m = (material or '').strip().upper()
    if m and m not in MATERIALIEN:
        return 'Unbekanntes Material: %s' % m
    pull(True)
    st, p = job_pfad(stem, ['offen'])
    if not p:
        return 'Job nicht in der Warteschlange'
    meta, _ = dq.parse(p)
    datei = meta.get('datei') or ''
    if m and datei.endswith('.3mf') and not datei.endswith('.gcode.3mf') and (REPO / datei).exists():
        if startet_gerade(stem):
            return 'Startet gerade auf einem Drucker, Material lässt sich nicht mehr ändern'
        with start_sperre:            # kein Drucker nimmt den Job, solange die Datei umgebaut und neu geslict wird
            with git_sperre:
                if eigene_datei(p):
                    datei = dq.parse(p)[0]['datei']
                try:
                    alt = dd.material_wechseln(str(REPO / datei), m)
                except SystemExit as e:
                    return str(e)
                for k in ('auto', 'auto_dauer_min', 'auto_gramm', 'auto_material'):
                    dq.set_field(p, k, '')
                text = re.sub(r'(?m)^  material:.*$', '  material: %s' % m, p.read_text(encoding='utf-8'), count=1)
                p.write_text(text, encoding='utf-8')
            log('Job %s: Material %s → %s, neu slicen' % (stem, alt, m))
            try:
                dq.auto_vorbereiten(p)
            except BaseException as e:
                dq.set_field(p, 'auto', 'nein – Neu vorbereiten fehlgeschlagen: %s' % str(e)[:100])
        commit('Material %s: %s (neu geslict)' % (stem, m))
        a2 = dq.parse(p)[0].get('auto') or ''
        if a2.startswith('nein') and 'Slice baut Support' not in a2:
            return 'Auf %s umgestellt, aber nicht druckbar: %s' % (m, a2[4:].strip(' –-'))
        return 'Auf %s umgestellt und neu geslict' % m
    with git_sperre:
        st, p = job_pfad(stem, ['offen'])
        if not p:
            return 'Job nicht in der Warteschlange'
        meta, _ = dq.parse(p)
        if meta.get('auto_material'):
            return 'Fertig geslicte Datei (%s): Material lässt sich nur in der Projekt-3MF umstellen' % meta['auto_material']
        voll = p.read_text(encoding='utf-8')
        i = voll.find('\n---', 4)          # nur im Frontmatter ändern, nie im Text darunter
        text, rest = voll[:i], voll[i:]
        if re.search(r'(?m)^  material:.*$', text):
            text = re.sub(r'(?m)^  material:.*$', ('  material: %s' % m).rstrip(), text, count=1)
        elif re.search(r'(?m)^einstellungen:\s*$', text):
            text = re.sub(r'(?m)^einstellungen:\s*$', 'einstellungen:\n  material: %s' % m, text, count=1)
        else:
            text += '\neinstellungen:\n  material: %s' % m
        p.write_text(text + rest, encoding='utf-8')
        commit('Material %s: %s' % (stem, m or 'offen'))
    return 'Material: %s' % (m or 'offen')


def teil_status_setzen(produkt, teil, status, teile=None):
    """Hand-Status eines Teils (oder mehrerer: teile=[…], ein Commit) setzen. status_am merkt den Zeitpunkt: ein Klick
    gilt gegen alle Jobs, die davor fertig waren (z. B. „fehlt“ nach einem kaputten Druck)."""
    if status not in ('fehlt', 'gedruckt', 'eingebaut', '?', 'entfällt'):
        return 'unbekannter Status'
    ids = [str(x) for x in (teile or [])] or ([teil] if teil else [])
    if not ids:
        return 'Teil nicht gefunden'
    pull(True)
    with git_sperre:
        for f in PRODUKTE.glob('*.json'):
            d = json.loads(f.read_text())
            if d.get('id') != produkt:
                continue
            n = 0
            for ko in d.get('komponenten', []):
                for t in ko.get('teile', []):
                    if t.get('id') in ids:
                        t['status'] = status
                        t['status_am'] = time.strftime('%Y-%m-%d %H:%M')
                        n += 1
            if not n:
                return 'Teil nicht gefunden'
            f.write_text(json.dumps(d, ensure_ascii=False, indent=2) + '\n')
            commit('%s/%s: %s' % (produkt, ids[0] if n == 1 else '%d Teile' % n, status), 'produkte')
            return 'ok' if n == 1 else '%d Teile: %s' % (n, status)
    return 'Teil nicht gefunden'


def jobliste(mat=None):
    """Offene Jobs in Druckreihenfolge, mit Auto-Fähigkeit und Grund. mat: eingelegtes Material des Druckers."""
    aus = []
    for p in dq.jobs('offen'):
        meta, body = dq.parse(p)
        auto = meta.get('auto', '')
        grund = ''
        if meta.get('halten'):
            grund = 'wartet auf deine Bestätigung (Vorschau)'
        elif not auto:
            grund = 'nicht vorbereitet (queue.py vorbereiten)'
        elif auto.startswith('nein'):
            grund = auto[4:].strip(' –-')
        elif not (REPO / auto).exists():
            grund = 'Druckdatei fehlt im Repo'
        elif not material_passt(job_material(meta), mat):
            grund = 'braucht %s, eingelegt ist %s' % (job_material(meta), mat)
        try:
            dauer = int(meta.get('auto_dauer_min') or 0)
        except ValueError:
            dauer = 0
        _, zus = zus_quelle(meta)
        enthaelt = []
        for x in [x.strip() for x in (meta.get('aus') or '').split(',') if x.strip()]:
            s2, p2 = job_pfad(x, ['verworfen', 'erledigt'])
            enthaelt.append({'job': x, 'titel': kurztitel(dq.parse(p2)[0].get('titel', x)) if p2 else x})
        aus.append({'zus': zus, 'aus': enthaelt,
                    'job': p.stem, 'titel': meta.get('titel', p.stem), 'projekt': meta.get('projekt', ''),
                    'prio': meta.get('prio', ''), 'dauer_min': dauer, 'gramm': meta.get('auto_gramm', ''),
                    'material': job_material(meta), 'auto_material': meta.get('auto_material', ''),
                    'material_umstellbar': (meta.get('datei') or '').endswith('.3mf') and not (meta.get('datei') or '').endswith('.gcode.3mf'),
                    'auto': not grund, 'grund': grund, 'notiz': body.splitlines()[0] if body else '',
                    'halten': bool(meta.get('halten')), 'wunsch': meta.get('drucker_wunsch', '') or ''})
    return aus


def haftung_merken(p, ergebnis):
    """Eine Zeile je Druck in data/haftung.csv: woran liegt es, ob das Teil oder die Platte rutscht?
    Mit Alex' Kommentaren (data/kommentare.csv, Feld beobachtung im Job) entsteht daraus das Muster."""
    import re
    import zipfile
    try:
        meta, _ = dq.parse(p)
        g = ''
        rel = meta.get('auto', '')
        if rel.endswith('.3mf') and (REPO / rel).exists():
            z = zipfile.ZipFile(REPO / rel)
            n = [x for x in z.namelist() if re.fullmatch(r'Metadata/plate_\d+\.gcode', x)]
            g = z.read(n[0]).decode(errors='ignore') if n else ''
        flaeche = dd.haftflaeche(g) if g else None
        brim = re.search(r'^; brim_type = (\S+)', g, re.M)
        kuehl = zustand.get('kuehl') or []
        datei = DATEN / 'haftung.csv'
        neu = not datei.exists()
        with open(datei, 'a') as f:
            if neu:
                f.write('zeit;drucker;job;titel;haftflaeche_mm2;brim;stuetzen;hoehe_mm;bett_beim_schieben_C;'
                        'kuehl_min;pruefung_prozent;ergebnis\n')
            f.write(';'.join(str(x).replace(';', ',') for x in (
                time.strftime('%Y-%m-%d %H:%M'), aktuell().name, p.stem, meta.get('titel', ''),
                '' if flaeche is None else round(flaeche), brim.group(1) if brim else '',
                'ja' if '; FEATURE: Support' in g else 'nein', zustand.get('hoehe') or '',
                kuehl[-1][1] if kuehl else '', round(kuehl[-1][0] / 60, 1) if kuehl else '',
                zustand.get('pruefung', ''), ergebnis)) + '\n')
    except Exception as e:
        log('Haftungs-Log: %s' % e)


def job_abschliessen(ergebnis, ziel='erledigt'):
    stem = zustand.get('job')
    if not stem:
        return
    pull(True)
    with git_sperre:
        s, p = job_pfad(stem, ['druckt', 'offen'])
        if p:
            haftung_merken(p, ergebnis)
            setze(zuletzt=stem, zuletzt_titel=dq.parse(p)[0].get('titel', stem))
            if ziel == 'erledigt':
                dq.set_field(p, 'gedruckt_am', datetime.date.today().isoformat())
                dq.set_field(p, 'fertig_um', time.strftime('%H:%M'))
            dq.set_field(p, 'ergebnis', ergebnis)
            if zustand.get('kuehl_text'):
                dq.set_field(p, 'kuehlen', zustand['kuehl_text'])
            ausgangsjobs_nachziehen(dq.parse(p)[0], ziel)
            dq.move(p, ziel)
            commit('%s %s (%s)' % (ziel, stem, ergebnis))
    setze(job=None, hoehe=None, hoehe_rest=None, gestartet=None, lief=False, fertig_100=None, sofort=False,
          unter_100=False, kuehl=[], kuehl_text='', abgebrochen=False, abbruch_bis=None,
          stopp_schicht=None, stopp_schichten=None, stopp_um=None, stopp_grund=None, aus_gestoppt=False, aus_seit=None,
          max_schicht=0)


_vorschau_cache = {}


_vorschau_sperre = threading.Lock()


def vorschau_png(stem):
    """Plattenbild; eine Sperre, sonst liefert ein paralleler Abruf derselben Datei 404 (Fable-Test 04.12.)."""
    with _vorschau_sperre:
        return _vorschau_png(stem)


def _vorschau_png(stem):
    """Plattenbild aus der Druckdatei des Jobs (Bambu rendert es beim Slicen)."""
    import zipfile
    s, p = job_pfad(stem)
    if not p:
        return None
    meta, _ = dq.parse(p)
    kandidaten = [REPO / meta.get(f, '') for f in ('auto', 'datei') if meta.get(f, '').endswith('.3mf')]
    if kandidaten and kandidaten[-1].exists():   # geslicte Fassung daneben (.dauer.gcode.3mf): echtes Plattenbild
        kandidaten += sorted(kandidaten[-1].parent.glob(kandidaten[-1].name.removesuffix('.3mf') + '*.gcode.3mf'))
    for datei in kandidaten:
        if not datei.exists():
            continue
        schluessel = (str(datei), datei.stat().st_mtime)
        if schluessel in _vorschau_cache:
            if _vorschau_cache[schluessel]:
                return _vorschau_cache[schluessel]
            continue
        _vorschau_cache[schluessel] = None
        try:
            z = zipfile.ZipFile(datei)
            info = {i.filename: i for i in z.infolist()}
            modell = info.get('3D/3dmodel.model')
            for n in ('Metadata/plate_1.png', 'Metadata/thumbnail.png') + tuple(
                    x for x in info if x.startswith('Metadata/plate_') and x.endswith('.png')):
                if n not in info:
                    continue
                # write_3mf (ihht.bambu) kopiert die Bilder der Vorlage passungsraster.3mf mit: älter als das Modell
                # = fremdes Bild (Alex 03.12.: „Bild hat überhaupt nichts mit dem Druck zu tun“)
                if modell and info[n].date_time < modell.date_time and \
                        info[n].date_time[:3] != modell.date_time[:3]:
                    break
                _vorschau_cache[schluessel] = z.read(n)
                return _vorschau_cache[schluessel]
        except zipfile.BadZipFile:
            pass
    return None


# ---------------------------------------------------------------- G-Code-Vorschau (Linientyp)

# Linientypen wie in Bambu Studio; nur die, die in der kleinen Vorschau etwas sagen (Innenwände/Füllung lassen wir weg)
LINIENTYPEN = {
    'Outer wall': ('Außenwand', '#ff8a3d'), 'Overhang wall': ('Überhang', '#4f7cff'), 'Bridge': ('Brücke', '#3fc6d9'),
    'Top surface': ('Oberfläche', '#e8443a'), 'Bottom surface': ('Unterseite', '#b5b0a8'),
    'Support': ('Support', '#19c44a'), 'Support interface': ('Support-Kontakt', '#0f7a2e'),
    'Support transition': ('Support', '#19c44a'), 'Brim': ('Rand', '#7fd8c8'), 'Skirt': ('Rand', '#7fd8c8'),
}
BAHNEN_MAX = 45000
_bahnen_cache = {}


def gcode_3mf(stem):
    """Geslicte 3MF eines Jobs: auto-Datei, sonst .dauer.gcode.3mf neben der Quelle, sonst die Quelle selbst."""
    import re
    s, p = job_pfad(stem)
    if not p:
        return None
    meta, _ = dq.parse(p)
    kand = [meta.get('auto', '')]
    datei = meta.get('datei', '')
    if datei.endswith('.3mf'):
        kand += [re.sub(r'(\.gcode)?\.3mf$', '', datei) + '.dauer.gcode.3mf', datei]
    for rel in kand:
        if rel.endswith('.gcode.3mf') and (REPO / rel).exists():
            return REPO / rel
    return None


def bahnen_json(stem, datei=None):
    """Extrusionsbahnen je Linientyp als Int16 (mm × 20, base64), gzip-komprimiertes JSON."""
    import base64
    import gzip
    import re
    import struct
    import zipfile
    datei = datei or gcode_3mf(stem)
    if not datei:
        return None
    schluessel = (str(datei), datei.stat().st_mtime)
    if schluessel in _bahnen_cache:
        return _bahnen_cache[schluessel]
    z = zipfile.ZipFile(datei)
    name = next(n for n in z.namelist() if re.fullmatch(r'Metadata/plate_\d+\.gcode', n))
    g = z.read(name).decode(errors='ignore')
    zahl = re.compile(r'([XYZE])(-?[\d.]+)')
    x = y = 0.0
    lz = 0.0
    typ = None
    schichten = []   # je Schicht: {typ: [x0,y0,x1,y1,...]}
    akt = None
    letzte = {}      # typ -> (x, y, dx, dy) letzte Bahn zum Zusammenfassen
    for zeile in g.splitlines():
        if zeile.startswith(';'):
            if zeile.startswith('; Z_HEIGHT:'):
                lz = float(zeile[11:])
                akt = {}
                schichten.append((lz, akt))
                letzte = {}
            elif zeile.startswith('; FEATURE:'):
                f = zeile[10:].strip()
                typ = f if f in LINIENTYPEN else None
            continue
        if not (zeile.startswith('G1 ') or zeile.startswith('G2 ') or zeile.startswith('G3 ')):
            continue
        w = dict(zahl.findall(zeile.split(';')[0]))
        nx, ny = float(w.get('X', x)), float(w.get('Y', y))
        e = float(w.get('E', 0))
        if akt is not None and typ and e > 0 and (nx != x or ny != y):
            dx, dy = nx - x, ny - y
            liste = akt.setdefault(typ, [])
            v = letzte.get(typ)
            if v and v[0] == x and v[1] == y and liste:
                # fast gerade weiter: letzte Bahn verlängern statt neue anlegen
                pdx, pdy = v[2], v[3]
                kreuz = abs(pdx * dy - pdy * dx)
                ln = (dx * dx + dy * dy) ** .5 * (pdx * pdx + pdy * pdy) ** .5
                if ln and kreuz / ln < 0.03 and pdx * dx + pdy * dy > 0:
                    liste[-2], liste[-1] = nx, ny
                    letzte[typ] = (nx, ny, nx - liste[-4], ny - liste[-3])
                    x, y = nx, ny
                    continue
            liste += [x, y, nx, ny]
            letzte[typ] = (nx, ny, dx, dy)
        x, y = nx, ny
    gesamt = sum(len(l) // 4 for _, d in schichten for l in d.values())
    # zu viele Bahnen: Support/Außenwand-Schichten ausdünnen (jede k-te Schicht), Oberflächen behalten
    k = max(1, -(-gesamt // BAHNEN_MAX))
    puffer = {}
    for i, (lz, d) in enumerate(schichten):
        for typ, l in d.items():
            if k > 1 and i % k and typ not in ('Top surface', 'Bottom surface', 'Bridge', 'Overhang wall'):
                continue
            b = puffer.setdefault(LINIENTYPEN[typ][0], bytearray())
            q = round(lz * 20)
            for j in range(0, len(l), 4):
                b += struct.pack('<6h', round(l[j] * 20), round(l[j + 1] * 20), q,
                                 round(l[j + 2] * 20), round(l[j + 3] * 20), q)
    farben = {v[0]: v[1] for v in LINIENTYPEN.values()}
    daten = {'skala': 20, 'jede_schicht': k, 'hoehe': schichten[-1][0] if schichten else 0,
             'typen': [{'name': n, 'farbe': farben[n], 'daten': base64.b64encode(bytes(b)).decode()}
                       for n, b in puffer.items()]}
    roh = gzip.compress(json.dumps(daten).encode(), 6)
    if len(_bahnen_cache) > 20:
        _bahnen_cache.clear()
    _bahnen_cache[schluessel] = roh
    return roh


# ---------------------------------------------------------------- Ablauf

def ereignis(art, bilder=None, daten=None):
    """Alles, was zu einer Entscheidung führt, als Ordner ablegen (Trainingsdaten für eine spätere Erkennung):
    data/ereignisse/<Tag>/<Uhrzeit>_<drucker>_<art>/ mit Bildern + meta.json (Druckerwerte, Zustand, Einstellungen)."""
    try:
        p = aktuell()
        cfg = lade_cfg()
        st = drucker.status
        ordner = DATEN / 'ereignisse' / time.strftime('%Y-%m-%d') / (time.strftime('%H%M%S_') + p.id + '_' + art)
        ordner.mkdir(parents=True, exist_ok=True)
        for name, roh in (bilder or {}).items():
            if roh:
                (ordner / name).write_bytes(roh)
        meta = {'zeit': time.strftime('%Y-%m-%d %H:%M:%S'), 'art': art, 'drucker_id': p.id, 'drucker_name': p.name,
                'job': zustand.get('job'), 'phase': zustand.get('phase'), 'modus': zustand.get('modus'),
                'drucker': {k: st.get(k) for k in ('gcode_state', 'mc_percent', 'layer_num', 'total_layer_num',
                                                   'bed_temper', 'nozzle_temper', 'print_error', 'mc_print_stage')},
                'zustand': {k: zustand.get(k) for k in ('hoehe', 'hoehe_rest', 'kuehl_text', 'raeumen_nach', 'pruefung')},
                'einstellungen': {k: cfg.get(k) for k in ('schwelle', 'belegt_ab', 'bereich', 'schiebe_z', 'schiebe_f',
                                                          'schiebe_strom', 'spur_abstand', 'kuehl_temp', 'kuehlen_min',
                                                          'foto_z', 'foto_stufen', 'bereiche', 'farb_schwelle', 'hell_ab')}}
        meta.update(daten or {})
        (ordner / 'meta.json').write_text(json.dumps(meta, ensure_ascii=False, indent=1))
        setze(letztes_ereignis=str(ordner.relative_to(DATEN)))
        return ordner
    except Exception as e:
        log('Ereignis %s nicht gespeichert: %s' % (art, e))


def bett_pruefen(art):
    with aktuell().pruef_sperre:
        return _bett_pruefen(art)


def _bett_pruefen(art):
    cfg = lade_cfg()
    z = foto_stufe(cfg)
    ref = referenz_pfad(z)
    if not ref.exists():
        return None, None, 'Kein Referenzbild: Bett leer machen und „Referenzbild aufnehmen“ drücken.'
    if drucker.zustand() not in ('RUNNING', 'PREPARE', 'PAUSE', 'SLICING'):
        # Bett auf Fotohöhe hoch; Düse hinten links über dem Schacht, mind. 10 mm über der Teilhöhe
        ziel = max(z, (teil_hoehe() or 0) + 10)
        drucker.gcode('G90\nG1 X%.1f Y%.1f F12000\nG1 Z%.1f F900\nM400' % (cfg['park_x'], cfg['park_y'], ziel))
        time.sleep(15)
    drucker.licht(True)
    time.sleep(4)
    jpeg = kamerabild(0)
    bereich = (cfg.get('bereiche') or {}).get(str(z)) or cfg['bereich']
    anteil, diff = dd.vergleich(jpeg, cfg, ref=str(ref), bereich=bereich)
    belegt = anteil > cfg['belegt_ab']
    dd.protokoll(art, jpeg, anteil, belegt, diff, zustand.get('job') or '', ordner=str(aktuell().ordner / 'bilder'))
    setze(pruefung=round(anteil * 100, 2))
    ereignis('pruefung_' + art, {'bild.jpg': jpeg, 'diff.png': diff},
             dict({'anteil': anteil, 'entscheidung': 'belegt' if belegt else 'leer', 'foto_stufe': z,
                   'referenz': ref.name, 'bereich': bereich}, **getattr(dd.vergleich, 'letzte', {})))
    return belegt, jpeg, ''


def sicher_schieben(hoehe, art, spur_abstand=None):
    """Abschieben außerhalb einer Druckdatei (nach FINISH, nach Abbruch). Immer erst ALLES referenzieren:
    X/Y homen, dann Z hinten über der Stahlkante homen (Y 253, hinter jedem Teil; Bambus Standard-Homing in der
    Bettmitte würde auf ein liegendes Teil fahren). Danach Spuren bei Z = schiebe_z über dem Bett."""
    import tempfile
    cfg = lade_cfg()
    if spur_abstand:
        cfg['spur_abstand'] = spur_abstand
    box = (cfg['x_min'], 0, cfg['x_max'], cfg['y_start_max'] - cfg['kopf_vorn'] - 5)
    hoehe = max(hoehe or 100, 5)
    gcode = ('M106 P1 S0\nM106 P2 S0\nM106 P3 S0\nM17 X1.2 Y1.2 Z0.75\nM104 S0\nM140 S0\nG90\n'
             'G28 X ; X und Y referenzieren\n'
             'G1 X135 Y253 F12000 ; hinten über die Stahlkante, weg von allen Teilen\n'
             'G28 Z P0 T300 ; Z referenzieren wie im Startskript\n'
             + ('G1 Z%.0f F900 ; Bett ganz runter: FarmLoop-Heber biegt die Platte seitlich hoch, Teile lösen sich\n'
                'M400\nG4 S3\n' % cfg['heber_z'] if cfg.get('heber_z') else '')
             + dd.schiebe_gcode(box, hoehe, cfg, kuehlen=False).replace(dd.MARKE, ';'))
    n = len(dd.spuren(box[0], box[2], cfg))
    dauer = 90 + n * (2 * (hoehe + 5) / 15 + 35) + (40 if cfg.get('heber_z') else 0)   # je Spur: Z hoch/runter, 12 s schieben, ~15 s X/Y homen
    # als eigene kleine Druckdatei starten (wie der erfolgreiche Test 01.12.), nicht per gcode_line
    tmp = Path(tempfile.mkdtemp())
    name = 'dw-nachschieben.gcode.3mf' if art == 'Nachschieben' else 'dw-abschieben.gcode.3mf'
    try:
        dd.nur_schieben_datei(str(tmp / name), gcode)
        dd.hochladen(str(tmp / name), cfg)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    aktuell().aufnahme.start('nachschieben' if art == 'Nachschieben' else 'abraeumen', job=zustand.get('job'),
                             auf_bett=[e['name'] for e in auf_bett()], hoehe=hoehe,
                             bett_C=drucker.status.get('bed_temper'))
    drucker.starten(name, False, leveln=False)
    log('%s: Datei gestartet, Z wird hinten gehomt, %d Spuren bei Z %.1f, Kopf frei bei Z %.1f, ca. %d s'
        % (art, n, cfg['schiebe_z'], hoehe + 5, dauer))
    gesehen, ende = False, time.time() + dauer + 600
    while time.time() < ende:
        time.sleep(5)
        gs = drucker.zustand()
        if gs in ('RUNNING', 'PREPARE'):
            gesehen = True
        elif gesehen and gs in ('FINISH', 'FAILED', 'IDLE'):
            log('%s: fertig (%s)' % (art, gs))
            aktuell().aufnahme.stop()
            return gcode, n, gs == 'FINISH'
        elif not gesehen and time.time() > ende - dauer - 480:
            break   # 2 min nach dem Start nie RUNNING gesehen
    log('%s: Drucker hat die Schiebedatei nicht (fertig) ausgeführt, Zustand %s' % (art, drucker.zustand()))
    aktuell().aufnahme.stop()
    return gcode, n, False


def abraeumen_starten(nach, grund):
    """Phase raeumt: Lüfter voll, warten bis Bett kalt, dann abschieben (siehe schritt).
    nach: verworfen | erledigt (Druckwart allein, Jobhöhe) oder bett (Alex' Knopf „Abschieben“, Höhe aus auf_bett)."""
    drucker.gcode('M104 S0\nM140 S0\nM106 P1 S255\nM106 P2 S255\nM106 P3 S255 ; alle Lüfter: Bett schneller kalt')
    hoehe = None if nach == 'bett' else (zustand.get('hoehe_rest') or zustand.get('hoehe'))
    if hoehe and drucker.zustand() not in ('RUNNING', 'PREPARE', 'PAUSE'):
        # Bett zum Kühlen hoch (unten erreicht kein Lüfter die Platte); Düse hinten über dem Schacht, 10 mm über Teilhöhe
        cfg = lade_cfg()
        drucker.gcode('G90\nG1 X%.1f Y%.1f F12000\nG1 Z%.1f F900' % (cfg['park_x'], cfg['park_y'], min(hoehe + 10, 250)))
    kw = {} if nach == 'bett' else {'raeumen_zurueck': None}
    setze(phase='raeumt', raeumen_nach=nach, raeumen_seit=time.time(), abbruch_bis=None,
          meldung='Lüfter laufen, warte auf kaltes Bett …', **kw)
    log('Abräumen gestartet (%s)' % grund)


def zurueck_phase():
    """Phase nach Alex' „Abschieben“: zurück zum gestoppten Job (fehler), sonst bereit. Unter p.sperre aufrufen."""
    return 'fehler' if zustand.get('raeumen_zurueck') == 'fehler' and zustand.get('job') else 'bereit'


def vor_start_pruefen():
    """Kamera vor dem Start, wenn nur „Bett ungeprüft“ auf dem Bett steht. True = Bett leer, Start frei."""
    try:
        belegt, jpeg, warum = bett_pruefen('vor_start')
    except Exception as e:
        log('Bettprüfung vor dem Start fehlgeschlagen (%s), nächster Versuch gleich' % e)
        time.sleep(30)
        return False
    if belegt is False:
        bett_leeren()
        log('Bett leer (%.2f %%): Start frei' % zustand['pruefung'])
        return True
    grund = warum or 'Kamera: %.1f %% verändert' % zustand['pruefung']
    liste = [dict(e, selbst=False, name='Unbekanntes auf dem Bett', grund=grund) if e['art'] == 'unbekannt' else e
             for e in auf_bett()] or [bett_eintrag('unbekannt', 'Unbekanntes auf dem Bett', grund=grund)]
    setze(auf_bett=liste)
    log('Vor dem Start: ' + grund)
    push('Druckwart: Bett nicht leer – kein Start', grund + '. Auf der Seite: Abschieben oder „Ist weg“.', jpeg)
    return False


def startbereit():
    return zustand['modus'] == 'auto' and zustand['phase'] == 'bereit' and drucker.zustand() in STEHT


def naechsten_starten():
    import re
    import tempfile
    import zipfile
    p_ort = aktuell()

    def kandidaten():
        return [j for j in jobliste(eingelegt(p_ort)) if j['auto'] and j['wunsch'] in ('', p_ort.id)]

    if not kandidaten():             # nichts zu drucken: auch nicht prüfen
        return
    liste = auf_bett()
    if bett_blockiert(liste):        # etwas liegt drauf: nichts bewegen, nicht starten (15.1)
        neu = [e for e in liste if e['art'] == 'fremd' and not e.get('gemeldet')]
        if neu:
            setze(auf_bett=[dict(e, gemeldet=True) if e['art'] == 'fremd' else e for e in liste])
            push('Druckwart: fremder Job fertig – Bett prüfen',
                 '„%s“ kam nicht vom Druckwart. Queue-Jobs starten erst, wenn das Bett leer ist (Abschieben, „Ist weg“ '
                 'oder Kamera).' % neu[0].get('quelle'), prio='default')
        return
    if liste:                        # nur „Bett ungeprüft“: Kamera prüft selbst
        if not vor_start_pruefen() or not startbereit():
            return
    with start_sperre:   # der andere Drucker soll nicht gleichzeitig denselben Job greifen
        pull(True)
        k = kandidaten()
        if not k or not startbereit() or zustand.get('auf_bett'):
            return
        j = k[0]
        s, p = job_pfad(j['job'], ['offen'])
        if not p:
            return
        meta, _ = dq.parse(p)
        datei = REPO / meta['auto']
        brim = dd.brim_pruefen(str(datei))
        if brim:      # Alex 04.12.: kein einziger Brim geht an einen Drucker
            with git_sperre:
                dq.set_field(p, 'auto', 'nein – Brim im G-Code (%s). Aus der Projekt-3MF neu vorbereiten' % brim)
                commit('Brim-Sperre %s' % j['job'])
            log('Brim-Sperre: %s nicht gestartet (%s)' % (j['job'], brim))
            push('Druckwart: Job mit Brim gesperrt', '%s: %s. Neu vorbereiten.' % (j['titel'], brim), prio='default')
            return
        cfg = lade_cfg()
        name = ('dw-' + j['job'])[:60] + '.gcode.3mf'
        log('Starte %s: hochladen' % j['job'])
        setze(startet=j['job'], startet_titel=j['titel'], start_abbruch=False)
        tmp = Path(tempfile.mkdtemp()) / name
        try:
            if schieben_aus():
                if not ohne_schiebeblock(datei, tmp):
                    raise RuntimeError('Schiebeblock ließ sich nicht entfernen (Schieben ist aus)')
                log('Schieben ist aus: lade %s ohne Kühl-/Schiebeblock hoch' % j['job'])
            else:
                shutil.copy(datei, tmp)
            dd.hochladen(str(tmp), cfg)
        except Exception as e:
            setze(phase='fehler', meldung='Hochladen fehlgeschlagen: %s' % e, startet=None, startet_titel=None)
            push('Druckwart: Hochladen fehlgeschlagen', str(e))
            return
        finally:
            shutil.rmtree(tmp.parent, ignore_errors=True)
        hoehe, platte = None, 'Metadata/plate_1.gcode'
        try:
            zz = zipfile.ZipFile(datei)
            platte = next(n for n in zz.namelist() if re.fullmatch(r'Metadata/plate_\d+\.gcode', n))
            g = zz.read(platte)[:4000].decode(errors='ignore')
            hoehe = float(re.search(r'max_z_height: ([\d.]+)', g).group(1))
        except Exception:
            pass
        # Prüfen + Starten + Phase setzen unter der Platz-Sperre: „Start abbrechen“ (gleiche Sperre) sieht entweder
        # noch „startet“ und verhindert den Start, oder schon Phase druckt und bricht den Druck ab
        with p_ort.sperre:
            if zustand.get('start_abbruch') or not startbereit() or zustand.get('auf_bett'):
                log('Start abgebrochen: %s bleibt in der Warteschlange' % j['job'])
                setze(startet=None, startet_titel=None, start_abbruch=False)
                return
            drucker.starten(name, cfg['use_ams'], leveln=bool(cfg.get('bett_leveln')), platte=platte)
            setze(phase='druckt', job=j['job'], hoehe=hoehe, gestartet=time.time(), lief=False, fertig_100=None,
                  meldung='', startet=None, startet_titel=None, abgebrochen=False, abbruch_bis=None, bett_meldung='',
                  aus_gestoppt=False, aus_seit=None)
        with git_sperre:      # job_abschliessen findet den Job auch noch in offen/
            dq.set_field(p, 'drucker', '%s (Druckwart)' % p_ort.name)
            dq.move(p, 'druckt')
            commit('start %s auf %s' % (j['job'], p_ort.name))
    log('Gestartet: %s' % j['titel'])


def darf_schieben():
    """Abschieben auf Ansage erlaubt? Bei „Schieben aus“ nur an Druckern mit FarmLoop-Heber (heber_z, 04.12. unten)."""
    return not schieben_aus() or bool(lade_cfg().get('heber_z'))


def schieben_aus():
    """Schalter in data/config.json („schieben_aus“: true, Alex 03.12.: bis die FarmLoop-Hardware sitzt). Dann druckt
    der Drucker ohne Kühl-/Schiebeblock, das Teil bleibt liegen, Alex nimmt es ab und meldet „Ist weg“."""
    return bool(lade_cfg().get('schieben_aus'))


def ohne_schiebeblock(quelle, ziel):
    """Kopie der Druckdatei ohne den dauerdruck-Block (Kühlen + Abschieben), Prüfsumme neu. Heizungen/Lüfter aus."""
    import hashlib
    import zipfile
    with zipfile.ZipFile(quelle) as zin, zipfile.ZipFile(ziel, 'w', zipfile.ZIP_DEFLATED) as zout:
        neu = {}
        for it in zin.infolist():
            if re.fullmatch(r'Metadata/plate_\d+\.gcode', it.filename):
                g = zin.read(it).decode(errors='surrogateescape')
                g2 = re.sub(r'(?ms)^' + re.escape(dd.MARKE_START) + r'.*?^' + re.escape(dd.MARKE_ENDE) + r'[^\n]*\n',
                            '; dauerdruck: Schieben aus (Druckwart), Teil bleibt liegen\n'
                            'M104 S0\nM140 S0\nM106 P1 S0\nM106 P2 S0\nM106 P3 S0\n', g)
                neu[it.filename] = g2.encode(errors='surrogateescape')
        for it in zin.infolist():
            if it.filename in neu:
                zout.writestr(it, neu[it.filename])
            elif it.filename.endswith('.gcode.md5') and it.filename[:-4] in neu:
                zout.writestr(it, hashlib.md5(neu[it.filename[:-4]]).hexdigest().upper())
            else:
                zout.writestr(it, zin.read(it))
    return all(not re.search(rb'(?m)^' + re.escape(dd.MARKE_START.encode()), v) for v in neu.values())


def kuehl_verfolgen():
    """Ab der letzten Schicht alle 30 s die Betttemperatur mitschreiben (Kühlen + Abschieben laufen im End-G-Code)."""
    st = drucker.status
    # Teil fertig = letzte Schicht erreicht. Nicht 100 %: der Abschiebeblock (Kühlen, Schieben) zählt mit, 100 % kommt
    # erst ganz am Ende (02.12. Träger: Schicht 473/473 bei 86 %)
    teil_fertig = bool(st.get('total_layer_num')) and (st.get('layer_num') or 0) >= st['total_layer_num']
    bett = st.get('bed_temper')
    jetzt = time.time()
    if not teil_fertig:
        if not zustand.get('unter_100') or zustand.get('fertig_100'):
            setze(unter_100=True, fertig_100=None, kuehl=[])
        return
    if not zustand.get('unter_100'):
        return
    if not zustand['fertig_100']:
        setze(fertig_100=jetzt, kuehl=[[0, bett]], video_druck=False)
        log('Letzte Schicht fertig: Kühlen beginnt, Bett %.1f °C' % (bett or 0))
        try:
            ereignis('fertig_gedruckt', {'bild.jpg': kamerabild(0)}, {'bett_C': bett})
        except Exception as e:
            log('Foto bei 100 %% fehlgeschlagen: %s' % e)
        return
    t = round(jetzt - zustand['fertig_100'])
    cfg = lade_cfg()
    a = aktuell().aufnahme
    if not a.laeuft and not zustand.get('video_druck') and not schieben_aus() and (
            (bett is not None and bett <= (cfg.get('kuehl_temp') or 28) + 1)
            or t >= (cfg['kuehlen_min'] - 1) * 60 or zustand.get('sofort')):
        setze(video_druck=True)    # Druckdatei kühlt gleich fertig und schiebt: Video ab jetzt
        a.start('druck', job=zustand.get('job'), hoehe=zustand.get('hoehe'), bett_C=bett)
    if bett is not None and t - (zustand['kuehl'][-1][0] if zustand['kuehl'] else -99) >= 30:
        setze(kuehl=zustand['kuehl'] + [[t, round(bett, 1)]])


def kuehl_auswerten():
    """Hat der Drucker vor dem Schieben auf Bett ≤ kuehl_temp gewartet (M190) oder nur die feste Zeit?"""
    if not zustand.get('fertig_100'):
        return
    cfg = lade_cfg()
    ziel, fest = cfg.get('kuehl_temp') or 28, cfg['kuehlen_min']
    ende = (time.time() - zustand['fertig_100']) / 60
    kurve = [(t / 60, b) for t, b in zustand.get('kuehl') or [] if b is not None]
    if not kurve:
        return

    def bei(minute):
        return min(kurve, key=lambda k: abs(k[0] - minute))[1]
    b100, bfest, bende = kurve[0][1], bei(fest + 1), kurve[-1][1]
    t_ziel = next((t for t, b in kurve if b <= ziel + 0.5), None)
    if bfest <= ziel + 0.5:
        urteil = 'nicht unterscheidbar (Bett nach %d min schon %.1f °C)' % (fest + 1, bfest)
    elif t_ziel is None or t_ziel > ende:
        urteil = 'NUR FESTE ZEIT: geschoben bei ca. %.1f °C, M190 hat nicht gewartet' % bende
    else:
        urteil = 'M190 HAT GEWARTET: %d °C nach %.1f min erreicht' % (ziel, t_ziel)
    text = '%s; 100 %%→Ende %.1f min, Bett %.1f → %.1f (nach %d min) → %.1f °C' % (
        urteil, ende, b100, bfest, fest + 1, bende)
    setze(kuehl_text=text)
    log('Kühlen: ' + text)
    datei = DATEN / 'kuehlen.csv'
    neu = not datei.exists()
    with open(datei, 'a') as f:
        if neu:
            f.write('zeit;drucker;job;bett_100;bett_nach_fest;ziel_erreicht_min;ende_min;bett_ende;urteil;kurve_s_C\n')
        f.write('%s;%s;%s;%s;%s;%s;%.1f;%s;%s;%s\n' % (
            time.strftime('%Y-%m-%d %H:%M'), aktuell().id, zustand.get('job'), b100, bfest,
            '' if t_ziel is None else '%.1f' % t_ziel, ende, bende, urteil,
            ' '.join('%d:%s' % (t, b) for t, b in zustand.get('kuehl') or [])))


def warteposition(z, gs):
    """Alex 04.12.: Wartet der Drucker untätig, steht das Bett nach Druckende/Fehler ganz unten, wo der FarmLoop-Bieger
    die Platte anhebt. Nach 60 s Ruhe einmal auf warte_z (≈ 5 cm über dem Boden) hochfahren, wenn nichts Höheres drauf liegt.
    Zustand nur im Speicher. Gefahren wird nur, wenn in dieser Verbindung schon eine Datei lief (Z referenziert)."""
    p = aktuell()
    if gs in LAUFEND:
        p.lief_um = time.time()
    if z not in ('bereit', 'fehler') or gs not in ('IDLE', 'FINISH', 'FAILED'):
        p.ruhe_seit, p.geparkt = None, False
        return
    if not getattr(p, 'ruhe_seit', None):
        p.ruhe_seit, p.geparkt = time.time(), False
        return
    if p.geparkt or time.time() - p.ruhe_seit < 60:
        return
    if not getattr(p, 'lief_um', None) or p.lief_um < (drucker.seit or 0):
        return                            # seit dem Verbinden lief nichts: Z evtl. nicht referenziert, nicht fahren
    wz, h = lade_cfg().get('warte_z') or 0, teil_hoehe()
    if not wz or (h is None and auf_bett()) or (h or 0) + 10 > wz or p.pruef_sperre.locked():
        return                            # aus, Höhe unbekannt, Teil zu hoch oder Kamerafahrt läuft: später erneut
    p.geparkt = True
    drucker.gcode('G90\nG1 Z%.1f F900' % wz)
    log('Bett auf Wartehöhe Z %.0f' % wz)


def schritt():
    pull()
    z = zustand['phase']
    gs = drucker.zustand()
    a = aktuell().aufnahme
    if a.laeuft and ((a.art == 'druck' and (z != 'druckt' or gs not in LAUFEND))
                     or (a.art != 'druck' and z not in ('raeumt', 'pruefe'))):
        a.stop()
    if gs == 'OFFLINE':
        aktuell().ruhe_seit, aktuell().lief_um = None, None
        return
    warteposition(z, gs)
    if z == 'belegt':                 # alter Zustand (vor KONZEPT 15): in auf_bett überführen
        if zustand.get('job'):
            teil_blieb_liegen()
        else:
            bett_dazu(bett_eintrag('unbekannt', 'Unbekanntes auf dem Bett', grund=zustand.get('meldung') or ''))
        setze(phase='bereit', meldung='', raeumen_nach=None)
        return
    if z == 'bereit':
        name = drucker.status.get('subtask_name') or ''
        fremde = [e.get('quelle') for e in auf_bett() if e['art'] == 'fremd']
        if gs in LAUFEND:
            if not eigener_name(name):
                n = name or 'unbekannt'
                if n not in fremde:
                    bett_dazu(bett_eintrag('fremd', 'Fremdes Teil: %s' % n, quelle=n))
                    setze(fremd_ok=None)
                    log('Fremder Job läuft: %s. Kein Queue-Start, bis das Bett leer ist.' % n)
            return                    # es läuft etwas: nicht starten
        if gs in STEHT and name and not eigener_name(name) and name != zustand.get('fremd_ok') and name not in fremde:
            bett_dazu(bett_eintrag('fremd', 'Fremdes Teil: %s' % name, quelle=name))
            log('Fremder Job war da: %s. Bett ungeprüft.' % name)
        if zustand['modus'] == 'auto' and gs in STEHT:
            naechsten_starten()
    elif z == 'fehler':
        # „Druck abbrechen“: Stop wiederholen, falls der Drucker den Startbefehl erst nach dem ersten Stop annahm
        if (zustand.get('abbruch_bis') and time.time() < zustand['abbruch_bis'] and gs in LAUFEND
                and drucker.status.get('subtask_name') == zustand.get('abbruch_name')):
            drucker.stop()
    elif z == 'druckt':
        if gs in ('RUNNING', 'PREPARE', 'PAUSE'):
            if not zustand['lief']:
                setze(lief=True)
            kuehl_verfolgen()
            st = drucker.status
            if (st.get('layer_num') or 0) > (zustand.get('max_schicht') or 0):
                setze(max_schicht=st['layer_num'])   # höchste Schicht: IDLE kann den Zähler auf 0 setzen
            fertig_aus = (gs == 'RUNNING' and schieben_aus() and zustand.get('fertig_100') and st.get('total_layer_num')
                          and (st.get('layer_num') or 0) >= st['total_layer_num'] and st.get('nozzle_target_temper') == 0)
            if zustand.get('aus_gestoppt'):
                if gs == 'RUNNING' and time.time() - (zustand.get('aus_seit') or 0) > 15:
                    setze(aus_seit=time.time())       # Stop kam nicht an: wiederholen
                    drucker.stop()
            elif fertig_aus:
                # Datei hat noch den Schiebeblock (vor dem Abschalten hochgeladen): Teil ist fertig, Düse aus → stoppen.
                # Erst wenn das zwei Schritte (≥ 8 s) lang so ist (Delta-Berichte nach einer Pause)
                if not zustand.get('aus_seit'):
                    setze(aus_seit=time.time())
                elif time.time() - zustand['aus_seit'] >= 8:
                    setze(aus_gestoppt=True, aus_seit=time.time())
                    log('Schieben ist aus: Teil fertig, stoppe vor dem Kühl-/Schiebeblock')
                    drucker.stop()
            elif zustand.get('aus_seit'):
                setze(aus_seit=None)
            if gs == 'PAUSE' and not zustand.get('pause_gemeldet'):
                setze(pause_gemeldet=True)
                push('Druckwart: Drucker pausiert', 'Fehler %s bei %s' % (drucker.status.get('print_error'),
                                                                           zustand['job']))
            elif gs != 'PAUSE' and zustand.get('pause_gemeldet'):
                setze(pause_gemeldet=False)
        elif zustand['lief'] and (schieben_aus() and (gs == 'FINISH' or (gs in ('FAILED', 'IDLE') and zustand.get('aus_gestoppt')))):
            ereignis('druckende', None, {'schieben_aus': True})
            text = 'Schieben ist aus: Teil abnehmen, dann „Ist weg“ drücken.'
            teil_blieb_liegen(versuche=0)
            setze(phase='bereit', meldung='', bett_meldung=text, aus_gestoppt=False)
            push('Druckwart: fertig, bitte abnehmen', '%s ist fertig. %s' % (titel_von(zustand.get('zuletzt')), text),
                 kamerabild(0), prio='default')
        elif zustand['lief'] and gs == 'FINISH':
            kuehl_auswerten()
            ereignis('druckende', None, {'kuehlverlauf_s_C': zustand.get('kuehl'), 'kuehl_text': zustand.get('kuehl_text')})
            setze(phase='pruefe')
        elif zustand['lief'] and gs in ('FAILED', 'IDLE') and zustand.get('sofort'):
            # Alex: „Jetzt abschieben“ – Druck war fertig, Kühlen abgebrochen: sofort sicher abschieben
            kuehl_auswerten()
            setze(phase='raeumt', raeumen_nach='erledigt', raeumen_seit=time.time(),
                  meldung='Abschieben erzwungen: schiebe jetzt ab (ohne weiter zu kühlen) …')
        elif zustand['lief'] and gs in ('FAILED', 'IDLE'):
            fehler = drucker.status.get('print_error')
            st = drucker.status
            schicht = max(st.get('layer_num') or 0, zustand.get('max_schicht') or 0)
            if schicht == 0:
                setze(hoehe_rest=0)               # Startphase (Heizen, Referenzfahrt, Leveln): nichts gedruckt
            elif zustand.get('hoehe') and st.get('total_layer_num') and st.get('layer_num') is not None:
                # gedruckte Höhe aus der Schicht (+2 mm Reserve, Schichten sind nicht ganz gleich hoch)
                setze(hoehe_rest=round(min(zustand['hoehe'],
                                           zustand['hoehe'] * schicht / st['total_layer_num'] + 2), 1))
            setze(stopp_schicht=schicht, stopp_schichten=st.get('total_layer_num'),
                  stopp_um=time.strftime('%H:%M'), stopp_grund='%s, Fehler %s' % (gs, fehler))
            ereignis('fehlschlag', {'jetzt.jpg': kamerabild(0)}, {'zustand_drucker': gs, 'fehler': fehler,
                                                                 'hoehe_rest': zustand.get('hoehe_rest')})
            cfg = lade_cfg()
            rest = zustand.get('hoehe_rest')
            if rest is not None and rest >= cfg.get('min_hoehe_abbruch', 10) and zustand['modus'] == 'auto' \
                    and not schieben_aus():
                # unbeaufsichtigt: selbst abräumen, Job bei leerem Bett verwerfen (unverändert, 15.2)
                abraeumen_starten('verworfen', 'Druck endete mit %s, Fehler %s' % (gs, fehler))
                push('Druckwart: Druck fehlgeschlagen, räume ab',
                     '%s: %s (Fehler %s). Bett kühlt, dann schiebe ich die Reste ab; der Job wird verworfen.'
                     % (zustand['job'], gs, fehler), prio='default')
            else:
                if schicht == 0:
                    text = 'Abbruch in der Startphase, noch nichts gedruckt: %s.' % fehler_text(fehler)
                else:
                    text = 'Druck endete mit %s (%s) bei ca. %s mm.' % (gs, fehler_text(fehler),
                                                                       '?' if rest is None else '%.1f' % rest)
                setze(phase='fehler', meldung=text)
                rest_aufs_bett()
                push('Druckwart: Druck gestoppt', '%s: %s' % (titel_von(zustand['job']), text), kamerabild(0))
        elif not zustand['lief'] and time.time() - (zustand['gestartet'] or 0) > 600:
            setze(phase='fehler', meldung='Drucker hat den Job nach 10 min nicht angenommen (Zustand %s). '
                                          'SD-Karte drin? LAN-only + Entwicklermodus an?' % gs)
            push('Druckwart: Start klappt nicht', zustand['meldung'])
    elif z == 'raeumt':
        cfg = lade_cfg()
        ziel = cfg.get('kuehl_temp') or 28
        bett = drucker.status.get('bed_temper')
        if not zustand.get('sofort') and (bett is None or (bett > ziel + 0.5 and time.time() - (zustand.get('raeumen_seit') or 0) < 3600)):
            if bett is not None:
                setze(meldung='Lüfter laufen, warte bis das Bett %d °C hat (jetzt %.1f °C), dann schiebe ich ab.'
                      % (ziel, bett))
            return
        nach = zustand.get('raeumen_nach')
        zurueck = 'fehler' if zustand.get('raeumen_zurueck') == 'fehler' and zustand.get('job') else 'bereit'
        if nach == 'bett':            # Alex' Knopf: Höhenregeln aus, Höhe aus auf_bett (15.3)
            hoehe = bett_hoehe()
        else:
            abbruch = nach == 'verworfen'
            hoehe = zustand.get('hoehe_rest') if abbruch else (zustand.get('hoehe_rest') or zustand.get('hoehe'))
            grenze = cfg.get('min_hoehe_abbruch', 10) if abbruch else cfg.get('min_hoehe', 5)
            if hoehe is None or hoehe < grenze:
                text = ('Reste %s hoch (Grenze %d mm): zu flach, um selbst abzuschieben.'
                        % ('unbekannt' if hoehe is None else 'ca. %.1f mm' % hoehe, grenze))
                ereignis('abraeumen_zu_flach', {'jetzt.jpg': kamerabild(0)}, {'hoehe': hoehe})
                if abbruch:
                    rest_aufs_bett()
                    setze(phase='fehler', meldung=text, raeumen_nach=None)
                else:
                    teil_blieb_liegen(versuche=0)
                    setze(phase='bereit', meldung='', raeumen_nach=None, bett_meldung=text)
                push('Druckwart: bitte selbst abräumen', text, kamerabild(0))
                return
        if not darf_schieben() or (schieben_aus() and nach != 'bett'):
            text = 'Schieben ist aus: bitte von Hand abräumen, dann „Ist weg“.'
            if nach == 'verworfen':
                rest_aufs_bett()
                setze(phase='fehler', meldung=text, raeumen_nach=None)
            elif nach == 'erledigt':
                teil_blieb_liegen(versuche=0)
                setze(phase='bereit', meldung='', raeumen_nach=None, bett_meldung=text)
            else:
                with aktuell().sperre:
                    setze(phase=zurueck_phase(), meldung='', raeumen_nach=None, raeumen_zurueck=None, bett_meldung=text)
            return
        log('Abschieben startet bei Bett %.1f °C, Freifahrt %.0f mm%s'
            % (bett or 0, hoehe, ' (erzwungen)' if zustand.get('sofort') else ''))
        setze(sofort=False, meldung='Schiebt ab …', schieben_gestoppt=False)
        vor = kamerabild(0)
        gcode, n, ok = sicher_schieben(hoehe, 'Abräumen', spur_abstand=10)
        ereignis('abraeumen', {'vorher.jpg': vor}, {'gcode': gcode, 'spuren': n, 'hoehe': hoehe, 'ausgefuehrt': ok,
                                                   'nach': nach, 'auf_bett': auf_bett(),
                                                   'kuehlverlauf': zustand.get('kuehl')})
        belegt, jpeg, warum = bett_pruefen('abraeumen')
        nach = zustand.get('raeumen_nach')
        if belegt is False:
            log('Abgeschoben, Bett leer (%.2f %%)' % zustand['pruefung'])
            for e in auf_bett():
                if e['art'] == 'eigen' and e.get('job'):
                    ergebnis_ergaenzen(e['job'], ', nachgeschoben')
            bett_leeren()
            if nach == 'verworfen':
                job_abschliessen('verworfen: Druck abgebrochen, automatisch abgeräumt', ziel='verworfen')
            elif nach == 'erledigt':
                job_abschliessen('gedruckt %s, automatisch abgeräumt' % time.strftime('%d.%m. %H:%M'))
            with aktuell().sperre:      # Job-Knöpfe können parallel laufen: Ziel erst jetzt unter der Sperre bestimmen
                setze(phase=zurueck_phase() if nach == 'bett' else 'bereit', meldung='', raeumen_nach=None,
                      raeumen_zurueck=None)
            push('Druckwart: abgeschoben, Bett ist leer',
                 'Es geht weiter.' if zustand['modus'] == 'auto' and zustand['phase'] == 'bereit' else 'Bett ist leer.',
                 jpeg, prio='default')
        else:
            text = 'Abschieben von dir abgebrochen. Bett bitte selbst prüfen.' if zustand.get('schieben_gestoppt') else \
                warum or 'Abschieben hat nicht gereicht (%.1f %% verändert). Platte prüfen und gerade einlegen.' \
                % zustand['pruefung']
            if nach == 'bett':
                liste = [dict(e, versuche=(e.get('versuche') or 0) + 1) for e in auf_bett()] or [
                    bett_eintrag('unbekannt', 'Unbekanntes auf dem Bett', grund='Kamera: %.1f %% verändert'
                                 % zustand['pruefung'], versuche=1)]
                with aktuell().sperre:
                    setze(auf_bett=liste, bett_meldung=text, phase=zurueck_phase(), meldung='', raeumen_nach=None,
                          raeumen_zurueck=None)
            elif nach == 'verworfen':
                rest_aufs_bett(versuche=1)
                setze(phase='fehler', meldung=text, bett_meldung=text, raeumen_nach=None)
            else:
                teil_blieb_liegen()
                setze(phase='bereit', meldung='', bett_meldung=text, raeumen_nach=None)
            push('Druckwart: Bett noch belegt', text, jpeg)
    elif z == 'pruefe':
        belegt, jpeg, warum = bett_pruefen('nach_druck')
        if belegt and lade_cfg().get('nachschieben_auto') and not schieben_aus():
            log('Bett belegt (%.2f %%), schiebe nach' % zustand['pruefung'])
            setze(schieben_gestoppt=False)
            vor = kamerabild(0)
            gcode, n, ok = sicher_schieben(zustand.get('hoehe'), 'Nachschieben')
            ereignis('nachschieben', {'vorher.jpg': vor}, {'gcode': gcode, 'spuren': n, 'hoehe': zustand.get('hoehe'),
                                                          'ausgefuehrt': ok})
            belegt, jpeg, warum = bett_pruefen('nach_nachschieben')
        if belegt is False:
            log('Bett leer (%.2f %%)' % zustand['pruefung'])
            job_abschliessen('gedruckt %s, automatisch abgeschoben' % time.strftime('%d.%m. %H:%M'))
            bett_leeren()
            setze(phase='bereit', meldung='')
        else:
            text = 'Nachschieben von dir abgebrochen. Bett bitte selbst prüfen.' if zustand.get('schieben_gestoppt') else \
                warum or ('Nach dem Abschieben liegt noch etwas auf dem Bett (%.1f %% verändert). Oft ist dabei die '
                             'Platte mitgerutscht: Platte prüfen und gerade einlegen. Bitte kurz kommentieren (💬).'
                             % (zustand.get('pruefung') or 0))
            log('Bett belegt (%.2f %%) nach dem Abschieben: Teil bleibt als Eintrag auf dem Bett' % (zustand.get('pruefung') or 0))
            teil_blieb_liegen()
            setze(phase='bereit', meldung='', bett_meldung=text)
            push('Druckwart: Teil liegt noch – Platte verschoben?', text, jpeg)


class Ablauf(threading.Thread):
    def __init__(self, platz):
        super().__init__(daemon=True)
        self.platz = platz

    def run(self):
        _ort.p = self.platz
        while True:
            try:
                schritt()
            except Exception:
                log('Fehler im Ablauf:\n' + traceback.format_exc()[-1500:])
                time.sleep(30)
            time.sleep(5)


# ---------------------------------------------------------------- Aktionen von der Seite

JOB_KNOPF = threading.Lock()


def job_knopf(a):
    """Gestoppten Job nochmal drucken / verwerfen / als fertig ablegen (15.3). Fasst das Bett nicht an."""
    stem, h = zustand['job'], zustand.get('hoehe')
    t = titel_von(stem)
    if a == 'job_nochmal':
        job_abschliessen('Druck gestoppt %s, wieder eingereiht' % time.strftime('%d.%m.'), ziel='offen')
        msg = '%s: wieder in der Warteschlange. Startet, sobald das Bett leer ist.' % t
    elif a == 'job_verwerfen':
        job_abschliessen('verworfen: Druck gestoppt', ziel='verworfen')
        msg = '%s: verworfen' % t
    else:
        job_abschliessen('gedruckt %s (trotz Stopp)' % time.strftime('%d.%m.'))
        setze(auf_bett=[dict(e, art='eigen', name=t, hoehe=h or e.get('hoehe'))
                        if e['art'] == 'rest' and e.get('job') == stem else e for e in auf_bett()])
        msg = '%s: als fertig abgelegt' % t
    with aktuell().sperre:
        if zustand['phase'] == 'fehler':
            setze(phase='bereit', meldung='')
        elif zustand['phase'] == 'raeumt':
            setze(raeumen_zurueck='bereit')
    return msg


def aktion(a, job=None, d=None):
    d = d or {}
    # alte Knöpfe (zwischengespeicherte Seite) auf die getrennten Bett-/Job-Aktionen abbilden (KONZEPT 15.3)
    a = {'fehler_verwerfen': 'job_verwerfen', 'fehler_erledigt': 'job_fertig', 'abraeumen': 'bett_abschieben'}.get(a, a)
    phase = zustand['phase']
    if a in ('frei', 'bett_abschieben', 'bett_weg', 'job_nochmal', 'job_verwerfen', 'job_fertig', 'verwerfen', 'dringend'):
        try:
            jetzt = kamerabild(0) if a in ('frei', 'bett_abschieben', 'bett_weg', 'job_fertig') else None
        except Exception:
            jetzt = None
        ereignis('alex_' + a, {'jetzt.jpg': jetzt}, {'phase_vorher': phase, 'bezug': zustand.get('letztes_ereignis'),
                                                    'job_aktion': job, 'auf_bett': auf_bett(), 'eintrag': d.get('id'),
                                                    'bedeutung': {'frei': 'Alex: Bett ist frei',
                                                                  'bett_abschieben': 'Alex: Bett abschieben',
                                                                  'bett_weg': 'Alex: Teil vom Bett genommen',
                                                                  'job_nochmal': 'Alex: Job nochmal drucken',
                                                                  'job_verwerfen': 'Alex: Job verwerfen',
                                                                  'job_fertig': 'Alex: Job ist fertig'}.get(a, a)})
    gestoppt = bool(zustand.get('job')) and (phase == 'fehler' or (phase == 'raeumt'
                                                                    and zustand.get('raeumen_zurueck') == 'fehler'))
    if a == 'frei':                       # „Bett ist frei“ (nach Neustart; alte Seite)
        if phase in ('druckt', 'pruefe', 'raeumt'):
            return 'Geht gerade nicht (%s)' % phase
        if phase == 'fehler' and zustand.get('job'):
            job_abschliessen('Druck fehlgeschlagen %s, wieder eingereiht' % time.strftime('%d.%m.'), ziel='offen')
        bett_leeren()
        setze(phase='bereit', meldung='', abgebrochen=False, abbruch_bis=None)
        return 'Bett frei gemeldet' + (', es geht weiter' if zustand['modus'] == 'auto' else '. Automatik ist aus.')
    elif a == 'bett_abschieben' and not darf_schieben():
        return 'Schieben ist ausgeschaltet (bis die FarmLoop-Hardware sitzt). Bitte von Hand abnehmen, dann „Ist weg“.'
    elif a == 'bett_abschieben':          # ganzes Bett abschieben; Job bleibt, wie er ist (15.3)
        with aktuell().sperre:
            phase = zustand['phase']      # frisch: das Kamerabild oben dauert, Job-Knöpfe laufen evtl. parallel
            if drucker.zustand() in LAUFEND:
                return 'Drucker druckt gerade'
            if phase not in ('bereit', 'fehler') or zustand.get('startet'):
                return 'Geht gerade nicht (%s)' % phase
            if not auf_bett():
                return 'Auf dem Bett liegt nichts Bekanntes. Erst „Bett prüfen (Kamera)“.'
            setze(raeumen_zurueck='fehler' if phase == 'fehler' and zustand.get('job') else 'bereit', bett_meldung='')
            abraeumen_starten('bett', 'Knopf „Abschieben“, Phase %s' % phase)
        return 'Abschieben gestartet: erst abkühlen'
    elif a == 'bett_weg':                 # Alex hat ein Ding vom Bett genommen
        if phase == 'raeumt':
            return 'Schiebt gerade ab – danach'
        liste = auf_bett()
        e = next((x for x in liste if x['id'] == d.get('id')), None)
        if not e:
            return 'Eintrag nicht gefunden'
        rest = [x for x in liste if x['id'] != e['id']]
        kw = {'auf_bett': rest}
        if not rest:
            kw['bett_meldung'] = ''
        if e['art'] == 'fremd':
            kw['fremd_ok'] = e.get('quelle')
        setze(**kw)
        if e['art'] == 'eigen' and e.get('job'):
            ergebnis_ergaenzen(e['job'], ', von Hand abgenommen')
        return 'Vom Bett genommen' + ('. Bett ist leer.' if not rest else '')
    elif a in ('job_nochmal', 'job_verwerfen', 'job_fertig'):   # nur der gestoppte Job, nie das Bett
        if not gestoppt:
            return 'Kein gestoppter Job'
        if not JOB_KNOPF.acquire(blocking=False):   # Doppelklick: zweiter Knopf, während der erste noch git macht
            return 'Moment, die letzte Job-Aktion läuft noch'
        try:
            if zustand.get('job') is None:
                return 'Kein gestoppter Job'
            return job_knopf(a)
        finally:
            JOB_KNOPF.release()
    elif a == 'fertig_abgenommen':
        # Alex hat das Teil schon von Hand abgenommen: Druck (Kühlen/Schiebeblock) beenden, nicht mehr abschieben
        if not zustand.get('job') or phase not in ('druckt', 'pruefe'):
            return 'Kein laufender Job (oder der Druckwart räumt gerade ab)'
        try:
            bild = {'jetzt.jpg': kamerabild(0)}
        except Exception:
            bild = None
        ereignis('alex_fertig_abgenommen', bild, {'gcode_state': drucker.zustand()})
        setze(phase='abgenommen', meldung='Druck wird beendet (Teil von Hand abgenommen) …')  # schritt() tut hier nichts:
        if drucker.zustand() in ('RUNNING', 'PAUSE', 'PREPARE'):                            # Stop gilt nicht als Fehlschlag
            drucker.stop()
        stem = zustand['job']
        try:
            time.sleep(3)
            job_abschliessen('gedruckt %s, von Alex abgenommen (ohne Abschieben)' % time.strftime('%d.%m. %H:%M'))
        finally:
            bett_leeren()
            setze(phase='bereit', meldung='')
        log('Fertig ohne Abschieben (Alex hat abgenommen): %s' % stem)
        return 'Als gedruckt abgelegt, Drucker frei'
    elif a == 'kommentar':
        text = str(d.get('text') or '').strip()[:4000]
        tags = [str(t).replace('\n', ' ').replace(':', ' ')[:60] for t in (d.get('tags') or [])][:10]
        if not job or not (text or tags):
            return 'Nichts zu speichern'
        pull(True)
        with git_sperre:
            s, p = job_pfad(job, ['erledigt', 'verworfen', 'druckt', 'offen'])
            if not p:
                return 'Job nicht gefunden'
            p.write_text(p.read_text(encoding='utf-8').rstrip('\n') + '\n\n**Alex %s:** %s%s\n'
                         % (time.strftime('%d.%m. %H:%M'), ('[' + ', '.join(tags) + '] ') if tags else '', text),
                         encoding='utf-8')
            if tags:
                dq.set_field(p, 'beobachtung', ', '.join(tags))
            commit('kommentar ' + job)
        datei = DATEN / 'kommentare.csv'
        neu = not datei.exists()
        with open(datei, 'a') as f:
            if neu:
                f.write('zeit;drucker;job;beobachtung;text\n')
            f.write(';'.join(x.replace(';', ',').replace('\n', ' ') for x in (
                time.strftime('%Y-%m-%d %H:%M'), aktuell().name, job, ', '.join(tags), text)) + '\n')
        ereignis('alex_kommentar', None, {'kommentar_job': job, 'beobachtung': tags, 'text': text})
        return 'Kommentar gespeichert'
    elif a == 'jetzt_schieben' and schieben_aus():
        return 'Schieben ist ausgeschaltet'
    elif a == 'jetzt_schieben' and phase == 'raeumt':   # Alex: nicht weiter auf 28 °C warten (warmer Raum)
        st = drucker.status
        if zustand.get('sofort') or not (zustand.get('meldung') or '').startswith('Lüfter laufen'):
            return 'Schiebt schon ab'
        ereignis('alex_jetzt_schieben', {'jetzt.jpg': kamerabild(0)}, {'bett_C': st.get('bed_temper'), 'phase': phase})
        setze(sofort=True)
        log('Jetzt abschieben (Alex): Abkühlen beendet bei Bett %.1f °C' % (st.get('bed_temper') or 0))
        return 'Schiebt jetzt ab (Bett %.1f °C)' % (st.get('bed_temper') or 0)
    elif a == 'jetzt_schieben':
        st = drucker.status
        fertig = bool(st.get('total_layer_num')) and (st.get('layer_num') or 0) >= st['total_layer_num']
        if phase != 'druckt' or drucker.zustand() != 'RUNNING' or not fertig:
            return 'Geht nur, wenn das Teil fertig gedruckt ist und der Drucker noch kühlt'
        ereignis('alex_jetzt_schieben', {'jetzt.jpg': kamerabild(0)}, {'bett_C': st.get('bed_temper')})
        setze(sofort=True)
        drucker.stop()
        log('Jetzt abschieben: Kühlen abgebrochen bei Bett %.1f °C' % (st.get('bed_temper') or 0))
    elif a == 'auto':
        if zustand['modus'] == 'auto':
            return 'Automatik an.'
        with aktuell().sperre:
            # nach „aus“ weiß niemand, was auf dem Bett liegt: Kamera prüft selbst vor dem nächsten Start
            neu = not auf_bett() and zustand['phase'] in ('bereit', 'fehler')
            setze(modus='auto', **({'auf_bett': [bett_eintrag('unbekannt', 'Bett ungeprüft', grund='Automatik war aus',
                                                               selbst=True)]} if neu else {}))
        if neu:
            return 'Automatik an. Vor dem nächsten Start prüft die Kamera das Bett.'
        if auf_bett():
            return 'Automatik an. Es startet erst etwas, wenn das Bett leer ist.'
        return 'Automatik an.'
    elif a == 'material_setzen':
        m = (d.get('material') or '').strip().upper()
        if m and m not in MATERIALIEN:
            return 'Unbekanntes Material: %s' % m
        setze(material_hand=m)
        log('Filament eingelegt: %s' % (m or 'unbekannt'))
        return ('Filament: %s. Jobs mit anderem Material startet %s nicht.' % (m, aktuell().name)) if m \
            else 'Filament unbekannt: %s prüft das Material beim Start nicht.' % aktuell().name
    elif a == 'pause':
        setze(modus='pause')
        if zustand.get('startet'):
            setze(start_abbruch=True)
        return 'Automatik aus. Ein laufender Druck läuft weiter.'
    elif a == 'auftrag_stoppen':
        # Alex 04.12.: hängendes Abschieben (PAUSE) ließ sich auf der Seite nicht abbrechen. Stoppt jeden Auftrag am
        # Drucker; ein laufender Queue-Druck geht weiter über „Druck abbrechen“ (Job-Entscheidung danach).
        with aktuell().sperre:
            gs = drucker.zustand()
            if gs not in LAUFEND:
                return 'Am Drucker läuft nichts'
            if zustand['phase'] == 'druckt' and zustand.get('job'):
                return 'Das ist ein Queue-Druck: bitte „Druck abbrechen“ nehmen'
            if zustand.get('startet'):
                return 'Ein Queue-Job startet gerade: bitte „Start abbrechen“ nehmen'
            name = drucker.status.get('subtask_name') or 'unbekannt'
            phase = zustand['phase']
            drucker.stop()
            if phase in ('raeumt', 'pruefe'):
                setze(schieben_gestoppt=True)     # Meldung danach: „von dir abgebrochen“, nicht „hat nicht gereicht“
            if phase in ('bereit', 'fehler') and eigener_name(name) and not any(e['art'] == 'unbekannt' for e in auf_bett()):
                # ein Schiebeauftrag hing ohne Ablauf dahinter: was auf dem Bett liegt, ist unklar
                bett_dazu(bett_eintrag('unbekannt', 'Bett ungeprüft', grund='%s abgebrochen' % auftrag_art(name),
                                       selbst=True))
            elif phase == 'bereit' and not eigener_name(name):
                bett_dazu(bett_eintrag('fremd', 'Fremdes Teil: %s' % name, quelle=name))
        log('Auftrag am Drucker gestoppt (Alex): %s (%s, Phase %s)' % (name, gs, phase))
        ereignis('alex_auftrag_stoppen', None, {'name': name, 'gcode_state': gs, 'phase': phase})
        return '%s gestoppt' % auftrag_art(name)
    elif a == 'druck_abbrechen':
        with aktuell().sperre:
            if zustand['phase'] == 'bereit' and zustand.get('startet'):
                setze(start_abbruch=True, modus='pause')
                log('Start abgebrochen (Alex): %s' % zustand['startet'])
                return 'Start abgebrochen, Job bleibt in der Warteschlange. Automatik ist aus.'
        with aktuell().sperre:
            if zustand['phase'] != 'druckt' or not zustand.get('job'):
                return 'Kein laufender Queue-Druck'
            st = drucker.status
            if zustand.get('hoehe') and st.get('total_layer_num') and st.get('layer_num') is not None:
                setze(hoehe_rest=round(min(zustand['hoehe'],
                                           zustand['hoehe'] * st['layer_num'] / st['total_layer_num'] + 2), 1))
            # erst Phase fehler (dort tut der Ablauf nichts, also kein automatisches Abräumen), dann sofort Stop
            setze(phase='fehler', abgebrochen=True, abbruch_bis=time.time() + 60,
                  abbruch_name=('dw-' + zustand['job'])[:60], stopp_schicht=st.get('layer_num'),
                  stopp_schichten=st.get('total_layer_num'), stopp_um=time.strftime('%H:%M'), stopp_grund='alex',
                  meldung='Von dir abgebrochen.')
            drucker.stop()
            rest_aufs_bett()          # Rest ist ein eigener Bett-Eintrag (15.2)
        log('Druck abgebrochen (Alex): %s' % zustand['job'])
        try:                  # Foto erst nach dem Stop (Kamera kann bis 20 s brauchen)
            bild = kamerabild(0)
        except Exception:
            bild = None
        ereignis('alex_druck_abbrechen', {'jetzt.jpg': bild}, {'gcode_state': drucker.zustand(),
                                                                'schicht': st.get('layer_num')})
        return 'Druck abgebrochen'
    elif a == 'dringend' and job:
        pull(True)
        with git_sperre:
            s, p = job_pfad(job, ['offen'])
            if p and not p.name.startswith('1-'):
                ziel = p.with_name('1' + p.name[1:])
                git('mv', str(p), str(ziel), check=False)
                dq.set_field(ziel, 'prio', '1')
                commit('dringend ' + job)
    elif a == 'verwerfen' and job:
        pull(True)
        with git_sperre:
            if startet_gerade(job):
                return 'Startet gerade auf einem Drucker. Dort „Start abbrechen“ nutzen.'
            s, p = job_pfad(job, ['offen'])
            if p:
                dq.set_field(p, 'ergebnis', 'verworfen: auf der Druckwart-Seite')
                ausgangsjobs_nachziehen(dq.parse(p)[0], 'verworfen')
                dq.move(p, 'verworfen')
                commit('verworfen ' + job)
    elif a == 'referenz':
        if drucker.zustand() in ('RUNNING', 'PREPARE', 'PAUSE'):
            return 'Drucker druckt gerade'
        cfg = lade_cfg()
        stufen = sorted(int(z) for z in (cfg.get('foto_stufen') or [cfg['foto_z']]))
        drucker.gcode('G28\nG90\nG1 X%.1f Y%.1f F12000\nG1 Z%.1f F900\nM400'
                      % (cfg['park_x'], cfg['park_y'], stufen[0]))
        log('Referenzfahrt, Bilder bei Z %s ab 90 s' % ', '.join(map(str, stufen)))
        platz = aktuell()

        def spaeter():
            _ort.p = platz
            time.sleep(90)
            for i, z in enumerate(stufen):
                if i:
                    drucker.gcode('G90\nG1 Z%.1f F900\nM400' % z)
                    time.sleep(15)
                drucker.licht(True)
                time.sleep(4)
                jpeg = kamerabild(0)
                (platz.ordner / ('referenz_z%d.jpg' % z)).write_bytes(jpeg)
                if z == int(cfg['foto_z']):
                    (platz.ordner / 'referenz.jpg').write_bytes(jpeg)
                dd.protokoll('referenz_z%d' % z, jpeg, 0, False, None, ordner=str(platz.ordner / 'bilder'))
                ereignis('referenz', {'bild.jpg': jpeg}, {'foto_z': z})
            log('Referenzbilder gespeichert (Z %s)' % ', '.join(map(str, stufen)))
        threading.Thread(target=spaeter, daemon=True).start()
    elif a == 'pruefen':
        if zustand.get('startet'):
            return 'Job wird gerade gestartet – danach prüfen'
        if aktuell().pruef_sperre.locked():
            return 'Prüfung läuft schon'
        if phase in ('bereit', 'fehler'):
            if drucker.zustand() in LAUFEND:
                return 'Drucker arbeitet gerade – erst danach prüfen'
            belegt, _, warum = bett_pruefen('von_hand')
            if warum:
                return warum
            p = zustand['pruefung']
            if belegt:
                liste = auf_bett()
                if liste:
                    setze(auf_bett=[dict(e, selbst=False) for e in liste],
                          bett_meldung='Kamera sieht noch etwas (%.1f %% verändert).' % p)
                else:
                    bett_dazu(bett_eintrag('unbekannt', 'Unbekanntes auf dem Bett', grund='Kamera: %.1f %% verändert' % p))
                return 'Kamera sieht noch etwas (%.1f %%)' % p
            bett_leeren()
            return 'Bett leer (%.1f %%)' % p
        belegt, _, warum = bett_pruefen('von_hand')
        return warum or ('BELEGT' if belegt else 'leer') + ' (%.2f %%)' % zustand['pruefung']
    elif a == 'teil_vorbereiten':
        return teil_vorbereiten(d.get('produkt'), d.get('teil'))
    elif a == 'zusammen_vorbereiten':
        return zusammen_vorbereiten(d.get('teile') or [])
    elif a == 'jobs_zusammenlegen':
        return nochmal_zusammenlegen(d.get('fertige') or [], d.get('jobs') or [], d.get('teile') or [])
    elif a == 'jobs_nochmal':
        return jobs_nochmal(d.get('jobs') or [], bool(d.get('halten')))
    elif a == 'job_trennen':
        return job_trennen(job or d.get('job'))
    elif a == 'platte_bambu':
        return platte_bambu(d.get('datei'))
    elif a == 'in_bambu':
        return in_bambu(job)
    elif a == 'job_neu_vorbereiten':
        return job_neu_vorbereiten(job)
    elif a == 'job_freigeben':
        erg = job_freigeben(job, d.get('wunsch') or '')
        if erg == 'ok':
            automatik_fuer_freigabe(d.get('wunsch') or '')
        return erg
    elif a == 'platte_material':
        return platte_material(d.get('datei'), d.get('material'))
    elif a == 'teil_material':
        return teil_material_setzen(d.get('produkt'), d.get('teile') or [], d.get('material'))
    elif a == 'job_material':
        return job_material_setzen(job or d.get('job'), d.get('material'))
    elif a == 'teil_status':
        return teil_status_setzen(d.get('produkt'), d.get('teil'), d.get('status'), d.get('teile'))
    elif a == 'testpush':
        push('Druckwart: Test', 'Push kommt an.', prio='default')
    else:
        return 'unbekannte Aktion'
    return 'ok'


# ---------------------------------------------------------------- Webseite

def platz_status(p, jetzt):
    """Zustand + laufender Druck eines Druckers; frei_ab = wann er den nächsten Queue-Job nehmen könnte (None: nie)."""
    _ort.p = p
    s = p.drucker.status
    with p.sperre:
        zu = dict(p.zustand)
    rest = s.get('mc_remaining_time') or 0
    akt = None
    ende = jetzt
    if zu['job'] and zu['phase'] in ('druckt', 'pruefe'):
        st, pf = job_pfad(zu['job'], ['druckt'])
        meta = dq.parse(pf)[0] if pf else {}
        ende = jetzt + rest * 60 + NACHLAUF_MIN * 60   # Druckerrestzeit enthält Kühlen + Schieben schon
        akt = {'job': zu['job'], 'titel': meta.get('titel', zu['job']), 'projekt': meta.get('projekt', ''),
               'material': job_material(meta),
               'prozent': s.get('mc_percent'), 'schicht': s.get('layer_num'), 'schichten': s.get('total_layer_num'),
               'rest_min': rest, 'kuehlt': bool(zu['fertig_100']), 'ende': ende}
    elif zu['phase'] != 'raeumt' and p.drucker.zustand() in ('RUNNING', 'PREPARE', 'PAUSE'):   # Fremddruck, z. B. Bambu Studio
        ende = jetzt + rest * 60
        akt = {'job': None, 'titel': s.get('subtask_name') or 'Druck von Hand', 'projekt': '',
               'prozent': s.get('mc_percent'), 'schicht': s.get('layer_num'), 'schichten': s.get('total_layer_num'),
               'rest_min': rest, 'kuehlt': False, 'ende': ende}
    job_titel, job_mat, startet_mat = '', '', ''
    for k in ('job', 'startet'):
        if zu.get(k):
            try:
                pf = job_pfad(zu[k])[1]
                m = dq.parse(pf)[0] if pf else {}
            except Exception:
                m = {}
            if k == 'job':
                job_titel, job_mat = m.get('titel', ''), job_material(m)
            else:
                startet_mat = job_material(m)
    frei_ab = ende if (zu['modus'] == 'auto' and p.drucker.verbunden and not bett_blockiert(zu.get('auf_bett'))
                       and zu['phase'] in ('bereit', 'druckt', 'pruefe')) else None
    gs = p.drucker.zustand()
    name = s.get('subtask_name') or ''
    fremd = None
    if gs in LAUFEND and not eigener_name(name) and not (zu['job'] and zu['phase'] in ('druckt', 'pruefe')):
        fremd = {'name': name or 'unbekannt', 'laeuft': True}    # nur noch für den Chip „läuft“ (15.8)
    auftrag = None
    if gs in LAUFEND and not (zu['job'] and zu['phase'] == 'druckt'):
        # Auftrag am Drucker, der kein laufender Queue-Druck ist: Schieben, Prüffahrt, Fremddruck, hängende Pause
        auftrag = {'name': name or 'unbekannt', 'art': auftrag_art(name), 'pausiert': gs == 'PAUSE',
                   'prozent': s.get('mc_percent')}
    start_gleich = bool(zu['modus'] == 'auto' and zu['phase'] == 'bereit' and not zu.get('auf_bett')
                        and not zu.get('startet') and p.drucker.verbunden and gs in STEHT)
    return {'id': p.id, 'name': p.name, 'zustand': zu, 'drucker': {
        'verbunden': p.drucker.verbunden, 'fehler': p.drucker.fehler, 'gcode_state': p.drucker.zustand(),
        'material': eingelegt(p), 'material_gemeldet': p.drucker.material(), 'bett': s.get('bed_temper'), 'duese': s.get('nozzle_temper'),
        'fehlercode': s.get('print_error')},
        'aktuell': akt, 'job_titel': job_titel or zu['job'] or '', 'job_material': job_mat, 'startet_material': startet_mat,
        'referenz': referenz_pfad().exists(),
        'referenz_alt': not any(aktuell().ordner.glob('referenz_z*.jpg')), 'frei_ab': frei_ab,
        'fremd': fremd, 'auftrag': auftrag, 'heber': bool(lade_cfg(p).get('heber_z')), 'start_gleich': start_gleich, 'startet_titel': zu.get('startet_titel') or zu.get('startet') or '',
        'aufnahme': p.aufnahme.art if p.aufnahme.laeuft else None}


def status_json():
    jetzt = time.time()
    plaetze = [platz_status(p, jetzt) for p in PLAETZE]
    jobs = jobliste()
    try:
        produkte, zugehoerig = produkte_status()
    except Exception as e:
        log('Produkte: %s' % e)
        produkte, zugehoerig = [], {}
    for j in jobs:
        j['gehoert'] = zugehoerig.get(job_schluessel(j['job']), [])
    # Zeitleiste: jeder automatisch druckbare Job geht an den Drucker, der zuerst frei ist
    frei = {pl['id']: pl['frei_ab'] for pl in plaetze if pl['frei_ab'] is not None}
    for j in jobs:
        passend = {pid: t for pid, t in frei.items()
                   if material_passt(j['material'], next((pl['drucker']['material'] for pl in plaetze if pl['id'] == pid), ''))}
        if j['auto'] and frei and not passend:
            j['grund'] = 'wartet: kein Drucker mit %s eingelegt' % j['material']
        if j['auto'] and j['dauer_min'] and passend and (not j['wunsch'] or j['wunsch'] in passend):
            pid = j['wunsch'] or min(passend, key=passend.get)
            j['platz'] = pid
            j['start'] = frei[pid] + VORLAUF_MIN * 60 * 0.5
            j['ende'] = j['start'] + (VORLAUF_MIN + j['dauer_min'] + NACHLAUF_MIN) * 60
            frei[pid] = j['ende']
    erledigt = []
    grenze = (datetime.date.today() - datetime.timedelta(days=2)).isoformat()
    for pf in dq.jobs('erledigt'):
        meta, body = dq.parse(pf)
        if meta.get('gedruckt_am', '') >= grenze and not meta.get('zusammen_in'):
            komm = re.findall(r'(?m)^\*\*Alex [^*]*:\*\* *(.*)$', body or '')
            kommentar = re.sub(r'^\[[^\]]*\] *', '', komm[-1]).strip()[:300] if komm else ''
            # neueste zuerst: nach Fertig-Zeitpunkt, nicht nach Dateiname (der beginnt mit der Prio)
            erledigt.append({'job': pf.stem, 'titel': meta.get('titel', pf.stem), 'ergebnis': meta.get('ergebnis', ''),
                             'am': meta.get('gedruckt_am', ''), 'um': fertig_uhrzeit(meta),
                             'drucker': meta.get('drucker', '').replace('(Druckwart)', '').strip(),
                             'kommentar': kommentar, 'kommentiert': bool(komm),
                             'beobachtung': meta.get('beobachtung', ''),
                             '_meta': meta, 'material': job_material(meta), 'dauer_min': int(meta.get('auto_dauer_min') or 0)
                             if str(meta.get('auto_dauer_min') or '').isdigit() else 0,
                             '_sort': (meta.get('gedruckt_am', ''), fertig_uhrzeit(meta), pf.stat().st_mtime)})
    erledigt.sort(key=lambda e: e['_sort'], reverse=True)
    for i, e in enumerate(erledigt):
        e.pop('_sort')
        meta = e.pop('_meta')
        if i < 20:                    # Haken unter „Fertig“: zusammenlegbar wie ein offener Job? (Alex 04.12.)
            try:
                e['zus'] = zus_quelle(meta)[1]
            except Exception as x:
                e['zus'] = {'ok': False, 'grund': 'Datei nicht lesbar (%s)' % x.__class__.__name__}
    return {'jetzt': jetzt, 'schieben_aus': schieben_aus(), 'materialien': dd.materialien(), 'plaetze': plaetze, 'jobs': jobs, 'erledigt': erledigt[:20], 'log': log_zeilen[-20:],
            'produkte': produkte}


def platz_von(kennung):
    for p in PLAETZE:
        if p.id == kennung:
            return p
    return PLAETZE[0]


class Web(BaseHTTPRequestHandler):
    def _antwort(self, code, daten, typ='application/json; charset=utf-8', kopf=None):
        if isinstance(daten, str):
            daten = daten.encode()
        self.send_response(code)
        self.send_header('Content-Type', typ)
        for k, v in (kopf or {}).items():
            self.send_header(k, v)
        self.send_header('Cache-Control', 'no-store')
        self.send_header('Content-Length', str(len(daten)))
        self.end_headers()
        self.wfile.write(daten)

    def do_GET(self):
        pfad, _, q = self.path.partition('?')
        _ort.p = platz_von((urllib.parse.parse_qs(q).get('p') or [''])[0])
        try:
            if pfad == '/':
                self._antwort(200, (HIER / 'seite.html').read_bytes(), 'text/html; charset=utf-8')
            elif pfad == '/api/status':
                self._antwort(200, json.dumps(status_json(), ensure_ascii=False))
            elif pfad.startswith('/api/vorschau/'):
                png = vorschau_png(urllib.parse.unquote(pfad[len('/api/vorschau/'):]).removesuffix('.png'))
                if png:
                    self._antwort(200, png, 'image/png')
                else:
                    self._antwort(404, '{}')
            elif pfad.startswith('/api/bahnen/'):
                gz = bahnen_json(urllib.parse.unquote(pfad[len('/api/bahnen/'):]).removesuffix('.json'))
                if gz:
                    self._antwort(200, gz, kopf={'Content-Encoding': 'gzip'})
                else:
                    self._antwort(404, '{}')
            elif pfad in ('/api/platte/vorschau.png', '/api/platte/bahnen.json'):
                rel = (urllib.parse.parse_qs(q).get('d') or [''])[0]
                g = platte_geslict(rel)
                if not g.exists():
                    self._antwort(404, '{}')
                elif pfad.endswith('.png'):
                    import zipfile
                    z = zipfile.ZipFile(g)
                    n = next((x for x in ('Metadata/plate_1.png', 'Metadata/thumbnail.png') if x in z.namelist()), None)
                    self._antwort(200, z.read(n), 'image/png') if n else self._antwort(404, '{}')
                else:
                    self._antwort(200, bahnen_json(None, g), kopf={'Content-Encoding': 'gzip'})
            elif pfad.startswith('/api/jobinfo/'):
                self._antwort(200, json.dumps(job_info(urllib.parse.unquote(pfad[len('/api/jobinfo/'):]).removesuffix('.json')),
                                              ensure_ascii=False))
            elif pfad == '/api/videos':
                self._antwort(200, json.dumps(videos(aktuell().id), ensure_ascii=False))
            elif pfad.startswith('/api/video/'):
                self._video(urllib.parse.unquote(pfad[len('/api/video/'):]))
            elif pfad == '/api/bild.jpg':
                self._antwort(200, kamerabild(), 'image/jpeg')
            elif pfad == '/api/referenz.jpg' and referenz_pfad().exists():
                self._antwort(200, referenz_pfad().read_bytes(), 'image/jpeg')
            else:
                self._antwort(404, '{}')
        except BaseException as e:
            try:
                self._antwort(503, json.dumps({'fehler': str(e)}))
            except OSError:
                pass

    def _video(self, rest):
        """MP4 mit Range-Anfragen (Safari/iPhone spielen Videos nur so ab)."""
        m = re.fullmatch(r'([A-Za-z0-9_-]+)/([0-9_-]+_[a-z]+\.mp4)', rest)
        datei = DATEN / 'videos' / m.group(1) / m.group(2) if m else None
        if not datei or not datei.exists():
            return self._antwort(404, '{}')
        groesse = datei.stat().st_size
        a, b = 0, groesse - 1
        r = re.fullmatch(r'bytes=(\d*)-(\d*)', self.headers.get('Range') or '')
        if r and (r.group(1) or r.group(2)):
            if r.group(1):
                a = int(r.group(1))
                b = min(int(r.group(2)), groesse - 1) if r.group(2) else groesse - 1
            else:
                a = max(0, groesse - int(r.group(2)))
            if a > b:
                self.send_response(416)
                self.send_header('Content-Range', 'bytes */%d' % groesse)
                self.end_headers()
                return
        self.send_response(206 if r else 200)
        self.send_header('Content-Type', 'video/mp4')
        self.send_header('Accept-Ranges', 'bytes')
        if r:
            self.send_header('Content-Range', 'bytes %d-%d/%d' % (a, b, groesse))
        self.send_header('Content-Length', str(b - a + 1))
        self.send_header('Cache-Control', 'max-age=86400')
        self.end_headers()
        with open(datei, 'rb') as f:
            f.seek(a)
            rest_n = b - a + 1
            while rest_n > 0:
                stueck = f.read(min(1 << 16, rest_n))
                if not stueck:
                    break
                self.wfile.write(stueck)
                rest_n -= len(stueck)

    def do_POST(self):
        if self.path != '/api/aktion':
            return self._antwort(404, '{}')
        n = int(self.headers.get('Content-Length') or 0)
        try:
            d = json.loads(self.rfile.read(n) or b'{}')
            _ort.p = platz_von(d.get('platz') or '')
            log('Aktion: %s %s' % (d.get('aktion'), d.get('job') or ''))
            r = aktion(d.get('aktion'), d.get('job'), d)
            self._antwort(200, json.dumps({'ergebnis': r}, ensure_ascii=False))
        except BaseException as e:
            log('Aktion fehlgeschlagen: %s' % e)
            self._antwort(500, json.dumps({'ergebnis': 'Fehler: %s' % e}, ensure_ascii=False))

    def log_message(self, *a):
        pass


def umziehen_alte_daten():
    """Bis 02.12. lag alles eines einzigen Druckers direkt in DATEN: zum ersten Drucker verschieben."""
    ziel = DATEN / 'drucker' / PLAETZE[0].id
    for name in ('zustand.json', 'referenz.jpg'):
        alt = DATEN / name
        if alt.exists() and not (ziel / name).exists():
            shutil.move(str(alt), str(ziel / name))
            if name == 'zustand.json':
                PLAETZE[0].zustand.update(json.loads((ziel / name).read_text()))


PLAETZE = [Platz(e) for e in drucker_eintraege()]


def main():
    umziehen_alte_daten()
    platten_cache_laden()
    Vorrechner().start()
    for p in PLAETZE:
        p.drucker.start()
        Ablauf(p).start()
    port = int(os.environ.get('PORT', 8020))
    log('Druckwart läuft auf Port %d mit %s' % (port, ', '.join(p.name for p in PLAETZE)))
    ThreadingHTTPServer(('0.0.0.0', port), Web).serve_forever()


if __name__ == '__main__':
    main()
