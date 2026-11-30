# Waveshare 7HP-CAPQLED: 7", 1024 x 600, kapazitiver Touch über USB, HDMI (volle Größe), Strom 5 V über Micro-USB.
# Maße aus der Waveshare-Zeichnung 7HP-CAPQLED-Exterior-Size.jpg (Wiki, abgelesen 30.11.2026). Die Dicke steht dort
# nicht: STACK_T, BAUTEIL_T und LOCH_D sind Annahmen. Nachmessen, dann nur den Display-Deckel neu drucken.
# Lage im Display: x nach rechts, y nach oben (von vorn auf den Bildschirm gesehen), Mitte = Lochbild-Mitte.
# Buchsen sitzen hinten am rechten Rand (Foto der Rückseite: links) und zeigen nach rechts, Tasten am linken Rand.
B_LASCHEN, H_LASCHEN = 164.9, 124.27     # außen über die 4 Befestigungslaschen
LOCH_X, LOCH_Y = 156.9, 114.96           # Lochabstand
LOCH_D, LASCHE_D = 3.2, 7.0              # Annahme: M3 / M2,5 durch
B_GLAS, H_GLAS = 166.0, 100.0            # Deckglas (aus der Zeichnung)
B_PCB, H_PCB = 164.9, 107.0              # Platine ohne Laschen
B_AKTIV, H_AKTIV = 154.21, 85.92         # sichtbare Fläche 7" 16:9,4
STACK_T = 6.0                            # Annahme: Glas + LCD bis Platinen-Vorderseite
PCB_T = 1.6
BAUTEIL_T = 7.0                          # Annahme: höchstes Bauteil hinten (HDMI-Buchse)
TASTEN_RAND = 3.0                        # Tasten ragen links so weit über die Platine
# Buchsen am rechten Rand: (Name, Mitte ab Platinen-Oberkante, Breite y, Höhe z, Länge nach rechts x). Mit 90°-Winkelsteckern,
# die nach vorn zum Scharnier abgehen (Klappe, 30.11.2026); gerade Stecker + Knick bräuchten 45 / 32.
BUCHSEN = [('HDMI', 17.0, 22.0, 12.0, 15.0),
           ('Touch USB', 36.0, 11.0, 8.0, 12.0),
           ('Power USB', 51.0, 11.0, 8.0, 12.0)]
BUCHSE_TIEF = 3.25                       # Buchsenmitte unter der Platinen-Rückseite
