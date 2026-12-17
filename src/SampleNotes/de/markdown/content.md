# Markdown-Syntax

Diese Notiz listet die Markdown-Syntax auf, die im Text unterstützt wird. Bei gesperrter Bearbeitung lassen sich Kontrollkästchen sowie die Anzeigegrößen von Text, Titel und Bildern weiterhin ändern.

## Hilfe bei der Markdown-Eingabe

Beim Bearbeiten erscheint über markiertem Text eine kleine Symbolleiste: Ausschneiden, Kopieren, Fett, Kursiv, Durchgestrichen, Hervorheben, Code im Text, Aufzählung/nummerierte Liste, Checkliste, Link und Tₓ zum Entfernen der Formatierung (Textauszeichnungen, Links sowie Überschrift-, Listen- und Zitatzeichen der Zeile). Mit Rechtsklick auf **Markdown-Formatierung** gibt es dasselbe plus Überschriften 1–3 und Zitate. Zeilenformatierungen gelten für ganze betroffene Zeilen. Ohne Markierung setzt eine Textauszeichnung den Cursor zwischen die Zeichen. Wird dasselbe unterstützte Format erneut angewendet, wird es entfernt. Mit `Strg+Z` lässt sich rückgängig machen.

Den Cursor in einen vorhandenen Link setzen und **Link bearbeiten...** wählen, um Anzeigetext und URL getrennt zu bearbeiten. Die URL wird umbrochen, und die Größe des Dialogs lässt sich ändern. Auch über **Markdown-Formatierung > Link einfügen/bearbeiten...** lassen sich neue Links erstellen.

Die Hilfe prüft oder repariert nicht jede mögliche Markdown-Kombination. Schlägt die Darstellung fehl, wird der Quelltext angezeigt. Tiefe Verschachtelung (16 Ebenen), langer Text innerhalb einer Zeile (über 8.192 Zeichen) und große Dokumente (über 131.072 Zeichen oder 2.000 Zeilenumbrüche) schränken die Auswertung ein und zeigen den Quelltext an, ohne den Inhalt zu löschen.

## Syntax im Text

| Art | Syntax | Darstellung |
| --- | --- | --- |
| Fett | `**Wichtig**` oder `__Wichtig__` | **Wichtig** |
| Kursiv | `*Hinweis*` oder `_Hinweis_` | *Hinweis* |
| Durchgestrichen | `~~Entfernt~~` | ~~Entfernt~~ |
| Code im Text | `` `Strg+C` `` | `Strg+C` |
| Markdown-Link | `[OpenAI](https://openai.com/)` | [OpenAI](https://openai.com/) |
| Referenz-Link | `[OpenAI][openai]` plus eine eigene Zeile `[openai]: URL` | [OpenAI][openai] |
| Automatischer URL-Link | `https://www.google.com` | https://www.google.com |
| Automatischer Windows-Pfad-Link | `C:\Users` | C:\Users |
| Maskierung | `\*als Text anzeigen\*` | \*als Text anzeigen\* |

## Blocksyntax

| Art | Syntax | Darstellung |
| --- | --- | --- |
| Überschriften 1 bis 6 | `# Überschrift 1` bis `###### Überschrift 6` | Siehe „Überschriften“ unten |
| Aufzählung | `- Punkt`, `* Punkt`, `+ Punkt` | Siehe „Aufzählung“ unten |
| Nummerierte Liste | `1. Punkt` | Siehe „Nummerierte Liste“ unten |
| Checkliste | `- [ ] Offen`, `- [x] Erledigt` | Siehe „Checkliste“ unten |
| Zitat | `> Zitattext` | Siehe „Zitat“ unten |
| Trennlinie | `---`, `***`, `___` | Siehe „Trennlinie“ unten |
| Codeblock | Zeilen mit drei Backticks umschließen | Siehe „Codeblock“ unten |
| Tabelle | `\| Spalte 1 \| Spalte 2 \|` plus `\| --- \| --- \|` | Siehe „Tabelle“ unten |
| Tabelle linksbündig | `\| :--- \|` | Siehe „Tabelle“ unten |
| Tabelle zentriert | `\| :---: \|` | Siehe „Tabelle“ unten |
| Tabelle rechtsbündig | `\| ---: \|` | Siehe „Tabelle“ unten |

## Beispiele für Blöcke

### Überschriften

# Überschrift 1
## Überschrift 2
### Überschrift 3

### Aufzählung

- Punkt A
* Punkt B
+ Punkt C

### Nummerierte Liste

1. Erstens
2. Zweitens

### Checkliste

- [x] Erledigter Punkt
- [ ] In der Ansicht oder bei gesperrter Bearbeitung anklicken zum Umschalten

### Zitat

> Das ist ein Beispiel für ein Zitat.

### Trennlinie

---

### Tabelle

| Links | Mitte | Rechts |
| :--- | :---: | ---: |
| A | B | C |

### Codeblock

```csharp
var note = "Markdown ready";
Console.WriteLine(note);
```

## Bilder

| Art | Syntax |
| --- | --- |
| Bild | `![Beschreibung](assets/image.png)` |
| Breite | `![Beschreibung](assets/image.png){width=320}` |

Nur lokale Bilder werden im Text dargestellt: Dateien im Ordner `assets` dieser Notiz oder Windows-Pfade. Für Bild-URLs im Internet wird keine Bildvorschau angezeigt. Eingefügte Bilder werden im Ordner `assets` dieser Notiz gespeichert. Auf die Notiz gezogene Bilddateien werden im Originalformat dorthin kopiert.

## Syntax, die durch Aktionen entsteht

| Aktion | Ergebnis |
| --- | --- |
| Bild einfügen | `![Beschreibung](assets/...)` |
| Bilddatei hineinziehen | `![Name](assets/name.png)` |
| `Strg + Mausrad` über einem Bild | Ändert die Bildbreite `{width=...}` |
| `Strg + Mausrad` über dem Text | Ändert die Schriftgröße des Textes |
| `Strg + Mausrad` über der Titelleiste | Ändert die Schriftgröße des Titels |
| Excel-Bereich einfügen | Markdown-Tabelle |
| Als Markdown-Link einfügen | `[Bezeichnung](URL)` |

[openai]: https://openai.com/
