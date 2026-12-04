"""Interaktive Aufbauanleitung ../ansicht/aufbau.html: Schritt für Schritt in 3D (Kapitel 1-9 aus ../aufbauanleitung.md).

Gleiche Teilnetze und gleiche Einbettung wie produktkasten_v3_fable_ansicht.py (Teile aus teile/produktkasten_v3_fable.py,
Schläuche und Bürkle-Kapseln aus schlauchplan_fable.py). Hier keine Prüfung, nur die Ansicht.
Die Schritte stehen unten in SCHRITTE: neue Teile je Schritt, Fahrrichtung = Montagerichtung, Kurztext, ⚠-Punkte.
Kapitel 1 (Quetschventil) läuft als Unterbaugruppe am QV lo (sub=True): nur das Ventil, vergrößert.
Explosion (nur Kapitel 1): EXPLO unten legt je Teil Nummer (wie ansicht/anleitung/qv_explosion.png), Richtung und Weg fest.
Schalter + Schieberegler im Textfeld fahren alle QV-Teile entlang der Wellenachse auseinander, Nummern als Fähnchen.

~/.cache/ihht_venv/bin/python aufbau_ansicht.py
"""
import json, os, sys, time
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from ihht import netz
from teile import produktkasten_v3_fable as F
SP = F.SP

OUT = os.path.join(HERE, '..', 'ansicht', 'aufbau.html')
t0 = time.time()
VORN, HINTEN, OBEN, LINKS, RECHTS = (0, -1, 0), (0, 1, 0), (0, 0, 1), (-1, 0, 0), (1, 0, 0)
AUS = 'Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.'
QR = lambda *n: ['p2QVR' + x for x in n]
QL = lambda *n: ['p2QVL' + x for x in n]
FRONT = ('Platte', 'AmbossO', 'AmbossU', 'Welle', 'Hohlrad', 'L6203H', 'L6203V', 'Huelse', 'Ring', 'Steg', 'L6200', 'M8')
GETR = ('Getriebeplatte', 'Ritzel', 'Nema')


def S(kap, titel, text, neu=(), warn=(), sl=(), bu=(), sub=False):
    """neu = [(Teilnamen, Richtung aus der das Teil kommt, Weg in mm)], sl = Strang-Nummern (wie Kapitel 6), bu = Bürkle-Namen."""
    return dict(k=kap, t=titel, x=text, w=list(warn), neu=[dict(p=list(p), d=list(d), a=a) for p, d, a in neu], sl=list(sl), bu=list(bu), sub=sub)


KAPITEL = {1: 'Quetschventil vormontieren', 2: 'Wanne L + R', 3: 'Blenden, DC-Buchse, Pico', 4: 'Riegel und Quetschventile',
           5: 'OCS-Träger, OCS, Halter', 6: 'Schläuche und Bürkle-Teile', 7: 'Elektrik', 8: 'Deckel, Mulde, Display, Klappe', 9: 'Erste Inbetriebnahme'}

SCHRITTE = [
    # ---------------- Kapitel 1: Quetschventil (Unterbaugruppe, gezeigt am QV lo; 2 Stück bauen) ----------------
    S(1, 'Bodenplatte', 'Start mit der Bodenplatte (Rahmen v2). Im Bild: vorn links = Steg-Seite, hinten = Motorseite. Der Motor sitzt später unter der Welle. Alles 2 × bauen.',
      [(QR('Platte'), OBEN, 60)], sub=True),
    S(1, 'Ambosse an die Bodenplatte', 'Beide Ambosse mit den Führungsstegen nach innen zwischen die Anschlagleisten. Von hinten je 1 × M3 × 12 ins mittlere Loch, Kopf ganz versenkt (sonst streift er am Hohlrad). Für den Tischtest zusätzlich je 2 × M3 × 12 in die Ecken.<br><b>Prüfen:</b> Abstand der Ambossflächen 57,0.',
      [(QR('AmbossO', 'AmbossU'), VORN, 70)], sub=True),
    S(1, 'Welle von vorn einstecken', 'Welle von vorn durch die Pilotbohrung Ø 22,4. Ein Tropfen Fett auf den Lagersitz Ø 21,8.<br><b>Prüfen:</b> dreht von Hand frei.',
      [(QR('Welle'), VORN, 110)], sub=True),
    S(1, 'Hohlrad von hinten', 'Hohlrad mit der Scheibe zur Platte auf den Zweiflach SW 17. M3 × 8 radial in den Hals (trifft die Senkung der Welle), handfest.<br><b>Prüfen:</b> 0,6 Luft zur Platte, dreht 360° frei.',
      [(QR('Hohlrad'), HINTEN, 80)], ['Gedruckt wird das Hohlrad mit Kragen (Ø 75,2). Das Kastenmodell (und dieses Bild) rechnet ohne Kragen, Kollision im Kasten ungeprüft.'], sub=True),
    S(1, '2 Lager 6203', 'Beide 6203-2RS nacheinander von vorn auf den Exzenterzapfen Ø 16,9, bis an die Schulter. Nur am Innenring drücken.',
      [(QR('L6203H'), VORN, 80), (QR('L6203V'), VORN, 120)], sub=True),
    S(1, 'Lagerhülse', 'Hülse Wand 1,0 über beide 6203, Bund (innen Ø 35) nach vorn.',
      [(QR('Huelse'), VORN, 110)], ['Das Bild zeigt noch die alte Hülse mit Wand 2,5. Gültig ist Wand 1,0 (außen 42,4).'], sub=True),
    S(1, 'Distanzring', 'Ring auf den Lagerzapfen: breite Seite zu den 6203, Bund nach vorn. Er bleibt lose.',
      [(QR('Ring'), VORN, 110)], sub=True),
    S(1, 'Schläuche einlegen', 'Zwei Stränge quer zur Welle, je einer zwischen Lager und Amboss (oben Zufuhr, unten Ablass). Von vorn an beiden Amboss-Enden zwischen die Führungsstege drücken, Welle in Neutralstellung. QV hi: 6/12, QV lo: 8/14. Geht nur jetzt bequem, solange der Steg fehlt.<br><b>Prüfen:</b> mittig unter der Lagerbahn, nicht verdreht.',
      [], ['Mit Hülse 1,0: Spalt zu ≈ 4,0, offen ≈ 11,0, neutral ≈ 7,5. Auch 6/12 öffnet nicht ganz (12 > 11), 8/14 bleibt 3 gedrückt.',
           'Die 2 Stränge durch QV lo sind im Plan durchgehende Stücke (172 und 223 lang) und hängen dann lang heraus.'], sl=(4, 5), sub=True),
    S(1, 'Lager 6200 in den Steg, Steg aufsetzen', '6200 von vorn in die Nabe des Stegs drücken (nur am Außenring), bis es hinten anliegt. Steg mit den Anschlagleisten nach hinten über die Amboss-Stirnseiten, 4 × M3 × 12 über Kreuz handfest.<br><b>Nie ohne Steg fahren.</b>',
      [(QR('Steg'), VORN, 90), (QR('L6200'), VORN, 130)], ['Steg ist 7,2 dick, M3 × 12 greift nur 4,8 in den Amboss. M3 × 16 hätte Platz, belegt ist nur M3 × 12.'], sub=True),
    S(1, 'M8 × 70 eindrehen', 'M8 × 70 (DIN 933) von vorn durch das 6200 in die Welle. Die letzten 12 mm schneidet sie selbst, langsam mit dem Akkuschrauber-Aufsatz. Anziehen, bis der Kopf am Innenring anliegt und das Spiel weg ist.<br><b>Prüfen:</b> Welle dreht 360° ohne Hakeln.',
      [(QR('M8'), VORN, 150)], ['Kein Anzugsmoment belegt.'], sub=True),
    S(1, 'Getriebe-Einheit: Motor, Ritzel, Getriebeplatte', 'Motor mit 4 × M3 × 10 von vorn durch die Getriebeplatte, Stecker nach unten. Ritzel mit dem runden Einlauf zum Motor aufschieben, M5 × 8 einmal ein-, aus- und wieder eindrehen, auf der Abflachung handfest. Einheit von hinten ansetzen, Ritzel fädelt ins Hohlrad, 4 × M3 × 12 von vorn durch die Bodenplatte in die Pfosten.',
      [(QR('Getriebeplatte'), HINTEN, 70), (QR('Ritzel'), HINTEN, 110), (QR('Nema'), HINTEN, 150)], ['M3 × 10 am Motor ist abgeleitet (M3 × 8 + 2 länger), Gewindetiefe im Motor nicht belegt.', 'Motorkabel erst im Kasten. ' + AUS], sub=True),
    S(1, 'Tischtest', 'Von Hand am Hohlrad 360° drehen: kein Hakeln. Spalt Hülse–Amboss: zu ≈ 4,0, offen ≈ 11,0, neutral ≈ 7,5. Mit Schlauch: in der Zu-Stellung dicht (durchblasen). Das ist der wichtigste Test.',
      [], ['8/14 im QV lo ist ungeprüft: Der Rahmen ist für 6/12 ohne Hülse ausgelegt.'], sub=True),
    # ---------------- Kapitel 2 ----------------
    S(2, 'Wanne rechts, Einschmelzmuttern', '25 Einschmelzmuttern M3 × 4 in die Bodendome (16 Riegel, 4 Träger, 5 Naht), 8 in die linke Naht-Rippe. Senkrecht, bündig, nicht tiefer als 4.',
      [(['p2WanneR'], OBEN, 80)], ['Unter den Domen bleiben nur 1,4 Boden. Zu lange Schrauben drücken durch.']),
    S(2, 'Wanne links ansetzen und verschrauben', 'Lasche der linken Hälfte in die Aussparungen der rechten schieben. Erst alles lose: 3 Bodenschrauben (Y −128, −100, 20), 5 Wandschrauben von außen, 3 Querschrauben von rechts durch das Rippenpaar. Dann handfest, Boden zuerst. Die 2 Bodenschrauben Y −60 / −20 bleiben frei für den Bock unten.',
      [(['p2WanneL'], LINKS, 120)], ['Schraubenlängen nicht belegt. Gerechnet: Boden M3 × 6, Wand M3 × 10, quer M3 × 8.', 'Stützreste unter der Bodenlasche links vorher entfernen (dort ist ein Loch gerissen).']),
    # ---------------- Kapitel 3 ----------------
    S(3, 'DC-Buchse', '2 Adern anlöten, Buchse von außen durch das Loch Ø 8,2 hinten links unten, Mutter innen. Sie liegt später hinter dem Motor von QV hi.',
      [(['p2Buchse12V'], HINTEN, 80)], ['Maße der Buchse sind Schätzwerte. Länge und Querschnitt der Adern nicht belegt.']),
    S(3, 'Blende Ablass', 'Von außen in das Fenster hinten Mitte. 4 × M3 von außen, Muttern innen. hi (6/12) links bei X −7,5, lo (8/14) rechts.',
      [(['p3BlendeAblass'], HINTEN, 80)], ['Länge nicht belegt, gerechnet M3 × 12 + Mutter.', 'Vorher prüfen: keine Stützen in den Kanälen (durchblasen).']),
    S(3, 'Blende Eingang', 'Von außen in das Doppelfenster hinten links. Der Arm mit der Klemme geht mit durchs Fenster. 4 × M3 von außen, Muttern innen. Innen: hi (Tülle Ø 8) links, lo (Tülle Ø 10) rechts.',
      [(['p3BlendeEingang'], HINTEN, 100)]),
    S(3, 'Blende Patient (von innen)', 'Von innen an die Frontwand links unten: CPAP-Stutzen voraus gerade nach vorn schieben, 0,5 Luft an der Ecksäule (Stand 03.12.). 2 × M3 selbstschneidend von außen in die Dome der Blende.',
      [(['p3BlendePatient'], HINTEN, 70)], ['Länge gerechnet M3 × 10. Wackelt die Blende: 2 Löcher links nachbohren.', 'Die Blende vom 02.12. passt nicht, neu drucken: produktkasten_v3_fable_blende_patient.3mf.']),
    S(3, 'Pico an die linke Wand', '4 × M2,5 selbstschneidend waagerecht von rechts in die 4 Bolzen. Jetzt, weil der Weg später durch QV hi und die Schläuche versperrt ist.',
      [(['p2Pico'], RECHTS, 90)], ['Länge der M2,5 nicht belegt (Development-Wand: M2,5 × 6).']),
    # ---------------- Kapitel 4 ----------------
    S(4, 'Riegel unten L + R', 'Riegel mit den Taschen auf je 8 Bodendome, je 8 × M3 von oben handfest. Links der V3-Riegel (ausgeklinkt), rechts der V2-Riegel.',
      [(['p3RiegelUL', 'p2RiegelUR'], OBEN, 90)], ['Länge nicht belegt, gerechnet M3 × 6.']),
    S(4, 'QV lo einsetzen (rechts)', 'Fronthälfte von vorn an den Riegel, Hohlrad in den Ausschnitt. 2 × M3 × 20 von hinten in die unteren Amboss-Ecken, dann die Getriebe-Einheit ansetzen (4 × M3 × 12 von vorn in die Pfosten).',
      [(QR(*FRONT), VORN, 110), (QR(*GETR), OBEN, 130)],
      ['Geht rechnerisch so nicht auf: Die Getriebe-Einheit (≈ 70 lang, ≈ 20 Einfädelweg) passt nicht hinter den Riegel (≈ 76 bis zur Rückwand). Komplett von oben abgesenkt verdeckt die Getriebeplatte die 2 unteren M3 × 20. Erst trocken proben (Anleitung 1.7, Probe A mit M3 × 20 DIN 933 Sechskant).',
       'Im Bild kommt die Getriebe-Einheit von oben. Das ist nur die Darstellung, kein geprüfter Weg.'], sl=(4, 5)),
    S(4, 'QV hi einsetzen (links)', 'Wie QV lo. Danach prüfen: Hohlrad dreht frei im Ausschnitt, Motor berührt die Rückwand nicht, DC-Buchse und Eingangsblende bleiben frei.',
      [(QL(*FRONT), VORN, 110), (QL(*GETR), OBEN, 130)], ['Gleicher offener Punkt wie bei QV lo.', 'hi-Schläuche laufen später 1,0 neben der Getriebeplatte links.'], sl=(2, 3)),
    S(4, 'Riegel oben L + R', 'Von oben aufstecken, je 2 × M3 × 20 von hinten in die oberen Amboss-Ecken (über der Getriebeplatte erreichbar). Die Riegel oben hängen nur am QV.',
      [(['p3RiegelOL', 'p3RiegelOR'], OBEN, 80)]),
    # ---------------- Kapitel 5 ----------------
    S(5, 'OCS-Träger', 'Mit den Taschen auf die 4 Dome (Y −72), 4 × M3 von oben.<br><b>Prüfen:</b> steht senkrecht, Zungen federn nicht zu stark.',
      [(['p3Traeger'], OBEN, 90)], ['Schraubenlänge nicht belegt.']),
    S(5, 'Steckhalter hi, lo, mix', 'hi und lo an den Träger, mix an die Frontwand. Je 2 × M3 + Mutter.',
      [(['p2OCSHalterHi', 'p3OCSHalterLo', 'p2OCSHalterMix'], OBEN, 80)], ['Längen nicht belegt (Development-Wand: M3 × 16). Welche Version von Halter mix und lo gedruckt ist, ist unklar.']),
    S(5, 'OCS einsetzen', 'Stecker vorher einstecken. Alle drei hochkant, Tüllen oben, bis die Rastwülste einschnappen.',
      [(['p2OCSHi', 'p3OCSLo', 'p2OCSMix'], OBEN, 90)]),
    S(5, 'Bock unten', 'Platte auf die Riegelfüße, 2 längere M3 durch Bock und Lasche in die Naht-Dome Y −60 / −20.',
      [(['p3BockUnten'], OBEN, 80)], ['Länge nicht belegt.']),
    S(5, 'Bock oben und Böcke außen', 'Bock oben: Flansch in die Lücke zwischen den QV-Platten, 2 × M3 in die Riegel oben. Böcke außen: je 1 × M3 in das linke Ende von Riegel oben L und unten L.',
      [(['p3BockOben'], VORN, 80), (['p3BockWhiao', 'p3BockWhiau'], VORN, 80)]),
    S(5, 'Halter an den Träger-Zungen', 'Halter Winkel lo vorn und Halter Reduzierer, je 1 × M3.',
      [(['p3HalterWlovorn', 'p3HalterRedlo'], OBEN, 70)]),
    S(5, 'Halter T-Stück Mix und Halter Y lo', 'T-Halter als Schuh auf das Naht-Rippenpaar vorn drücken, Y-lo-Halter mit der Nut auf die Wandrippe hinten bei X 66,4. Beide ohne Schraube.',
      [(['p3HalterTmix', 'p3HalterYlo'], OBEN, 80)], ['0,1 Luft je Seite. Sitzt es nicht fest: ein Tropfen Kleber. Klemmen sind auf geschätzte Bürkle-Maße ausgelegt, Material der Halter-Platte unklar (PETG verlangt).']),
    # ---------------- Kapitel 6 ----------------
    S(6, 'Ablass lo (P, 8/14, 100)', 'Vom Winkel W_lo_unten durch den Mittelkanal auf die Ablassblende lo. Winkel in den Bock unten clipsen.', sl=(13,), bu=('W_lo_unten',)),
    S(6, 'Ablass hi (G, 6/12, 103)', 'Vom Winkel W_hi_unten durch den Mittelkanal auf die Ablassblende hi.', sl=(12,), bu=('W_hi_unten',)),
    S(6, 'Y lo und QV lo unten (O, 8/14, 223)', 'Y lo in den Halter clipsen (30° gekippt). Das freie Ende des unteren QV-lo-Strangs auf Z 37,5 nach rechts, durch die Gasse X 136,5 nach hinten, auf Arm 2 des Y.',
      warn=['Bögen unter der Regel (R 22, R 22, R 20 statt 28). Knickt der Schlauch: weiterer Winkel 8707-0008.'], sl=(19, 20), bu=('Y_lo',)),
    S(6, 'QV lo oben (N, 8/14, 172)', 'Vom Arm 1 des Y lo im U-Bogen durch die rechte Gasse in den oberen Durchgang von QV lo.', sl=(11,)),
    S(6, 'Eingang lo (M, 8/14, 212)', 'Auf die glatte Tülle Ø 10, senkrecht hoch auf Z 113, quer hinter den QVs nach rechts, 30° abwärts in den Stamm des Y lo.<br><b>Prüfen:</b> liegt nicht auf den Motoren, 1,8 Abstand zur späteren Pi-Platte.', sl=(21, 22)),
    S(6, 'Eingang hi und Y hi (A, 6/12, 23)', 'A auf die glatte Tülle Ø 8, Y hi aufstecken und von links in die Klemme am Blenden-Arm schnappen.',
      warn=['Y-Stamm endet 0,5 vor der Tüllenspitze.'], sl=(1,), bu=('Y_hi',)),
    S(6, 'QV hi außen (B 44, C 41, 6/12)', 'Von den Armen des Y hi je ein Bogen in die Winkel W_hi_ao / W_hi_au, Winkel in die Böcke außen clipsen.',
      warn=['Schläuche 1,0 neben der Getriebeplatte, unterer Bogen nur 0,8 gerade vor dem Winkel.'], sl=(9, 10), bu=('W_hi_ao', 'W_hi_au')),
    S(6, 'Zufuhr hi (F, 6/12, 80)', 'Vom Winkel W_hi_oben (im Bock oben) zum Einlass des OCS hi.', sl=(18,), bu=('W_hi_oben',)),
    S(6, 'Zufuhr lo (Q 33, R 34 in 8/14; H 85 in 6/12)', 'W_lo_oben → Q → W_lo_vorn → R → Reduzierer → H → OCS lo. Winkel und Reduzierer in ihre Halter clipsen.',
      warn=['Maße des Reduzierers sind geschätzt.'], sl=(6, 7, 14), bu=('W_lo_oben', 'W_lo_vorn', 'Red_lo')),
    S(6, 'Mix (I 84, J 116, K 22, 6/12)', 'I vom OCS lo und J vom OCS hi auf das T, T in den Halter, K zum OCS mix.', warn=['Maße des T sind geschätzt.'], sl=(15, 17, 8), bu=('T_mix',)),
    S(6, 'Patient (L, 6/12, 84)', 'Vom OCS mix zur Winkeltülle der Patientenblende. Zum Schluss Kabelbinder auf die OCS-Tüllen.<br><b>Prüfen:</b> kein Knick, nichts unter Zug, alles bis zum Anschlag gesteckt.',
      warn=['Ob die Planlängen die Stecktiefe enthalten (14 / 16 je Ende), ist ungeprüft. Mit Zugabe schneiden.'], sl=(16,)),
    # ---------------- Kapitel 7 ----------------
    S(7, 'Step-down', 'Vorn rechts zwischen die Leisten stecken, USB oben, Klemmen unten.', [(['p2Wandler5V'], OBEN, 90)], ['Halterung ist Konzept, Maße am Teil prüfen.']),
    S(7, '2 WAGO', 'In die 2 Rahmen vorn, Einführseite nach hinten. Adern der DC-Buchse anschließen.', [(['p2Wago1', 'p2Wago2'], OBEN, 70)]),
    S(7, 'Verdrahten und Motorkabel', '12 V von der Buchse über die WAGO zu Pico und Step-down, 5 V per USB zu Pi und Display. Motorkabel an beide Motoren (Stecker unten) und an den Pico.<br><b>' + AUS + '</b>',
      warn=['Verdrahtungsplan steht nicht im CAD-Repo. Welcher Motor an welchen Pico-Treiber kommt, ist nicht belegt.', 'Im Kasten gibt es keinen Schalter: immer das Netzteil ziehen.']),
    S(7, 'Pi-Träger', 'Flach über QV lo: Platte auf Riegel oben R, 2 × M3 von oben, 2 Laschen mit M2,5 waagerecht auf die oberen Pi-Bolzen der rechten Wand.',
      [(['p3PiTraeger'], OBEN, 100)], ['Die 2 Laschen-Schrauben sind mit geradem Schraubendreher nicht erreichbar (QV lo und Schläuche im Weg). Vor Kapitel 6 trocken proben, Winkelschrauber bereitlegen.', 'Danach kommt man von oben nicht mehr an QV lo, Y lo und die rechte Gasse.']),
    S(7, 'Pi auf 4 Hülsen', 'Pi über die 4 losen Hülsen Ø 6 × 3 auf den Träger, 4 × M2,5 + Mutter. USB zum Pico und Display-Kabel stecken.',
      [(['p3PiHuelse1', 'p3PiHuelse2', 'p3PiHuelse3', 'p3PiHuelse4'], OBEN, 60), (['p3Pi'], OBEN, 100)], ['Kabelwege zum Display sind nicht modelliert.']),
    # ---------------- Kapitel 8 ----------------
    S(8, 'Rahmen links mit Mulde', '6 Einschmelzmuttern in die Dome des Rahmens links. Mulde mit 6 × M3 × 8 von unten, Klötzchen mit 2 × M3 × 10 von oben durch den Mulden-Boden.',
      [(['p2RahmenL'], OBEN, 150), (['p2Mulde', 'p2MuldeKlotz'], OBEN, 100)]),
    S(8, 'Display, Klappe, Scharniere', 'Display mit 4 × M2,5 in die Klappe, 2 Reibscharniere an Klappe und Mulde.<br><b>Prüfen:</b> öffnet bis 90° und bleibt stehen.',
      [(['p2Klappe', 'p2Display', 'p2DisplayStecker', 'p2Scharnier1', 'p2Scharnier2'], OBEN, 200)], ['Typ und Schrauben der Reibscharniere nicht belegt (Platzhalter).']),
    S(8, 'Rahmen rechts, Rahmen aufsetzen', 'Rahmen rechts mit 3 × M3 × 8 auf die Lasche des linken. Display-Kabel stecken. Rahmen aufsetzen: 4 × M3 × 16 in die Ecksäulen, 2 × M3 × 12 waagerecht von außen bei X −30.',
      [(['p2RahmenR'], OBEN, 150)], ['Die Mulde beginnt nur 1,7 über den Riegeln oben: kein Kabel, kein Schlauch darf dort aufliegen.']),
    # ---------------- Kapitel 9 ----------------
    S(9, 'Erste Inbetriebnahme', '1. Sichtprüfung: Schläuche, Kabel frei von Hohlrädern.<br>2. Ohne Netzteil: kein Kurzschluss 12 V / 5 V.<br>3. Motorkabel prüfen. <b>' + AUS + '</b><br>4. Netzteil an: 5 V messen, Pi bootet, Display, Pico.<br>5. Jedes QV einzeln langsam fahren: Richtung, Neutral, Endlagen, Dichtheit.<br>6. Dichtheit gesamt.',
      warn=['Für diesen Kasten gibt es noch keine belegte Inbetriebnahme-Anleitung. Reihenfolge von Prüfungen, keine Sollwerte.']),
]

# Explosion des Quetschventils: (Nr. wie in qv_explosion.png, Name, Teile, Richtung, Weg in mm bei 100 %)
EXPLO = [
    (1, 'M8 × 70', ('M8',), VORN, (290,)), (2, 'Lager 6200', ('L6200',), VORN, (205,)), (3, 'Steg 6200', ('Steg',), VORN, (180,)),
    (4, 'Distanzring', ('Ring',), VORN, (165,)), (5, 'Lagerhülse', ('Huelse',), VORN, (150,)), (6, 'Lager 6203 (2 ×)', ('L6203V', 'L6203H'), VORN, (120, 100)),
    (7, 'Amboss (2 ×)', ('AmbossO', 'AmbossU'), VORN, (15, 15)), (8, 'Welle', ('Welle',), VORN, (50,)), (9, 'Bodenplatte', ('Platte',), VORN, (0,)),
    (10, 'Hohlrad', ('Hohlrad',), HINTEN, (25,)), (11, 'Ritzel', ('Ritzel',), HINTEN, (60,)), (12, 'Getriebeplatte', ('Getriebeplatte',), HINTEN, (85,)),
    (13, 'NEMA 17', ('Nema',), HINTEN, (115,)),
]

teile = [p for p in F.teile() if getattr(p, 'zustand', None) in (None, 'zu') and not p.name.endswith('Frei')]
namen = {p.name for p in teile}
for s in SCHRITTE:
    for g in s['neu']:
        fehlt = [n for n in g['p'] if n not in namen]
        assert not fehlt, 'unbekannte Teile in Schritt %r: %s' % (s['t'], fehlt)
benutzt = {n for s in SCHRITTE if not s['sub'] for g in s['neu'] for n in g['p']}
print('Teile ohne Schritt:', sorted(namen - benutzt) or 'keine')
D = []
for p in teile:
    m = netz.build(p)
    D.append(dict(n=p.name, l=p.label, c='#%02x%02x%02x' % tuple(int(255 * c) for c in p.col[:3]), d=bool(p.printed), g=p.name.startswith(('p2Wanne', 'p2Rahmen')),
                  v=np.round(m.vertices, 2).ravel().tolist(), i=m.faces.ravel().tolist()))
print('%d Teile vernetzt (%.1f s)' % (len(D), time.time() - t0), flush=True)
grenzen = {d['n']: (np.array(d['v']).reshape(-1, 3).min(0), np.array(d['v']).reshape(-1, 3).max(0)) for d in D if d['n'].startswith('p2QVR')}
EX = []
for nr, text, kurz, d, wege in EXPLO:
    tl = []
    for k, a in zip(kurz, wege):
        lo, hi = grenzen['p2QVR' + k]
        tl.append(dict(n='p2QVR' + k, d=list(d), a=a, p=[round(float((lo[0] + hi[0]) / 2), 1), round(float((lo[1] + hi[1]) / 2), 1), round(float(hi[2]), 1)]))
        print('  Explosion %2d %-16s Y %7.1f .. %7.1f' % (nr, k, lo[1] + d[1] * a, hi[1] + d[1] * a))
    EX.append(dict(nr=nr, t=text, teile=tl))
assert {t['n'] for e in EX for t in e['teile']} == set(QR(*FRONT, *GETR)), 'EXPLO deckt nicht alle QV-Teile ab'
EX_ZTOP = round(float(max(g[1][2] for g in grenzen.values())), 1)
erg, f_route = SP.verlegen()
bu_nr = {n: nr for nr, n in SP.BUERKLE}
DATA = dict(
    teile=D, kapitel=KAPITEL, schritte=SCHRITTE, explo=EX, exZ=EX_ZTOP, stand=time.strftime('%d.%m.%Y %H:%M'),
    kapseln=[dict(n=n, nr=bu_nr.get(n, ''), p0=list(map(float, a)), p1=list(map(float, b)), r=float(r)) for n, a, b, r in SP.KAPSELN],
    schlaeuche=[dict(n=s['name'], pts=np.round(SP.dicht(s['kurve'], 2.0), 2).tolist(), r=SP.SCHL[s['gr']]['r'], c=SP.SCHL[s['gr']]['col'],
                     g=SP.SCHL[s['gr']]['name'], L=round(s['L'])) for s in erg])

HTML = r"""<!doctype html><html lang="de"><head><meta charset="utf-8"><title>Aufbau IHHT-Gasmischer V3 (fable)</title>
<style>
html,body{margin:0;height:100%;overflow:hidden;font:14px -apple-system,Helvetica,Arial,sans-serif;background:#f3f4f6;color:#222}
.p{position:absolute;background:rgba(255,255,255,.95);border-radius:8px;box-shadow:0 1px 6px rgba(0,0,0,.2);box-sizing:border-box}
#liste{left:8px;top:8px;width:270px;max-height:calc(100% - 16px);overflow:auto;padding:8px 10px}
#liste h1{font-size:15px;margin:0 0 2px}#liste h2{font-size:13px;margin:10px 0 2px;color:#444;cursor:pointer}
#liste div.s{padding:2px 6px;border-radius:4px;cursor:pointer;font-size:13px}#liste div.s:hover{background:#e8eefc}
#liste div.s.an{background:#1f6feb;color:#fff}#liste div.s.w::after{content:" ⚠";}
#text{right:8px;top:8px;width:380px;max-width:calc(100% - 300px);max-height:calc(100% - 70px);overflow:auto;padding:10px 12px}
#text h3{margin:0 0 2px;font-size:16px}#text .k{color:#666;font-size:12px}#text p{margin:6px 0;line-height:1.4}
.warn{background:#fff4d6;border-left:4px solid #e0a100;padding:5px 8px;margin:6px 0;border-radius:3px;font-size:13px;line-height:1.35}
#nav{right:8px;bottom:8px;padding:6px 8px;display:flex;gap:6px;align-items:center}
button{font:inherit;padding:5px 12px;border-radius:5px;border:1px solid #999;background:#fff;cursor:pointer}button.h{background:#1f6feb;color:#fff;border-color:#1f6feb}
#teil{left:286px;bottom:8px;padding:6px 10px;max-width:calc(100% - 700px);font-size:13px}
small{color:#666}
.p{z-index:2}
#exp{margin-top:8px;padding-top:8px;border-top:1px solid #ddd;display:none}
#exp .z{display:flex;gap:8px;align-items:center}#exp input[type=range]{flex:1;min-width:60px}
#exp img{width:100%;margin-top:8px;border:1px solid #ccc;border-radius:4px;cursor:zoom-in;display:block}
#exp table{border-collapse:collapse;font-size:12px;margin-top:6px;width:100%}#exp td{padding:1px 4px;cursor:pointer}#exp td:first-child{text-align:right;font-weight:600;width:22px}
#exp tr:hover td,#exp tr.an td{background:#e8eefc}
#lab{position:absolute;left:0;top:0;width:100%;height:100%;pointer-events:none;z-index:1;overflow:hidden}
#lab svg{position:absolute;left:0;top:0;width:100%;height:100%}
#lab .lb{position:absolute;transform:translate(-50%,-100%);background:#fff;border:1px solid #222;border-radius:10px;padding:1px 7px;font-size:12px;font-weight:600;white-space:nowrap}
#lab .lb.an{background:#1f6feb;color:#fff;border-color:#1f6feb}
#gross{position:fixed;inset:0;background:rgba(0,0,0,.8);z-index:9;display:none;cursor:zoom-out;align-items:center;justify-content:center}
#gross img{max-width:96%;max-height:96%;background:#fff}
</style></head><body>
<div id="liste" class="p"><h1>Aufbau Gasmischer V3</h1><small id="stand"></small><div id="schritte"></div></div>
<div id="text" class="p"><div id="txt"></div><div id="exp">
<div class="z"><button id="exb">Explosion</button><input type="range" id="exs" min="0" max="100" value="0"><label><input type="checkbox" id="exn" checked> Nummern</label></div>
<small>Fährt alle Teile des Ventils entlang der Wellenachse auseinander. Vorn = Steg, hinten = Motor. Teil oder Zeile anklicken.</small>
<table id="ext"></table>
<img id="exi" src="anleitung/qv_explosion.png" alt="Explosion Quetschventil" title="Zum Vergrößern anklicken">
<small>Bild: ansicht/anleitung/qv_explosion.png (Hülse dort noch Wand 2,5)</small></div></div>
<div id="lab"><svg id="labs"></svg></div><div id="gross"><img src="anleitung/qv_explosion.png" alt=""></div>
<div id="teil" class="p">Teil anklicken zeigt den Namen. Drehen: ziehen · Zoom: Rad · Schieben: Rechtsklick</div>
<div id="nav" class="p"><button id="zur">◀ Zurück</button><span id="nr"></span><button id="vor" class="h">Weiter ▶</button><button id="noch">Animation</button><button id="reset">Ansicht zurücksetzen</button></div>
<script src="https://cdn.jsdelivr.net/npm/three@0.128.0/build/three.min.js"></script>
<script src="https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/controls/OrbitControls.js"></script>
<script>
const D = __DATA__;
const scene = new THREE.Scene(); scene.background = new THREE.Color(0xf3f4f6);
const cam = new THREE.PerspectiveCamera(40, innerWidth / innerHeight, 1, 8000); cam.up.set(0, 0, 1);
const ren = new THREE.WebGLRenderer({antialias: true}); ren.setPixelRatio(devicePixelRatio); ren.setSize(innerWidth, innerHeight); document.body.appendChild(ren.domElement);
const ctl = new THREE.OrbitControls(cam, ren.domElement);
scene.add(new THREE.HemisphereLight(0xffffff, 0x777777, 0.95));
const dl = new THREE.DirectionalLight(0xffffff, 0.55); dl.position.set(-300, -500, 600); scene.add(dl);
const SICHT = {kasten: [[-300, -560, 430], [0, -48, 55]], qv: [[-130, -330, 190], [60, -15, 62]], explo: [[680, -515, 390], [60, -95, 62]]};
function sicht(name) { const s = SICHT[name]; cam.position.set(...s[0]); ctl.target.set(...s[1]); ctl.update(); }
// ---- Objekte: obj[key] = {meshes, farbe, glas, name, label, main: {s, d, a}, sub: {s, d, a}}
const obj = {}, pick = [];
function neuObj(key, name, label, farbe, glas) { return obj[key] = {key, name, label, farbe: new THREE.Color(farbe), glas, meshes: [], main: null, sub: null}; }
function addMesh(o, geo, pos, quat) {
  const m = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({color: o.farbe, roughness: .75, flatShading: !o.rund, transparent: true, side: THREE.DoubleSide}));
  if (pos) m.position.copy(pos); if (quat) m.quaternion.copy(quat);
  m.userData = {o, base: m.position.clone()}; m.visible = false; scene.add(m); o.meshes.push(m); pick.push(m);
}
for (const t of D.teile) {
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(t.v, 3)); g.setIndex(t.i); g.computeVertexNormals();
  addMesh(neuObj(t.n, t.n, t.l + (t.d ? ' · Druckteil' : ' · Kaufteil (Ersatzkörper)'), t.c, t.g), g);
}
for (const c of D.kapseln) {
  const o = obj['bu_' + c.n] || neuObj('bu_' + c.n, c.n, 'Bürkle ' + c.nr + ' (gekauft, PP)', c.n.startsWith('Red') ? '#9467bd' : '#d62728', false); o.rund = true;
  const a = new THREE.Vector3(...c.p0), b = new THREE.Vector3(...c.p1), L = a.distanceTo(b);
  if (L > 1e-6) addMesh(o, new THREE.CylinderGeometry(c.r, c.r, L, 20), a.clone().add(b).multiplyScalar(.5), new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.clone().sub(a).normalize()));
  for (const p of [a, b]) addMesh(o, new THREE.SphereGeometry(c.r, 14, 10), p);
}
D.schlaeuche.forEach((s, i) => {
  const o = neuObj('sl_' + (i + 1), 'Strang ' + (i + 1) + ': ' + s.n, 'Silikonschlauch ' + s.g + ', Planlänge ' + s.L + ' mm', s.c, false); o.rund = true;
  addMesh(o, new THREE.TubeGeometry(new THREE.CatmullRomCurve3(s.pts.map(p => new THREE.Vector3(...p))), Math.max(8, s.pts.length * 2), s.r, 12, false));
});
D.schritte.forEach((st, si) => {
  const setze = (key, d, a) => { const o = obj[key]; if (!o) return; const e = {s: si, d: new THREE.Vector3(...d), a}; if (st.sub) { if (!o.sub) o.sub = e; } else if (!o.main) o.main = e; };
  st.neu.forEach(g => g.p.forEach(n => setze(n, g.d, g.a)));
  st.sl.forEach(i => setze('sl_' + i, [0, 0, 1], 45));
  st.bu.forEach(n => setze('bu_' + n, [0, 0, 1], 45));
});
// ---- Explosion Quetschventil (nur Kapitel 1): o.ex = {nr, t, d, a}, exF = 0 (zusammen) .. 1 (ganz auseinander)
let exF = 0, exZiel = null, exGew = 0;
const exLab = [], labs = document.getElementById('labs'), lab = document.getElementById('lab'), SVG = 'http://www.w3.org/2000/svg';
D.explo.slice().sort((a, b) => (a.teile[0].p[1] + a.teile[0].d[1] * a.teile[0].a) - (b.teile[0].p[1] + b.teile[0].d[1] * b.teile[0].a)).forEach((e, i) => {
  const el = document.createElement('div'); el.className = 'lb'; el.textContent = e.nr + ' ' + e.t; lab.appendChild(el);
  const L = {nr: e.nr, el, h: D.exZ + 16 + (i % 3) * 17, teile: e.teile.map(t => {
    obj[t.n].ex = {nr: e.nr, t: e.t, d: new THREE.Vector3(...t.d), a: t.a};
    const li = document.createElementNS(SVG, 'line'), pu = document.createElementNS(SVG, 'circle');
    li.setAttribute('stroke', '#222'); li.setAttribute('stroke-width', '1'); pu.setAttribute('r', '3.2'); pu.setAttribute('fill', '#111'); pu.setAttribute('stroke', '#fff');
    labs.appendChild(li); labs.appendChild(pu);
    return {p: new THREE.Vector3(...t.p), d: new THREE.Vector3(...t.d), a: t.a, li, pu};
  })};
  exLab.push(L);
});
document.getElementById('ext').innerHTML = D.explo.map(e => '<tr data-nr="' + e.nr + '"><td>' + e.nr + '</td><td>' + e.t + '</td></tr>').join('');
function exWahl(nr) {   // Nummer hervorheben (Teil, Fähnchen, Tabellenzeile)
  exGew = nr;
  document.querySelectorAll('#ext tr').forEach(tr => tr.classList.toggle('an', +tr.dataset.nr === nr));
  exLab.forEach(L => L.el.classList.toggle('an', L.nr === nr));
  for (const o of Object.values(obj)) if (o.ex) o.meshes.forEach(m => m.material.emissive.setHex(o.ex.nr === nr ? 0x553300 : 0));
}
function exFarbe() {    // Darstellung im Explosionsmodus: alle QV-Teile in Eigenfarbe, Teile des aktuellen Schritts grün, Rest aus
  for (const o of Object.values(obj)) for (const m of o.meshes) {
    m.visible = !!o.ex; if (!o.ex) continue;
    m.material.color.copy(o.neu ? NEU : o.farbe); m.material.opacity = 1; m.material.depthWrite = true;
    m.material.emissive.setHex(o.ex.nr === exGew ? 0x553300 : 0);
  }
}
function exSetze(f) {
  const war = exF; exF = Math.min(1, Math.max(0, f)); document.getElementById('exs').value = Math.round(exF * 100);
  document.getElementById('exb').classList.toggle('h', exF > 0); document.getElementById('exb').textContent = exF > 0 ? 'Zusammenfahren' : 'Explosion';
  if (exF > 0 && war === 0) exFarbe();
  if (exF === 0 && war > 0) { exGew = 0; exWahl(0); zeige(akt, false); }
}
const tmpV = new THREE.Vector3(), tmpW = new THREE.Vector3();
function exLabels() {
  const an = exF > 0.02 && document.getElementById('exn').checked;
  lab.style.display = an ? '' : 'none'; if (!an) return;
  lab.style.opacity = Math.min(1, exF * 5);
  const bild = v => { v.project(cam); return [(v.x + 1) / 2 * innerWidth, (1 - v.y) / 2 * innerHeight, v.z < 1]; };
  for (const L of exLab) {
    tmpW.set(0, 0, 0);
    const pts = L.teile.map(t => { const w = t.p.clone().addScaledVector(t.d, t.a * exF); tmpW.add(w); return w; });
    tmpW.multiplyScalar(1 / pts.length); tmpW.z = L.h;
    const [lx, ly, ok] = bild(tmpV.copy(tmpW));
    L.el.style.display = ok ? '' : 'none'; L.el.style.left = lx + 'px'; L.el.style.top = ly + 'px';
    L.teile.forEach((t, i) => {
      const [x, y] = bild(pts[i]);
      t.li.setAttribute('x1', lx); t.li.setAttribute('y1', ly); t.li.setAttribute('x2', x); t.li.setAttribute('y2', y);
      t.pu.setAttribute('cx', x); t.pu.setAttribute('cy', y); t.li.style.display = t.pu.style.display = ok ? '' : 'none';
    });
  }
}
// ---- Zustand
const GRAU = new THREE.Color(0xb9bec7), NEU = new THREE.Color(0x19a34a);
let akt = 0, t0 = 0, dauer = 1400;
function zeige(si, anim) {
  const st = D.schritte[si], alt = D.schritte[akt]; akt = si;
  if (!st.sub && exF > 0) { exF = 0; exZiel = null; exGew = 0; exSetze(0); }
  document.getElementById('exp').style.display = st.sub ? 'block' : 'none';
  if (!alt || alt.sub !== st.sub || anim === 'start') sicht(st.sub ? (exF > 0 ? 'explo' : 'qv') : 'kasten');
  t0 = anim === false ? -1e9 : performance.now();
  for (const o of Object.values(obj)) {
    const e = st.sub ? o.sub : o.main; o.e = e;
    o.sichtbar = !!e && e.s <= si; o.neu = !!e && e.s === si;
    const schl = o.key.startsWith('sl_') || o.key.startsWith('bu_');
    for (const m of o.meshes) {
      m.visible = o.sichtbar;
      m.material.color.copy(o.neu ? (schl ? o.farbe : NEU) : (schl ? o.farbe.clone().lerp(GRAU, .45) : (o.glas ? o.farbe.clone().lerp(GRAU, .5) : GRAU)));
      m.material.opacity = o.glas ? .28 : (o.neu ? 1 : (schl ? .75 : .6)); m.material.depthWrite = !o.glas;
      m.material.emissive.setHex(0);
    }
  }
  if (exF > 0) exFarbe();
  const kap = D.kapitel[st.k], nrIm = D.schritte.slice(0, si + 1).filter(x => x.k === st.k).length;
  document.getElementById('txt').innerHTML = '<div class="k">Kapitel ' + st.k + ': ' + kap + (st.sub ? ' · Unterbaugruppe am QV lo, 2 × bauen' : '') + '</div><h3>' + st.k + '.' + nrIm + ' ' + st.t + '</h3><p>' + st.x + '</p>' +
    st.w.map(w => '<div class="warn">⚠ offen: ' + w + '</div>').join('') + '<small>grün = neu in diesem Schritt · grau = schon verbaut</small>';
  document.getElementById('nr').textContent = (si + 1) + ' / ' + D.schritte.length;
  document.querySelectorAll('#schritte .s').forEach((el, i) => el.classList.toggle('an', i === si));
  const an = document.querySelector('#schritte .s.an'); if (an) an.scrollIntoView({block: 'nearest'});
  try { history.replaceState(null, '', '#' + (si + 1)); } catch (e) {}
}
function bewege() {
  const u = Math.min(1, Math.max(0, (performance.now() - t0) / dauer)), k = 1 - (1 - u) * (1 - u) * (1 - u);
  if (exZiel !== null) {   // Schalter: weich auf- bzw. zufahren, Kamera fährt mit
    const v = (performance.now() - exZiel.t) / 900, q = v >= 1 ? 1 : v * v * (3 - 2 * v), f = exZiel.von + (exZiel.nach - exZiel.von) * q;
    const A = SICHT[exZiel.nach ? 'qv' : 'explo'], B = SICHT[exZiel.nach ? 'explo' : 'qv'];
    cam.position.set(...A[0].map((a, i) => a + (B[0][i] - a) * q)); ctl.target.set(...A[1].map((a, i) => a + (B[1][i] - a) * q)); ctl.update();
    if (v >= 1) exZiel = null;
    exSetze(f);
  }
  exLabels();
  for (const o of Object.values(obj)) {
    if (exF > 0) { if (o.ex) for (const m of o.meshes) m.position.copy(m.userData.base).addScaledVector(o.ex.d, o.ex.a * exF); continue; }
    if (!o.sichtbar) continue;
    const off = o.neu ? o.e.a * (1 - k) : 0;
    for (const m of o.meshes) { m.position.copy(m.userData.base).addScaledVector(o.e.d, off); if (o.neu && (o.key.startsWith('sl_') || o.key.startsWith('bu_'))) m.material.opacity = .2 + .8 * k; }
  }
}
// ---- Liste
const liste = document.getElementById('schritte'); let kapAlt = 0, z = 0;
D.schritte.forEach((st, i) => {
  if (st.k !== kapAlt) { kapAlt = st.k; z = 0; const h = document.createElement('h2'); h.textContent = st.k + ' ' + D.kapitel[st.k]; h.onclick = () => zeige(i); liste.appendChild(h); }
  z++; const d = document.createElement('div'); d.className = 's' + (st.w.length ? ' w' : ''); d.textContent = st.k + '.' + z + ' ' + st.t; d.onclick = () => zeige(i); liste.appendChild(d);
});
document.getElementById('stand').textContent = 'Stand ' + D.stand + ' · Text: aufbauanleitung.md';
const geh = n => zeige(Math.min(D.schritte.length - 1, Math.max(0, akt + n)));
document.getElementById('vor').onclick = () => geh(1); document.getElementById('zur').onclick = () => geh(-1);
document.getElementById('noch').onclick = () => { t0 = performance.now(); };
document.getElementById('reset').onclick = () => sicht(D.schritte[akt].sub ? (exF > 0 ? 'explo' : 'qv') : 'kasten');
document.getElementById('exb').onclick = () => { exZiel = {t: performance.now(), von: exF, nach: exF > 0 ? 0 : 1}; };
document.getElementById('exs').oninput = e => { exZiel = null; exSetze(e.target.value / 100); };
document.getElementById('ext').onclick = e => { const tr = e.target.closest('tr'); if (!tr) return; if (exF === 0) exZiel = {t: performance.now(), von: 0, nach: 1}; exWahl(+tr.dataset.nr); };
const gross = document.getElementById('gross'); document.getElementById('exi').onclick = () => { gross.style.display = 'flex'; }; gross.onclick = () => { gross.style.display = 'none'; };
addEventListener('keydown', e => { if (e.key === 'ArrowRight' || e.key === ' ') { geh(1); e.preventDefault(); } else if (e.key === 'ArrowLeft') { geh(-1); e.preventDefault(); } });
// ---- Teil anklicken
const ray = new THREE.Raycaster(), maus = new THREE.Vector2(); let unten = null, gew = null;
ren.domElement.addEventListener('pointerdown', e => { unten = [e.clientX, e.clientY]; });
ren.domElement.addEventListener('pointerup', e => {
  if (!unten || Math.hypot(e.clientX - unten[0], e.clientY - unten[1]) > 4 || e.button !== 0) return;
  maus.set(e.clientX / innerWidth * 2 - 1, -e.clientY / innerHeight * 2 + 1); ray.setFromCamera(maus, cam);
  const hits = ray.intersectObjects(pick.filter(m => m.visible), false), t = hits.find(h => !h.object.userData.o.glas) || hits[0];
  if (gew) gew.meshes.forEach(m => m.material.emissive.setHex(0));
  if (!t) { gew = null; if (exF > 0) exWahl(0); return; }
  gew = t.object.userData.o; gew.meshes.forEach(m => m.material.emissive.setHex(0x553300));
  if (exF > 0 && gew.ex) exWahl(gew.ex.nr);
  const e2 = gew.main ? D.schritte[gew.main.s] : null;
  document.getElementById('teil').innerHTML = (gew.ex && D.schritte[akt].sub ? '<b>Nr. ' + gew.ex.nr + ' ' + gew.ex.t + '</b> · ' : '') + '<b>' + gew.name + '</b><br>' + gew.label + (e2 ? '<br><small>Einbau in Kapitel ' + e2.k + ': ' + e2.t + '</small>' : '');
});
addEventListener('resize', () => { cam.aspect = innerWidth / innerHeight; cam.updateProjectionMatrix(); ren.setSize(innerWidth, innerHeight); });
const start = Math.min(D.schritte.length, Math.max(1, parseInt(location.hash.slice(1)) || 1)) - 1;
zeige(start, 'start');
(function loop() { requestAnimationFrame(loop); bewege(); ren.render(scene, cam); })();
</script></body></html>"""
open(OUT, 'w').write(HTML.replace('__DATA__', json.dumps(DATA, separators=(',', ':'), ensure_ascii=False)))
print('%s (%.1f MB, %d Schritte, %.1f s)' % (os.path.abspath(OUT), os.path.getsize(OUT) / 1e6, len(SCHRITTE), time.time() - t0))
