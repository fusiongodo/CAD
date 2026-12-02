#!/bin/sh
# Code und Queue kommen aus dem CAD-Repo (sparse: nur druckqueue, bambu/dauerdruck, druckwart).
set -e
R=/data/CAD
if [ ! -d $R/.git ]; then
  git clone -q --filter=blob:none --sparse https://github.com/fusiongodo/CAD.git $R
  git -C $R sparse-checkout set druckqueue bambu/dauerdruck druckwart
fi
git -C $R config user.name "Druckwart"
git -C $R config user.email "druckwart@vps"
# Schreiben per Deploy-Key, sobald /data/ssh/id_ed25519 existiert
[ -f /data/ssh/id_ed25519 ] && git -C $R remote set-url --push origin git@github.com:fusiongodo/CAD.git
git -C $R pull -q --rebase --autostash || true
exec python /data/CAD/druckwart/druckwart.py
