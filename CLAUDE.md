# Nightshift: Archive 4

Spieltitel auf Englisch (seit 24.12.2026, früher „Nachtschicht: Archiv 4“). Spieltexte bleiben deutsch; Namespace `Nachtschicht`, Editor-Menü und Projektordner behalten den alten Namen.

First-Person-Alltags-/Psycho-Horror in Unity (Ziel-Spielzeit 45–60 Min., modular erweiterbar).
Sprache mit dem Nutzer und im Spiel: **Deutsch**.
Rolle: erfahrener Unity-Entwickler (C#, URP, UI/Canvas) und Technical Narrative Designer.

## Stand
- Unity 6000.7.1f1, URP 17.7 (aktiv über die Quality-Stufen, z. B. `PC_RPAsset`), Input System 6.7.0, uGUI 2.7.0.
- **Schritte 1–6 erledigt:** Akt 1 ist spielbar (Szene `Assets/_Project/Scenes/Wohnung.unity`).
- **Nach dem ersten Spieltest (24.12.2026):** Haupt-/Pause-Menü und Einstellungen (`Scripts/Menu`, `Core/GameSettings.cs`), neue Grafik für Wohnung, PC und Handy. Akt 1 endet ohne Endtafel: Aktion `blackout` (Strom weg, schwarz, zurück ins Hauptmenü); der Nutzer will keine große „Ende“-Einblendung.
- **Zweite Runde (24.12.2026):** Speichern mit „Fortsetzen“ und automatischen Checkpoints, Blick aus dem Fenster neu (Straße, Wohnhaus gegenüber), Stuhl richtig herum.
- **Als Nächstes:** Rückmeldung zur neuen Fassung einarbeiten, danach Akt 2.

## Aufbau
- Die Szene wird erzeugt: Menü *Nachtschicht → Szene neu bauen* (`Scripts/Editor/ApartmentBuilder*.cs`: Props = Raum und Möbel, World = Licht und Fenster, Outside = Straße und Häuser (über `GeometryBatch`), Systems = Spieler und Systeme, PhotoStudio = Archivfotos). Änderungen dort machen, Handarbeit in der Szene geht beim Neubau verloren.
- Modelle und Texturen: CC0 von Poly Haven unter `Assets/_Project/ThirdParty/PolyHaven`, eingebunden über `AssetLibrary`; eigene Formen über `MeshFactory`. Weitere Downloads vorher mit dem Nutzer absprechen.
- Archivfotos rendert bzw. rechnet der Builder nach `Art/Generated` (`PhotoStudio`, `PhotoPainter`), `PhotoLibrary` reicht sie ins Spiel.
- Story ist datengetrieben: `Assets/_Project/Data/Story/{story,mails,files,chats}.json`. Prüfen über *Nachtschicht → Story-Daten prüfen*.
- Speichern: `SaveGame` sammelt den Zustand, `SaveSystem` schreibt `spielstand.json` nach `persistentDataPath`; Checkpoints sind die Aktion `checkpoint` in `story.json`. **Neuer Zustand (ab Akt 2) muss in `SaveData` mit aufgenommen werden**, sonst geht er beim Fortsetzen verloren. Beim Aktende wird der Stand gelöscht, solange es keinen Akt 2 gibt.
- Vor Änderungen prüfen, ob der Nutzer gerade im Play-Modus spielt (dann nicht stoppen oder neu kompilieren).
- Ton wird zur Laufzeit erzeugt (`ProceduralAudio`); echte Clips lassen sich am `AudioManager` unter `overrides` eintragen.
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
