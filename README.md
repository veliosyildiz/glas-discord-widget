# Glas Discord Widget

Rainmeter-Widget für Windows 11: zeigt deinen Discord-Sprachchannel und wer gerade spricht, im lila Glas-Look.

![Widget mit erfundenen Leuten](bilder/widget.png)

- Channel, Server und Anzahl der Leute
- Profilbild und Name, grüner Ring bei allen, die sprechen
- Symbole für „stumm“ und „hört nichts“
- bis 8 Leute als Liste, darüber als Kacheln (bis 16)
- auch als große Fassung (`DiscordGross.ini`, 960 × 952), zum Beispiel für einen zweiten Monitor beim Spielen
- läuft über Ereignisse statt ständigem Nachfragen, braucht kaum Leistung

## Einrichten

Du brauchst [Rainmeter](https://www.rainmeter.net/) und die Discord-App für Windows.

1. Auf [discord.com/developers/applications](https://discord.com/developers/applications) eine neue App anlegen. Der Name ist egal.
2. Unter **OAuth2** den Schalter **Public Client** einschalten, bei **Redirects** `http://localhost` eintragen und speichern.
3. Unter **General Information** die **Application ID** kopieren. Das Client Secret wird nicht gebraucht.
4. In PowerShell in diesem Ordner:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\installieren.ps1 -ApplicationId DEINE_ID
   ```

5. In Rainmeter alles aktualisieren, `Glas > Discord > Discord.ini` laden, im Widget auf **Verbinden** klicken und das Fenster in Discord bestätigen.

## So funktioniert es

`DiscordWidget.exe` spricht über Discords [lokale Schnittstelle](https://docs.discord.com/developers/topics/rpc) mit dem laufenden Discord und liest nur mit. Es schreibt den Stand nach `discord.txt` und stößt das Widget an.

- **Eigene App nötig:** Discord gibt diese Schnittstelle nur für geprüfte Apps und deren Tester frei. Mit einer App im eigenen Account klappt es.
- **Kein Secret:** Die Anmeldung läuft über PKCE. Der Zugang liegt mit deinem Windows-Konto verschlüsselt in `@Resources\dc\zugang.bin` und erneuert sich selbst.
- **Netz:** Verbindungen gehen nur zu Discord, für die Anmeldung und die Profilbilder.
- **Fehler** stehen in `@Resources\discord-log.txt`.

## Ordner

| Ordner | Inhalt |
| - | - |
| `src` | der Helfer in C# |
| `skin` | Widget für Rainmeter |
| `karte` | Vorlage der Glas-Karte, falls du dein eigenes Hintergrundbild nehmen willst |
| `test` | nachgemachtes Discord mit erfundenen Leuten |

## Testen ohne Discord

```powershell
node test\falsches-discord.js 6 glas-probe- 8791 test.log
```

Startet eine Leitung `glas-probe-0` mit 6 erfundenen Leuten. Dazu den Helfer mit `DiscordWidget.exe test glas-probe- http://127.0.0.1:8791 Glas\Discord <Ordner>` starten. Im Ordner muss eine `discord-id.txt` mit einer beliebigen Zahl liegen. `http://127.0.0.1:8792/rede?i=0` lässt die erste Person sprechen, `still?i=0` beendet es.

Discord und das Discord-Logo gehören Discord Inc. Dieses Projekt ist kein offizielles Produkt von Discord.
