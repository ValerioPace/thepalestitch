# Briefing M2.12 · passo 2 · qualita (controllo rapido)

| | |
|---|---|
| Branch | `sub/m2.12/qualita-2` · base `sub/m2.12/kit-di-livello-2` (`4c8753b`) |
| Passo dell'ordine | 2, archivio puro dei salvataggi: controllo rapido (CLAUDE.md §5.1) |
| Build e test | 0 avvisi · 597 test verdi |
| Verifica di `qualita` | QUICK GREEN · 37 controlli di scenario verdi (reference, careless, group, checkpoint) |

## Esito

`tools\verify.ps1 -Quick -Scenarios checkpoint`: codice 0, durata 2m 13s (seconda esecuzione). Partite di riferimento identiche, nessuna riga ERROR/WARNING.

La prima esecuzione nel worktree nuovo è uscita ROSSA (2m 20s): 365 righe ERROR «Failed loading resource» sui font `IMFellEnglish*.ttf` (`.godot/imported/*.fontdata` non ancora generati; i `.ttf` sono tracciati e presenti). Gli scenari erano 37/37 verdi. È la prima importazione del worktree, non il codice del passo. Rilanciato senza modifiche: verde. Da tenere presente per i worktree nuovi: la prima esecuzione del controllo rapido può fallire per l'importazione dei font.

## Revisione del diff (`origin/task/m2.12-salvataggio-su-disco...HEAD`)

| Punto | Esito |
|---|---|
| Dati solo valori (ADR-022) | `SaveGame` è un record di stringhe, interi, float, `DateTime`: nessun tipo Godot |
| Nessun seme | nessun campo seme; test `Written_json_has_no_seed` |
| `TryRead` non lancia | `try/catch (Exception)` su tutta la lettura, testo nullo/vuoto gestito; test `A_throwing_check_is_no_save` |
| `System.Text.Json` | libreria del framework, nessun pacchetto nuovo (il csproj dei test aggiunge solo 2 righe di inclusione dei sorgenti) |
| Copertura test | andata e ritorno, versione diversa, troncato, vuoto/estraneo, nullo, campi vuoti, ordine negativo, id sconosciuti (via `isKnown`), `Restore` (stessa scena non torna indietro, altra scena sostituisce) |
| Osservazione minore | `Write` normalizza `SavedAt` a UTC ma la lettura non lo riconverte a Kind UTC: irrilevante finché il valore è solo informativo |

## File `.uid`

Dopo l'importazione sono comparsi `thepalestitch_project/shared/core/save/SaveGame.cs.uid` e `SaveRules.cs.uid` (non tracciati). NON committati qui: spettano al passo 3.

## Righe proposte per il Changelog

Nessuna.

## Dubbi, scelte lasciate aperte, rischi

Nessuno oltre al flake di prima importazione sopra.
