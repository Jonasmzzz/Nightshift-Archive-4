# Nightshift: Archive 4

Spieltitel auf Englisch (seit 24.12.2026, früher „Nachtschicht: Archiv 4“). Spieltexte bleiben deutsch; Namespace `Nachtschicht`, Editor-Menü und Projektordner behalten den alten Namen.

First-Person-Alltags-/Psycho-Horror in Unity (Ziel-Spielzeit 45–60 Min., modular erweiterbar).
Sprache mit dem Nutzer und im Spiel: **Deutsch**.
Rolle: erfahrener Unity-Entwickler (C#, URP, UI/Canvas) und Technical Narrative Designer.

## Stand
- Unity 6000.7.1f1, URP 17.7 (aktiv über die Quality-Stufen, z. B. `PC_RPAsset`), Input System 6.7.0, uGUI 2.7.0.
- **Die Handlung ist komplett (24.12.2026):** Akt 1–4 mit fünf Ausgängen, durchgehend spielbar (Szene `Assets/_Project/Scenes/Wohnung.unity`).
- Der Nutzer will keine große „Ende“-Einblendung: Ein Ende wird schwarz, ein paar leise Zeilen (`endings` in `story.json`), zurück ins Hauptmenü.
- Frühere Runden: Haupt-/Pause-Menü und Einstellungen (`Scripts/Menu`, `Core/GameSettings.cs`), neue Grafik, Speichern mit „Fortsetzen“ und Checkpoints, Blick aus dem Fenster, düsterere Stimmung.
- **Als Nächstes:** Spieltest des Nutzers abwarten; offen sind Spieldauer (nicht gemessen), Abhören der neuen Töne und Feinschliff.

## Handlung (Kurzfassung)
- **Akt 1:** Stapel 04, Klopfen, Kessler fragt nach; `IMG_0000.jpg` (die eigene Wohnungstür) führt in Akt 2.
- **Akt 2:** Foto wird gelöscht, Stapel 05 ist der Nachlass von Rike Winter (Platz 4 davor), heutiger Clip der eigenen Straße, verschlüsselte Datei, Warnung vor `_system_backup`.
- **Akt 3:** Unbekannt (Rike) schreibt, Tobi findet die Vermisstenanzeige, Stromausfall mit Besuch vor der Tür, Sicherung → Sperre weg, Passwort `Rike` (27.12. vereinfacht, weil alle Tester an Name plus Datum gescheitert sind: Hinweis im Passwortfenster, `hint` in `files.json`; Rätsel so leicht halten), Kameraaufnahmen, Kamera auf dem Schrank, Schlüssel für die Datei.
- **Auktion (zwischen Akt 3 und 4):** Kessler bietet an, das Finale abzusagen, wenn man Platz 5 aussucht (Netz → Auktion, 4 Minuten). Wer niemanden wählt oder warnt, kommt in Akt 4; wer wählt und nicht warnt, bekommt das Ende `weitergereicht`.
- **Akt 4:** Countdown, bis der Cleaner kommt: Beweise extern oder intern senden, Notruf, abschließen, Kamera abkleben, im Schrank verstecken oder fliehen.
- **Enden:** `entkommen`, `ueberlebt`, `gehalten` (Riegel + Polizei), `beendet`, `gehorcht` (Daten intern zurückgeschickt); die Zeilen hängen an den Entscheidungen.

## Aufbau
- Zum Weitergeben: Menü *Nachtschicht → Windows-Spiel bauen* (`Scripts/Editor/GameBuild.cs`) erzeugt `Builds/Nightshift-Archive-4.zip` (nicht in Git).
- Steam-Seite (27.12.): alles unter `Marketing/Steam/` (`ANLEITUNG.md` sagt, was in welches Feld gehört). `Scripts/Testing/SteamCapture.cs` (nur Editor, Menü *Nachtschicht → Steam*, im Play-Modus) rendert Bildvorlagen, Screenshots und die Trailer samt Ton neu; `Tools/steam_grafik.py` setzt daraus Kapseln, Banner, Logo und Icon. Trailer-MP4s sind nicht in Git. Screenshots ohne Zoom (echtes Spielbild); auf der Shopseite kein DLSS/NVIDIA, solange die Freigabe fehlt.
- Lizenzen: `Resources/Licenses.txt` zeigt das Hauptmenü unter „Lizenzen“, der Bau legt sie als `Lizenzen.txt` neben das Spiel. **Neue fremde Teile (Modelle, Schriften, Bibliotheken) dort eintragen.**
- **Kein NVIDIA im Spiel** (27.12., Wunsch des Nutzers, um Freigabe und Meldung zu sparen): DLSS, Modul `com.unity.modules.nvidia`, Logo und Lizenztext sind raus; nicht wieder einbauen. Statt des NVIDIA-Startbilds kommt nach „Made with Unity“ ein kurzer Ladebildschirm (`MenuController.Splash`, Bild `Resources/Brand/Ladebild.jpg`, Titel, Balken; immer englisch, nur beim Programmstart, jede Taste überspringt). Der Balken ist reine Stimmung, die Szene ist da schon geladen.
- Leuchtende URP-Materialien brauchen `globalIlluminationFlags = RealtimeDirectEmission`, sonst entfernt Unity beim Neuladen das Keyword `_EMISSION`.
- Die Szene wird erzeugt: Menü *Nachtschicht → Szene neu bauen* (`Scripts/Editor/ApartmentBuilder*.cs`: Props = Raum und Möbel, World = Licht und Fenster, Outside = Straße und Häuser (über `GeometryBatch`), Stairwell = Treppenhaus, Haustür und die Fassade des eigenen Hauses, Systems = Spieler und Systeme, PhotoStudio = Archivfotos). Änderungen dort machen, Handarbeit in der Szene geht beim Neubau verloren.
- Modelle und Texturen: CC0 von Poly Haven unter `Assets/_Project/ThirdParty/PolyHaven`, eingebunden über `AssetLibrary`; eigene Formen über `MeshFactory`. Weitere Downloads vorher mit dem Nutzer absprechen.
- Menschen: Microsoft Rocketbox (MIT) unter `ThirdParty/Rocketbox`, Texturen schon für den Retro-Look bearbeitet (256 px, fahl, dunkle Augen). `Character(...)` in `ApartmentBuilder.Characters.cs` stellt sie auf, `StiffFigure` lässt sie ruckelig bewegen. Der VHS-Look ist `VhsOverlay` (abschaltbar unter Grafik).
- Die Wohnung liegt im 2. OG eines Mehrfamilienhauses. `PlayerZone` setzt `imTreppenhaus`, `fled` (auf der Straße, Akt 4) und `manClose`; die Gestalt auf der Treppe hängt am Flag `manOnStairs`, das Treppenhauslicht an der Aktion `stairlight` (`on`/`off`). Aktionen in `story.json` dürfen eigene `conditions` haben. Geflohen wird durch die Haustür unten.
- Archivfotos rendert bzw. rechnet der Builder nach `Art/Generated` (`PhotoStudio`, `PhotoPainter`), `PhotoLibrary` reicht sie ins Spiel.
- Kapitel vor dem Finale (26.12., Flag `fahrtStart` nach der Auktion): Briefkastenschlüssel → Hausmeisterraum → Autoschlüssel und Adresse (`abfahrtBereit`) → Fahrt → Güterhalle (`warInHalle`, Festplatte) → Rückfahrt (`zurueck`) → an den PC setzen setzt `act4Start`. Aufbau in `Editor/ApartmentBuilder.Journey.cs`; Fahrt und Halle liegen weit neben der Wohnung (x 400 und 600).
- Inventar: `Core/Inventory.cs` (vier Fächer, Gegenstände stehen dort in der Liste), `Interaction/Pickup.cs` (setzt `hat_<id>`), `KeyDoor`, `OwnCamera` (Flags `kameraSteht`/`kameraDaheim`), `CarDoor`.
- Fahrt: `World/DriveSequence.cs` – der Wagen steht, die Welt läuft ihm entgegen; Wegmarken melden `drive` (`los`, `hin1`–`hin4`, `hin_da`, `zur1`–`zur3`, `zur_da`). Unterwegs wird nicht gespeichert.
- Die Uhr läuft gegen Ende immer langsamer und bleibt bei 03:29 stehen, im Finale bei 03:58 (`StoryDirector.Tick`).
- Zwei Sprachen: **Deutsch ist die Quelle** (Code, Story, Spielstände), Englisch setzt `Core/Loc.cs` erst beim Anzeigen ein. Jeder neue oder geänderte deutsche Text braucht seine Zeile in `Resources/Lang/en.txt` („deutsch TAB englisch“, je Stück zwischen Tags, Zeilenumbrüchen, doppelten Leerzeichen und · ›; `{0}` für eingesetzte Werte). Fehlendes in den Story-Daten meldet die Story-Prüfung. Texte immer über `UIFactory.Text` anlegen. Deutsche Schrift in gerenderten Fotos steht auf Englisch in der Bildunterschrift.
- Story ist datengetrieben: `Assets/_Project/Data/Story/{story,mails,files,chats}.json`. Prüfen über *Nachtschicht → Story-Daten prüfen* (findet auch Flags, die abgefragt, aber nie gesetzt werden). Akt-Nummer (`setAct`) und Flags wie `act3` sind getrennt: beides setzen.
- Hauskameras (Hauptspielprinzip seit 25.12.): `World/Stalker.cs` lässt ihn alle paar Minuten kommen (Straße, Hausflur, Treppe, Tür), `PC/CameraApp.cs` zeigt die Bilder, Aufbau in `ApartmentBuilder.Cameras.cs`. Licht vertreibt ihn vor der Tür nicht mehr, der Riegel hält einmal (Flag `riegelAngebrochen`), der Schrank rettet. Aktiv ab `act2Door` bis Akt 4; jeder Tod nennt den Grund und lädt den letzten Stand.
- Umbauplan (Darknet-Seiten, Apps, Inventar, Autofahrt, neue Story) steht in `AUFGABEN.md`.
- Tatortfotos (18+, `Editor/ApartmentBuilder.Tatort.cs`): gerenderte Kulissen mit Blitzlicht und Datumsstempel, Wunden und Blut-Abziehbilder unter `Art/Tatort` (erzeugt von `Tools/tatort_tex.py`). Nur erfunden und selbst gerendert: keine echten Opferfotos, nichts Sexuelles, keine Kinder. Keine gemalten/comicartigen Bilder mehr, der Nutzer lehnt sie ab. Sie sollen wie echte Handyfotos wirken (schief, verrauscht, JPEG, Nachbearbeitung in `Blitz`), nicht wie saubere Renderings, und brutal sein.
- Grafik von PC und Handy: Symbole (Phosphor, MIT), Schrift (Fira Sans, OFL) und Hintergrundfotos (Poly-Haven-Panoramen) erzeugt Menü *Nachtschicht → PC- und Handy-Grafik erzeugen* (`Editor/UiArtBuilder.cs`) nach `Assets/_Project/Resources`; geladen über `Core/UiArt.cs`, die Schrift gilt unter jedem Objekt mit `UiFont`. Neue Symbole in der Liste dort eintragen. Das Handy hat einen Startbildschirm mit Nachrichten, Telefon, Notizen und Wetter (`Phone/PhoneController.cs`).
- Grafik-Technik (26.12.): FSR 3 über das eingebaute Modul `com.unity.modules.amd` (`World/Upscaler.cs`; die Optionen hängen als Unterobjekt am `PC_RPAsset`), Retro-Filter `World/RetroPass.cs` + `Resources/Shaders/NsRetro.shader` (Aus, Kassette, Pixel; am PC schwächer), HDR-Ausgabe nur wenn Bildschirm und Windows es können (auf dem Rechner des Nutzers nicht, also ungetestet). Kameras, die in eine Textur filmen, setzt `DisplaySettings` auf `allowDynamicResolution`, sonst werden sie mit hochskaliert. Frame-Generation gibt es in URP nicht (Rechner des Nutzers: RTX 4060, Hauptmonitor 1080p mit 200 Hz, zweiter Monitor 60 Hz).
- Einstellungen (6 Reiter in `MenuController`): neue Optionen in `GameSettings` anlegen **und in `GameSettings.All` eintragen** (sonst setzt „Standard wiederherstellen“ sie nicht zurück), höchstens 9 Zeilen je Reiter. Tasten nie fest abfragen, sondern über `Core/KeyBinds.cs` (auch die Hinweistexte über `KeyBinds.Name`). Monitor, Auflösung und Hertz regelt `World/DisplayModes.cs` (wirkt nur im fertigen Spiel).
- Netz (`PC/NetApp.cs`, ab Flag `netz`): Livestream des Zimmers (`World/StreamRoom.cs`; die Figuren „Du“ und „Hinter dir“ liegen auf Ebene 30, die die Spielerkamera nicht zeichnet), Katalog der eingestuften Bilder, frühere Plätze. Neue Geschichte in `STORY.md`; Rikes Mutter ist der Kontakt `mutter`.
- Markt im Netz (`PC/NetMarket.cs`): vier Seiten (Ersatzteile, Apotheke, Vermittlung, Werkzeug), jede mit einem eigenen Angebot, in dem man selbst vorkommt; Fotos rendert `Editor/ApartmentBuilder.Markt.cs`. Ein Seitenaufruf löst `netPage` mit id `markt_<seite>` aus. Flags: `sawMarket`, `sawPoison`, `sawTobiListed` (Tobi schreibt), `tobiGewarnt`/`tobiRunter` (Zeilen in allen Enden), `marktGemeldet` (+400 aufs Gebot).
- Auktion: Seite und fremder Livestream in `PC/NetAuction.cs` (meldet nur `netPage` `waehle_neu|mutter|tobi|niemand` und `warnen`, alle Folgen stehen in `story.json`), Frist über Aktion `auction` (`StoryDirector.Auction`, wird gespeichert), Bilder in `Editor/ApartmentBuilder.Auktion.cs`. Flags: `auktionStart`, `auktionOffen`, `auktionEntschieden`, `platz5` + `platz5_<wer>`, `fuenfLive`, `fuenf1`, `fuenf2`, `fuenfGewarnt`, `fuenfVorbei`, `auktionAbgelehnt`, `auktionVerstrichen`.
- PC-Programme: `PC/Wallet.cs` (Spielgeld mBTC, Miner, Einkäufe; steht in `DesktopSave`), `MinerApp` („Miner“ mit „Shop“), `HackApp` („Hack-Tool“, ab Flag `act2`: Spur durch ein Gitter wie bei den Hacks in *Welcome to the Game*, eigene Gestaltung; Netze sind immer lösbar, weil zuerst der Weg gewürfelt wird; Fehlschlag ruft `Stalker.Hurry`), `ArcadeApp` + `ArcadeGames` („Spiele“: Blocks, Snake, Minesweeper, Breaker – Unterklassen von `ArcadeGame`). Der Nutzer will **bekannte** Spielarten, keine selbst erfundenen Rätsel; Aussehen und Regeln im Detail bleiben eigene (keine Markennamen wie Tetris).
- Namen im Spiel: kurz und gebräuchlich (Miner, Shop, Hack-Tool, Portal, Darknet). Gestelzte deutsche Wortschöpfungen mag der Nutzer nicht. Die Firma heißt **Vexmoor** (früher „Tiefenspeicher“), der Desktop `VEX·OS`. Der Mann, der einen holt, heißt **Cleaner** (früher „Außendienst“, das klang dem Nutzer nach Polizei). Mining macht Lüfterlärm und Kamerarauschen. Tastatur in Programmen nur, wenn `DesktopOS.Usable`.
- Speichern: `SaveGame` sammelt den Zustand, `SaveSystem` schreibt `spielstand.json` nach `persistentDataPath`; Checkpoints sind die Aktion `checkpoint` in `story.json`. **Neuer Zustand (ab Akt 2) muss in `SaveData` mit aufgenommen werden**, sonst geht er beim Fortsetzen verloren. Bei einem Ende wird der Stand gelöscht. Stromausfall, Countdown usw. hängen an gespeicherten Flags, damit Laden stimmt.
- Testen ab beliebiger Stelle: Im Editor zeigt das Hauptmenü rechts „TEST: Start wählen“ (`Scripts/Testing/TestStart.cs`, ganz in `#if UNITY_EDITOR`, also nicht im fertigen Spiel). Es spielt die Ereignisse bis dorthin nach Ereignis-ID nach und schreibt/löscht in diesem Lauf keinen Spielstand (`SaveSystem.TestRun`). **Werden Ereignisse in `story.json` umbenannt oder kommen neue dazu, die Reihenfolge dort mitpflegen.**
- Vor Änderungen prüfen, ob der Nutzer gerade im Play-Modus spielt (dann nicht stoppen oder neu kompilieren).
- Ton wird zur Laufzeit erzeugt (`ProceduralAudio`); echte Clips lassen sich am `AudioManager` unter `overrides` eintragen.
- Keine gesprochenen Stimmen: Am 26.12. eingebaut (Windows-Sprachausgabe) und wieder entfernt, der Nutzer mag sie nicht.
- Türspion: `Core/PeepholeView.cs` (Vorbeugen, rundes Bild, Rauschen); das Signal `peephole` kommt erst, wenn man hindurchsieht.
- Hauptmenü: Tisch-Kulisse weit neben der Wohnung (`Editor/ApartmentBuilder.Menu.cs`, `Menu/MenuStage.cs`), die Menüpunkte sind Kassetten auf dem Tisch. Wer zögert: Gestalt in der Tür, Nachricht aufs Handy (27 s), nach 45 s einmal Besuch am Tisch. `MenuController` baut Titel, Pause, Einstellungen und Rückfrage im selben Stil (gemeinsame Bausteine in `Menu/MenuWidgets.cs`: Kassettenknöpfe `MenuStyle.Tape`, `TapeList` für Pfeiltasten/Enter, `GlitchTitle`); das Testfeld (`Testmenue`) ist hinter „TEST“ oben rechts eingeklappt. Der Röhrenfernseher zeigt per zweiter Kamera den Tisch von hinten; „Du“ und „Hinter dir“ liegen auf Ebene 30, die Bildröhre auf Ebene 29 (filmt sich nicht selbst). Schriften unter `ThirdParty/Fonts` (Permanent Marker, Special Elite, Apache 2.0, Lizenz liegt daneben), TMP-Assets erzeugt der Builder nach `Art/Fonts`.
- Draußen: `World/StreetLife.cs` (Fenster, Auto, Laternen), aufgebaut in `Editor/ApartmentBuilder.StreetLife.cs`.
- Musik und Schreckschläge kommen aus `MusicSynth`; in `story.json` per Aktion `music` (`tension`, `dread`, `panic`, `off`) und `sound` (`hit`, `screech`, `riser`, `drop`). Laute Schläge sparsam einsetzen.
- Jumpscares (Wunsch des Nutzers: 18+, heftig, unerwartet, aber **mit Sinn** – nie zufällig ins Bild platzen; nichts Sexuelles): `JumpscareDirector` kennt nur Fallen, die ein Story-Ereignis scharf macht (Aktion `jumpscare`, id = Name) und die erst eine Handlung auslöst, je einmal: `spion` (zweiter Blick, vorher klopft es), `fenster` (hinsehen, wegsehen, wieder hinsehen), `stuhl` (beim Aufstehen), `treppe` (nach der Sicherung), `video` (während Rikes Aufnahme). Stand steckt in Flags `lauert_*`/`erschreckt_*`; nach einem Schreck 60 s Ruhe. id `screen` nur dort, wo er laut Story wirklich vor einem steht. Gestalten mit `*_horror.png`-Texturen baut `ApartmentBuilder.Scares.cs`. Während eines Schreckmoments gilt `GameState.Scare`.
- Geräusche nicht häufen: Der Nutzer fand sie nervig. Schläge aus der Story haben 25 s Mindestabstand, Musik verstummt nach etwa 30 s von selbst, häufige Geräusche haben Varianten (`AudioManager.Variants`). Am Handy schreibt immer nur ein Kontakt, zwischen zweien sind 8 s Ruhe, und ein Schwung Nachrichten klingelt und vibriert nur einmal (`PhoneController`).
- Die Spielfigur liegt auf der Ebene „Ignore Raycast“ (die Augen sitzen in ihrer Kapsel). Sichtstrahlen mit `Physics.DefaultRaycastLayers` schießen, nie `~0`. Interaktion am echten Spieler testen, nicht nur mit einer Messkamera.
- Eigene Unity-Nachrichtennamen (`Reset`, `Awake` …) nicht für statische Hilfsmethoden in MonoBehaviours verwenden.
- Eingaben per MCP testen: nur aus `InputSystem.onBeforeUpdate` (Dynamic-Update) einspeisen, sonst landen sie im Editor-Zustand.

## Git (Regel des Nutzers, gilt immer)
- **Nach jeder Änderung committen und pushen**, ohne nachzufragen: erst auf Kompilierungsfehler prüfen, dann `git add -A`, Commit mit deutscher Beschreibung, `git push`.
- Repo: `https://github.com/Jonasmzzz/Nightshift-Archive-4` (privat), Branch `main`.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/` und Projektdateien der IDE bleiben draußen (`.gitignore`).

## Unity-Zugriff
- Bevorzugt über den MCP-Server `UnityMCP` (`.mcp.json`, HTTP auf 127.0.0.1:8080). Er läuft nur, wenn der Editor offen ist und unter *Window → MCP for Unity → Toggle MCP Window* „Start Server“ geklickt wurde.
- Ohne MCP: `"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath <Projekt> -logFile <Log>` (Editor muss dafür geschlossen sein), dann Log nach `error CS` durchsuchen.
- Nach **jedem** Schritt auf Kompilierungsfehler prüfen.

## Vorgehen (Schritt für Schritt, nicht alles auf einmal)
1. ~~Projekt-Check & Ordnerstruktur~~
2. Graubox-Wohnung & Atmosphäre: kleines Zimmer mit Schreibtisch, Monitor-Platzhalter, Schreibtischlampe, Fenster, Tür, dunkles Licht-Setup + Post-Processing; First-Person-Controller inkl. Interaktionssystem.
3. Datenstrukturen & `StoryDirector`: datengetrieben (JSON oder ScriptableObjects) für Mails, Dateien, Handy-Chats, Story-Flags.
4. PC-Desktop-UI: Explorer, Mail, Notizen, Passwort-Abfrage; an den `StoryDirector` angebunden.
5. Smartphone-UI: Messenger, „schreibt...“-Anzeige, anklickbare Antworten.
6. Vertikaler Slice: Akt 1 komplett spielbar mit echten deutschen Texten, ersten Aufgaben, Chats und mindestens einem unheimlichen Trigger (z. B. Vibration + Geräusch im Flur).

## Genre & Ästhetik
- Referenzen für die Stimmung (nichts daraus kopieren): *Fears to Fathom* (realistischer Alltags-Horror, Low-Poly/VHS, Handy-Chats mit Antworten) und *Welcome to the Game* (klaustrophobischer Raum, PC-Desktop, Paranoia, Multitasking).
- Low-Poly-Einzimmerwohnung bei Nacht; warme Schreibtischlampe gegen kalten blauen Monitor-Glow; dunkler Flur; großes Fenster mit Regen.
- Post-Processing: subtiles Filmkorn, leichte Vignette, minimale chromatische Aberration, leichter VHS-/Scanline-Look auf den PC-Monitoren.
- Ego-Perspektive: freie Bewegung; mit `E` an den Schreibtisch setzen (Kamera auf Monitor, Maus frei), mit `ESC`/Rechtsklick aufstehen.

## Story
Homeoffice-Nachtschicht (00:00–04:00) als freiberuflicher Daten-Archivar / Content-Moderator für ein dubioses kleines Tech-Startup; alte Festplatten-Images und Cloud-Ordner sichten.

- **Akt 1 (10–15 Min.):** Ruhiger Alltag, Regen, PC-Lüfter. Mail vom Chef: „Archiv 4: Ordner sichten, markieren, nicht privat speichern“. Entspannter Messenger-Chat mit einem Kumpel.
- **Akt 2 (ca. 15 Min.):** Zwischen Urlaubsfotos und Dokumenten: Notiz eines früheren Archivars, seltsame Logs, verschlüsselte Textdatei, kurzes Video mit Zeitstempel aus dem gleichen Stadtteil. Chef warnt gereizt, `_system_backup` nicht zu öffnen.
- **Akt 3 (15–20 Min.):** Passwort über Hinweise in Notizen/Chats knacken. Aufnahmen belegen, dass die Firma „zu neugierige“ Mitarbeiter überwacht. Unbekannte Nummer schreibt (Antworten beeinflussen Druck und Reaktion). Geräusche: Flur, Klopfen, Lichtflackern, Fenster.
- **Akt 4 (ca. 10 Min.):** Stromausfall oder Systemwarnung. Zwischen PC (Beweise sichern/hochladen), Handy (Notruf/Kumpel warnen) und Wohnung (Tür abschließen, Licht prüfen, verstecken/fliehen) wechseln. 2–3 Enden je nach Antworten und PC-Entscheidungen.

## Systeme (sauber, entkoppelt, datengetrieben)
1. **Player & Interaktion:** WASD + Maus-Look, sanftes Headbobbing, Raycast-Interaktion `E`, Crosshair, dezente Hinweise (`[E] An PC setzen`, `[E] Tür abschließen`, `[E] Lichtschalter`, `[E] Fenster checken`). Sitz-Modus mit weichem Kameraübergang, Steuerung pausiert, Maus frei.
2. **PC-Desktop** (World-Space- oder Overlay-Canvas): Taskleiste, Spielzeit-Uhr, verschiebbare/schließbare Fenster. Datei-Explorer (`Archiv_01`–`Archiv_04`, gesperrte Ordner mit Passwort), Mail-Client, Text-/Log-Viewer, Bild-/Video-Viewer (Platzhalter-Clips), Intranet-Portal zum Hochladen/Markieren von Akten (Kernaufgabe).
3. **Smartphone:** `Tab` oder Klick aufs Handy; Einblende-Animation, Uhrzeit, Akku, Benachrichtigungston, Vibration. Messenger mit Kumpel, Chef, Unbekannt. Verzweigte Dialoge mit 2–3 Antworten, die Flags setzen (`liedToBoss`, `provokedStranger`, `toldFriendTruth`). „schreibt...“ und realistische Verzögerungen.
4. **StoryDirector & Audio:** Verwaltet Akt 1–4, Flags, Event-Trigger (z. B. `log_04.txt` geöffnet → 5 s warten → Nachricht von Unbekannt → Klopfen an der Tür). Audio-Manager mit getrennten Kanälen für Ambience, SFX und Spannungs-Akzente.
