# Briefing M2.22 · passo 1 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.22/gameplay-ia-1` · codice in `2d87cc1`, poi banco e documenti |
| Base | `task/m2.22-la-serva-si-nota` a `7622bbf` |
| Passo dell'ordine | La serva si deve notare (passo unico) |
| Build e test | 0 avvisi · 921 test verdi |
| Verifica | QUICK: GREEN — 921 test, 96 controlli; altri scenari della casa, dei suoni e della trappola: 70 controlli |

## Che cosa ho fatto

La serva è una donna su un fianco, con cuffia bianca, spalla, anca, ginocchia piegate e un braccio che pende. Il focolare la illumina, la coperta si muove e il respiro si sente; se la disturbi il respiro si ferma. Entrando in casa una scritta lo dice, una volta per partita.

| File | Modifica |
|---|---|
| `shared/actors/bodies/maid_visual.tscn` | Tre figure nuove; i nomi del contratto restano |
| `shared/actors/components/SleeperBody.cs` | Respiro di 4 s, fermo da agitata; eventi `Breathed`, `TurnedOver`, `Lit` |
| `levels/prologue/MaidSounds.cs` | I suoi suoni; volume da distanza e muri, senza emettere rumori |
| `levels/prologue/PrologueLevel.cs`, scena | Scritta, grido nella trappola, nodo `MaidSounds` |
| `levels/prologue/prologue_visual.tscn` | Luce `HearthGlow` solo visiva; brace più piccola e rossa, che prima era la cosa più chiara della stanza |
| `shared/audio/` | Generatore `Breath`, quattro voci, `SoundBoard.Cue` e `Hush` |
| `dev/MaidNoticeScenarios.cs`, `dev/SleeperBench.cs`, `dev/ScenarioContext.cs` | Tre scenari; correzione del banco (sotto) |

## Numeri introdotti o cambiati

Nessun numero di gioco.

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `SleeperBody` | `BreathSeconds`, `BreathDepth` | 4 s, 0,24 | Ordine; misura sui fotogrammi |
| `prologue_visual.tscn` | `HearthGlow` energia, raggio | 6, 4,5 m, solo livello di rendering 2 | Fotogrammi interi |
| `MaidSounds` | `NearMetres` | 4 m | Porta −9,9 dB, primo gradino −7,2 dB |

## Test e scenari

`maid_breathes`, `maid_told_once`, `maid_is_seen`. Con `--negative` falliscono tutti e tre. `SoundSynthTests` conosce le quattro chiavi nuove.

## Righe proposte per il Changelog

### Aggiunto
- La serva si sente respirare e si vede: figura sul fianco, luce del focolare, suoni di sonno, risveglio, candela e grido, scritta entrando in casa (CR-003, M2.22).

### Corretto
- `sleeper_playability` perdeva la prima partita se girava subito dopo uno scenario che esce dall'abbaino.

## Dubbi, scelte lasciate aperte, rischi

- **M2.16 cambia gli stessi file.** Anche là c'è `SoundBoard.Cue(string)`: tenere la mia, che ha un volume facoltativo. Il generatore `Breath` vale 20 apposta, 8 e 9 restano a M2.16.
- **I suoni non li ha ascoltati nessuno**: qui il driver audio è fittizio. Timbro e volume sono da giudicare al PC.
- La scritta è legata alla sessione: chiudendo il gioco e riprendendo da `house` si rivede.
