#!/usr/bin/env python3
"""Druckqueue: neu, naechster, start, fertig, verwerfen, liste. Regeln: README.md daneben."""
import argparse
import datetime
import re
import shutil
import subprocess
import sys
import urllib.parse
from pathlib import Path

Q = Path(__file__).resolve().parent
REPO = Q.parent
RAW = "https://raw.githubusercontent.com/fusiongodo/CAD/main/"
STATUS = ["offen", "druckt", "erledigt", "verworfen"]
EINST = ["schicht", "waende", "infill", "stuetzen", "material", "dauer", "gramm"]


def jobs(status):
    d = Q / status
    return sorted(p for p in d.glob("*.md")) if d.exists() else []


def parse(path):
    """Frontmatter als dict; einstellungen als Unter-dict."""
    text = path.read_text(encoding="utf-8")
    m = re.match(r"---\n(.*?)\n---\n?(.*)", text, re.S)
    meta, body = {}, ""
    if m:
        cur = None
        for line in m.group(1).splitlines():
            if not line.strip():
                continue
            k, _, v = line.strip().partition(":")
            v = v.strip()
            if line.startswith((" ", "\t")) and cur is not None:
                meta[cur][k] = v
            elif v == "" and k == "einstellungen":
                cur = k
                meta[k] = {}
            else:
                cur = None
                meta[k] = v
        body = m.group(2).strip()
    return meta, body


def set_field(path, key, value):
    text = path.read_text(encoding="utf-8")
    new, n = re.subn(rf"(?m)^{key}:.*$", f"{key}: {value}", text, count=1)
    if n == 0:
        new = text.replace("\n---", f"\n{key}: {value}\n---", 1)
    path.write_text(new, encoding="utf-8")


def find(name, statuses=STATUS):
    hits = [(s, p) for s in statuses for p in jobs(s) if name in p.stem]
    if not hits:
        sys.exit(f"Kein Job mit '{name}' in {', '.join(statuses)}.")
    if len(hits) > 1:
        sys.exit("Mehrdeutig: " + ", ".join(f"{s}/{p.stem}" for s, p in hits))
    return hits[0]


def git(msg, push):
    subprocess.run(["git", "-C", str(REPO), "add", "-A", "--", str(Q)], check=True)
    r = subprocess.run(["git", "-C", str(REPO), "commit", "-q", "-m", msg, "--", str(Q)])
    if r.returncode == 0 and push:
        subprocess.run(["git", "-C", str(REPO), "push", "-q"], check=True)


def move(path, ziel):
    dst = Q / ziel / path.name
    dst.parent.mkdir(exist_ok=True)
    subprocess.run(["git", "-C", str(REPO), "mv", str(path), str(dst)], check=False)
    if path.exists():  # noch nicht versioniert
        shutil.move(path, dst)
    return dst


def raw_link(datei):
    if not datei:
        return ""
    if datei.startswith("http"):
        return datei
    return RAW + urllib.parse.quote(datei)


def zeige(status, p):
    meta, body = parse(p)
    e = meta.get("einstellungen", {})
    einst = ", ".join(f"{k} {v}" for k, v in e.items() if v)
    print(f"{meta.get('titel', p.stem)}  [{meta.get('projekt', '?')}, Prio {meta.get('prio', '?')}]  ({status}/{p.name})")
    if einst:
        print(f"  Einstellungen: {einst}")
    if meta.get("drucker"):
        print(f"  Drucker: {meta['drucker']}")
    datei = meta.get("datei", "")
    print(f"  Datei: {REPO / datei if datei and not datei.startswith('http') else datei}")
    print(f"  Raw:   {raw_link(datei)}")
    if body:
        print("  " + body.splitlines()[0])


def slug(s):
    s = s.lower()
    for a, b in {"ä": "ae", "ö": "oe", "ü": "ue", "ß": "ss"}.items():
        s = s.replace(a, b)
    return re.sub(r"[^a-z0-9]+", "-", s).strip("-")[:40]


def cmd_neu(a):
    src = Path(a.datei).expanduser().resolve()
    if not src.is_file():
        sys.exit(f"Datei fehlt: {src}")
    heute = a.datum or datetime.date.today().isoformat()
    name = f"{a.prio}-{heute}-{slug(a.kurzname or a.titel)}"
    if any((Q / s / f"{name}.md").exists() for s in STATUS):
        sys.exit(f"Job existiert schon: {name}")
    ziel = Q / "dateien" / name
    ziel.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, ziel / src.name)
    quelle = a.quelle
    if not quelle:
        try:
            top = subprocess.run(["git", "-C", str(src.parent), "rev-parse", "--show-toplevel"],
                                 capture_output=True, text=True, check=True).stdout.strip()
            rem = subprocess.run(["git", "-C", top, "remote", "get-url", "origin"],
                                 capture_output=True, text=True).stdout.strip()
            rem = re.sub(r"^.*[:/]([^/:]+/[^/]+?)(\.git)?$", r"\1", rem) or Path(top).name
            rev = subprocess.run(["git", "-C", top, "log", "-1", "--format=%h", "--", str(src)],
                                 capture_output=True, text=True).stdout.strip() or "nicht committet"
            quelle = f"{rem} {src.relative_to(top)} @ {rev}"
        except (subprocess.CalledProcessError, ValueError):
            quelle = str(src)
    e = "\n".join(f"  {k}: {getattr(a, k) or ''}".rstrip() for k in EINST)
    text = (f"---\ntitel: {a.titel}\nprojekt: {a.projekt}\nprio: {a.prio}\nangelegt: {heute}\n"
            f"datei: {(ziel / src.name).relative_to(REPO)}\nquelle: {quelle}\neinstellungen:\n{e}\n"
            f"drucker: {a.drucker or ''}\ngedruckt_am:\nergebnis:\n---\n\n{a.notiz or ''}\n")
    text = re.sub(r"(?m)[ \t]+$", "", text)
    (Q / "offen").mkdir(exist_ok=True)
    p = Q / "offen" / f"{name}.md"
    p.write_text(text, encoding="utf-8")
    git(f"Druckqueue: neu {name}", a.push)
    zeige("offen", p)


def cmd_naechster(a):
    for s in ("druckt", "offen"):
        js = jobs(s)
        if js:
            if s == "druckt":
                print("Liegt noch im Drucker:")
            zeige(s, js[0])
            if s == "druckt" and jobs("offen"):
                print("\nDanach:")
                zeige("offen", jobs("offen")[0])
            return
    print("Queue leer.")


def cmd_start(a):
    s, p = find(a.job, ["offen"])
    move(p, "druckt")
    git(f"Druckqueue: start {p.stem}", a.push)
    print(f"druckt/{p.name}")


def cmd_fertig(a):
    s, p = find(a.job, ["druckt", "offen"])
    set_field(p, "gedruckt_am", a.datum or datetime.date.today().isoformat())
    set_field(p, "ergebnis", a.ergebnis)
    move(p, "erledigt")
    git(f"Druckqueue: fertig {p.stem} ({a.ergebnis})", a.push)
    print(f"erledigt/{p.name}: {a.ergebnis}")


def cmd_verwerfen(a):
    s, p = find(a.job, ["offen", "druckt"])
    set_field(p, "ergebnis", f"verworfen: {a.grund}")
    move(p, "verworfen")
    git(f"Druckqueue: verworfen {p.stem}", a.push)
    print(f"verworfen/{p.name}")


def cmd_liste(a):
    for s in (STATUS if a.alle else ["druckt", "offen"]):
        js = jobs(s)
        print(f"{s} ({len(js)})")
        for p in js:
            meta, _ = parse(p)
            extra = f"  -> {meta.get('ergebnis')}" if s in ("erledigt", "verworfen") else ""
            print(f"  {p.stem}  {meta.get('titel', '')} [{meta.get('projekt', '')}]{extra}")


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--no-push", dest="push", action="store_false")
    sub = ap.add_subparsers(dest="cmd", required=True)
    n = sub.add_parser("neu")
    n.add_argument("datei")
    n.add_argument("--titel", required=True)
    n.add_argument("--projekt", required=True)
    n.add_argument("--prio", type=int, choices=[1, 2, 3], default=2)
    n.add_argument("--kurzname")
    n.add_argument("--quelle")
    n.add_argument("--drucker")
    n.add_argument("--notiz")
    n.add_argument("--datum")
    for k in EINST:
        n.add_argument(f"--{k}")
    sub.add_parser("naechster")
    sub.add_parser("start").add_argument("job")
    f = sub.add_parser("fertig")
    f.add_argument("job")
    f.add_argument("--ergebnis", required=True)
    f.add_argument("--datum")
    v = sub.add_parser("verwerfen")
    v.add_argument("job")
    v.add_argument("--grund", required=True)
    sub.add_parser("liste").add_argument("--alle", action="store_true")
    a = ap.parse_args()
    {"neu": cmd_neu, "naechster": cmd_naechster, "start": cmd_start, "fertig": cmd_fertig,
     "verwerfen": cmd_verwerfen, "liste": cmd_liste}[a.cmd](a)


if __name__ == "__main__":
    main()
