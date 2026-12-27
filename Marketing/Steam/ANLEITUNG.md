# Steam-Seite: was wohin gehört

## Texte (`Texte/`)
| Feld in Steamworks | Datei |
|---|---|
| Kurzbeschreibung, „Über dieses Spiel“ | `Seitentext_EN.txt` |
| Inhaltsfragebogen: Erwachseneninhalte und KI-Angabe | steht in der Datei ganz unten |

## Grafiken (`Grafiken/`)
| Feld | Datei |
|---|---|
| Header Capsule | `header_capsule_920x430.png` |
| Small Capsule | `small_capsule_462x174.png` |
| Main Capsule | `main_capsule_1232x706.png` |
| Vertical Capsule | `vertical_capsule_748x896.png` |
| Page Background (freiwillig) | `page_background_1438x810.png` |
| Library Capsule | `library_capsule_600x900.png` |
| Library Header | `library_header_920x430.png` |
| Library Hero (ohne Schrift, so verlangt) | `library_hero_3840x1240.png` |
| Library Logo (freigestellt) | `library_logo_1280x720.png` |
| Community Icon | `community_icon_184x184.jpg` |

## Screenshots (`Screenshots/en`)
Alle acht hochladen, Reihenfolge wie die Dateinummern.
Bei „für alle Altersgruppen geeignet“ mindestens vier ankreuzen: `06_zimmer`, `08_dateien`, `07_foto`, `05_handy`.

## Trailer (`Trailer/`)
- `Nightshift_Trailer_EN.mp4` (1080p, 30 Bilder, H.264 mit Ton).
- Vorschaubild: `Grafiken/trailer_vorschaubild_1920x1080.png`.
- Das Video liegt nur auf deinem Rechner, nicht auf GitHub (zu groß).

## Restliche Angaben
- **Genre:** Abenteuer, Indie
- **Tags:** Horror, Psychological Horror, First-Person, Story Rich, Atmospheric, Multiple Endings, Choices Matter, Singleplayer, Dark, Retro, Gore, Violent, Mature, Mystery, Detective, Hacking, Indie
- **Spielerzahl:** Einzelspieler. **Steuerung:** Tastatur und Maus (kein Controller ankreuzen).
- **Sprachen:** Deutsch und Englisch, jeweils Oberfläche und Untertitel. Keine Sprachausgabe.
- **Inhaltsfragebogen:** Gewalt und Blut ja, sexuelle Inhalte nein, flackerndes Licht ja.

### Systemanforderungen (geschätzt, nur auf einer RTX 4060 getestet)
| | Minimum | Empfohlen |
|---|---|---|
| Betriebssystem | Windows 10 (64 Bit) | Windows 11 |
| Prozessor | Intel i5-8400 / Ryzen 5 2600 | Intel i5-12400 / Ryzen 5 5600 |
| Arbeitsspeicher | 8 GB | 16 GB |
| Grafik | GTX 1060 6 GB / RX 580 | RTX 3060 / RX 6600 |
| DirectX | 12 | 12 |
| Speicherplatz | 1 GB | 1 GB |

## Das musst du selbst machen
1. Steamworks-Konto anlegen (Ausweis, Steuerangaben, Bankverbindung) und 100 US-Dollar für die App bezahlen. Danach gilt eine Wartezeit von 30 Tagen bis zur Veröffentlichung.
2. Den Inhaltsfragebogen ausfüllen. Daraus entsteht die deutsche Altersfreigabe; ohne sie wird das Spiel in Deutschland nicht angezeigt.
3. Die Seite zur Prüfung einreichen (dauert einige Werktage) und dann mindestens zwei Wochen als „Demnächst“ online lassen. Je früher, desto mehr Wunschlisten.
4. DLSS und NVIDIA auf der Shopseite weglassen, solange NVIDIAs Freigabe fehlt.

## Vor dem Start noch klären
- Die KI-Angabe lesen: Sie muss zu dem passen, was du selbst noch änderst.
- Das Minispiel „Blocks“ ist sehr nah an Tetris.
- Ob der Name „Nightshift: Archive 4“ frei ist, ist nicht geprüft.
- Gewerbe und Steuern.

## Neu aufnehmen nach Änderungen am Spiel
In Unity Play drücken, dann Menü *Nachtschicht → Steam* (Bildvorlagen, Screenshots, Trailer). Die Game-Ansicht währenddessen offen lassen. Danach für die Grafiken mit Schrift:

```powershell
python Tools/steam_grafik.py
```
