# Briefing M2.12 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.12/kit-di-livello-2` · ultimo commit vedi rapporto |
| Base | `task/m2.12-salvataggio-su-disco` (`fb5793c`) |
| Passo dell'ordine | 2 · Archivio dei salvataggi, puro |
| Build e test | 0 avvisi · 597 test verdi (nel worktree; 21 in `SaveRulesTests`) |
| Verifica di `qualita` | da fare (controllo rapido) |

## Che cosa ho fatto

Archivio puro del salvataggio (D-46): record `SaveGame` senza seme, `SaveRules` con scrittura/lettura tollerante in JSON (`System.Text.Json`, nessun pacchetto), e `Checkpoints.Restore`. Nessun cambio di gameplay. L'evento `Reached` non è stato aggiunto (passo 3).

| File | Modifica |
|---|---|
| `shared/core/save/SaveGame.cs` | nuovo: record di soli valori, `CurrentVersion = 1` |
| `shared/core/save/SaveRules.cs` | nuovo: `Write`, `TryRead`, `IsValid`, `ToSectionStart` |
| `shared/core/Checkpoints.cs` | `Restore(SectionStart)` che riusa `Reach` |
| `tests/ThePaleStitch.Tests/ThePaleStitch.Tests.csproj` | link per nome dei due file puri |
| `tests/ThePaleStitch.Tests/Tests/SaveRulesTests.cs` | nuovo, 21 casi |

API pubblica:
- `SaveGame` (sealed record, init): `Version, GameVersion, SavedAt, ScenePath, SectionId, Order, TradeId, CostumeId, DyeId, VisageId, Alias, DifficultyPath, Progression`.
- `static string SaveRules.Write(SaveGame)` (SavedAt convertito in UTC, JSON indentato).
- `static bool SaveRules.TryRead(string json, Func<SaveGame,bool> isKnown, out SaveGame save)`: false (save null) per testo nullo/vuoto, JSON illeggibile/troncato/di tipo errato, versione diversa, campi obbligatori vuoti (tutti tranne `GameVersion` e `Alias`), `Order` < 0, `Progression` non finita, `isKnown` falso o che lancia. Mai eccezioni. `isKnown` può essere null.
- `static bool SaveRules.IsValid(SaveGame)`; `static SectionStart SaveRules.ToSectionStart(SaveGame)`.
- `static void Checkpoints.Restore(SectionStart)`.

## Numeri introdotti o cambiati

Nessuno (la versione del formato `1` è una costante di formato, non di gameplay).

## Test e scenari

`SaveRulesTests`: andata e ritorno; nessun «seed» nel JSON; versione diversa; file troncato; testo nullo, vuoto, `{}`, `null`, array, non JSON, tipo errato; campi vuoti; ordine negativo; alias vuoto ammesso; id giudicati dal chiamante (anche se lancia); `ToSectionStart`; `Restore` (stesso ordine non arretra, scena diversa sostituisce). Nessuno scenario toccato.

## Righe proposte per il Changelog

### Aggiunto
- Archivio puro dei salvataggi: `SaveGame`, `SaveRules` (JSON tollerante, senza seme) e `Checkpoints.Restore` (CR-006, D-46).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- Il framework di test minimo non gestisce `[InlineData(null)]` (crash del runner): il caso nullo è un `[Fact]` a parte.
- Scelta mia, non scritta nell'ordine: `Alias` e `GameVersion` possono essere vuoti; `Progression` deve solo essere finita (nessun intervallo imposto). Il file `.uid` dei nuovi `.cs` lo genera Godot all'apertura dell'editor.
- `SaveStore.cs` (Godot) dovrà fornire `isKnown` con `CharacterCatalog` e il controllo del percorso di difficoltà.
