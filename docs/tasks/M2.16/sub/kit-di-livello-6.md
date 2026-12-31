# Briefing M2.16 · revisione 4, consegna 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.16/kit-di-livello-6` |
| Base | `task/m2.16-il-canale` (`17433d3`) + `sub/m2.16/qualita-4` + milestone con la revisione 4 aggiornata |
| Passo dell'ordine | Revisione 4 (D-66), §7 consegna 1: pianta e sequenza grezza |
| Build e test | 0 avvisi · 956 test verdi |
| Verifica di `qualita` | QUICK: GREEN (3 min), con tutti gli scenari `canal` e `save` |

## Che cosa ho fatto

Il Canale è un labirinto nuovo: pianta della revisione 4, sette anelli, gradino asciutto, cunicolo, acqua che scorre sulla strada giusta e sta ferma nei ciechi. La sequenza si gioca per intero dal pozzo alla diga, con regole ancora grezze. La vista è a 9,5 m e guarda 1,5 m avanti.

| File | Modifica |
|---|---|
| `levels/prologue/canal.tscn`, `canal_visual.tscn` | Rifatte: 57 parti, 129 muri |
| `levels/prologue/CanalLevel.cs` | Branco, filo al terzo giro, grata, corsa, quattro sezioni, ratti e bastone nascosti dove non si vede |
| `shared/level_kit/CrashTrigger.cs` | Nuovo: la grata che cade |
| `shared/level_kit/FloodWave.cs` | Silenzio prima del rombo, riquadri `ExtentPath`, `Carries` |
| `shared/level_kit/TripWire.cs` | `Pull()`: lo tira anche un ratto |
| `shared/level_kit/rats/Rat.cs`, `RatNest.cs` | Giro con soste agli angoli; vista solo in luce o a contatto; annegano |
| `shared/render/StretchReveal.cs`, `shared/player/CameraRig.cs` | `Glimpse` (vedere da lontano), `Aside` e `LeadMetres` |
| `shared/render/running_water.gdshader` | Foglie e strisce se scorre, velo opaco se è ferma |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `canal.tscn` | `OrthoSize` · `LeadMetres` | 9,5 · 1,5 m | Nota del PM sulla consegna 1 |
| `canal.tscn` | `RoundSpeed` · `SniffSeconds` · `Spacing` | 1,3 m/s · 1,8 s · 0,85 m | Mia scelta, da tarare con la consegna 2 (un giro dura 25,7 s) |
| `canal.tscn` | Ondata: silenzio, rombo, piena | 1 · 3 · 3 s | Revisione 4 §4 |
| `pursuit_canal.tres` | `DelaySeconds` | 75 s dallo schianto | Revisione 4 §2 |
| `CanalLevel` | `ThreadOnRound` · `WatchInsteadSeconds` | 3 · 6 s | Revisione 4 §1 e §2 |

## Test e scenari

- `canal_moments` (nuovo): la sequenza una volta sola, da chi conosce la strada. Non è un banco.
- `canal_is_closed`, `canal_man_is_seen`, `canal_shows_only_here`, `canal_water`, `canal_dam`, `canal_resume`, `canal_sounds`: riscritti sulla pianta nuova.
- **Tolti dal registro**, perché parlano della pianta vecchia: `canal_threads`, `canal_flood`, `canal_ring_in_time`, `canal_pit`, `canal_patrols`, `canal_watch`, `canal_rats`, `canal_reference`, `canal_careless`. Tornano con le consegne 2–4; `pit` e `patrols` no, assi e ronda alle grate non ci sono più. **R1–R5 e R8 non sono misurati.**

## Righe proposte per il Changelog

### Modificato
- **Il Canale dell'Abbazia** (M2.16, D-66) è un labirinto: svolte vere, cinque rami ciechi, un branco da aspettare al buio, una grata che cade alle spalle, il bastone solo dopo la corsa.

## Immagini

In `docs/tasks/M2.16/immagini/`, fotogrammi interi a 1280 × 720: `r4-03-gradino-e-branco.jpg`, `r4-05-ondata.jpg`, `r4-08-primo-bivio.jpg` (acqua che scorre a sinistra, ferma a destra), `r4-13-tana.jpg` (ratti fermati apposta). Le quattordici della sequenza si rifanno con `canal_moments` e `--write-movie`.

## Dubbi, scelte lasciate aperte, rischi

- **Diga a z 24,9** e scarichi a z 22,7: con la sala nuova l'anello G a (−96,9; 24,3) finiva dietro la diga. G è a (−97,25; 24,3) ed E a z 18,05, per stare contro il muro. M2.19 deve saperlo.
- **Correzioni del PM alla consegna 1:** dai bivi si vedono solo i primi 3 m di ogni imbocco e ogni cieco finisce con un gomito di 2 m; il secondo ha l'angolo a (−72; 5). La grata cade nella luce, storta, con la polvere. Tre crepe di luce nel cunicolo asciutto.
- **Al filo tirato dal branco annega un solo ratto**, come da §2: gli altri due sono nell'acqua e si salvano per regola, non per ciò che si vede. Nella consegna 3 serve una ragione visibile.
- `canal_man_is_seen` non conta più il filo con corda e campanella, né i piedi dietro il gradino: coprono pochi centimetri.
- L'ondata allaga tutti i riquadri insieme, non corre ancora lungo la strada: consegna 3.
- Consegna 2, dal PM: zampe e squittii da due tratti di distanza, silenzio di colpo per mezzo secondo, poi lo squittio e arrivano (`SoundBoard.Cue` e `Hush` di M2.22).
