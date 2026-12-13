# Briefing M2.10 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.10/kit-di-livello-2` · codice in `eece76e` |
| Base | `sub/m2.10/kit-di-livello-1` (`98f8b23`) |
| Passo dell'ordine | 2 · `SoundBoard` e aggancio al prologo e al cortile |
| Build e test | 0 avvisi · 519 test verdi (nel worktree) |
| Verifica di `qualita` | vedi rapporto del Team Leader (controllo rapido nel worktree `m2.10-qualita`) |

Eseguito dal Team Leader B senza lo strumento Agent, nel worktree `/home/claude/wt/m2.10-kit-di-livello-2`.

## Che cosa ho fatto

`SoundBoard` ascolta gli eventi della tabella del §4.2 e suona la banca; nodo `Audio` in fondo alla scena di gioco del prologo (dopo `Visual`) e del cortile. Nessun nodo esistente spostato, nessuna riga in `PrologueLevel.cs` né nel kit.

| File | Modifica |
|---|---|
| `shared/audio/SoundBoard.cs` (+ `.uid`) | nuovo: `Node`, `[GlobalClass]`, `Bank`, `BellPath`, `LockPath`, `DoorPaths`; sintesi al `_Ready` (flussi `AudioStreamWav` posseduti dal nodo, rilasciati in `_ExitTree`), 4 player dei passi a turno + 1 per ogni altra chiave (6), creati una volta; solo `_Process`; `Played`, `LastVolumeDb`, `StepKey`, `SynthesisMs` |
| `levels/prologue/thepalestitch_prologue.tscn` | 2 `ext_resource` in coda all'elenco, nodo `Audio` in fondo: campana `../Bell`, serratura `../MerchantDoor`, porte `../World/Door` (mercante) e `../World/MerchantHouse/First/Study/StudyDoor` |
| `dev/scenes/GroupYard.tscn` | 2 `ext_resource`, nodo `Audio` sotto la radice (non sotto `Sections`), solo banca |
| `shared/audio/synth/SoundSynth.cs` | campana e accordo senza seno/esponenziale per campione (fasore rotante, fattore di decadimento), niente `Floor` nei generatori: stessi suoni, sintesi più rapida |
| Guida §21.8 (tabella eventi → suoni), §26.15 (ricetta), Architettura §6.8 e §9 | documentazione |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `SoundBoard` | player dei passi | 4 | ordine §4.2 |
| `SoundBoard` | attesa massima al rilascio | 200 ms reali, solo se un suono suona ancora | vedi dubbi |

## Tempo di sintesi (budget ≤ 50 ms, S2)

Misura della sola `SoundSynth` su tutta la banca (34 flussi, ~16 s di audio), cloud con carico medio 6 su 2 CPU (tre Team Leader):

| Configurazione | Prima dell'ottimizzazione | Dopo |
|---|---|---|
| Debug (come l'editor) | 170–260 ms (misurato in Godot) | ≈ 44 ms (somma per generatore) |
| Release | ≈ 130 ms | ≈ 18 ms |

Il valore in Godot (`SoundBoard.SynthesisMs`) lo riporta lo scenario del passo 3; sul PC del committente, scarico, ci si aspetta meno. La differenza di caricamento del prologo è questa misura (nessun altro costo al `_Ready`).

## Test e scenari

Nessun test nuovo in questo passo (gli scenari sono del passo 3). Prove locali: `scenes_load`, `group_yard_loads`, `prologue_is_wired_with_the_kit` verdi, nessun «leaked at exit».

## Righe proposte per il Changelog

### Aggiunto
- `SoundBoard` (M2.10, CR-007, S4): nodo `Audio` in fondo alla scena di gioco del prologo e del cortile. Passi per superficie con volume dal raggio mascherato, campana che segue la maschera, raschio e scatto della serratura, cigolio della porta del mercante e dello studio, grida posizionate delle guardie, accordo all'allarme una volta per tentativo. Solo ascolto: nessun rumore, nessun evento, nessun passo fisico.

## Dubbi, scelte lasciate aperte, rischi

- **Rilascio dei flussi.** Un player fermato resta nel server audio fino al mix successivo e tiene il suo flusso: se il programma esce subito dopo aver scaricato la scena (lo fa lo `ScenarioRunner`), Godot segnala `AudioStreamWAV` e `AudioStreamPlaybackWAV` «leaked at exit» (visto su `prologue_is_wired_with_the_kit`, campana in anello). `SoundBoard._ExitTree` ferma i player, stacca i flussi e aspetta che il thread audio li lasci (conteggio dei riferimenti, al massimo 200 ms reali, solo se qualcosa suonava), poi li rilascia. Non tocca il tempo di gioco; nel gioco vero cade nella dissolvenza del router.
- **Bus dei passi:** quello della prima voce `step_*` della banca (`Effects`).
- **Grido e porta: un solo player per chiave** (ordine): due grida nello stesso istante ricominciano lo stesso player.
- **Porte:** agganciate le due di M2.4 nominate dall'ordine; l'imposta dell'abbaino (`DormerShutter`, anch'essa `DoorLeaf`) no.
- **Conflitto atteso con M2.5** in coda a `thepalestitch_prologue.tscn` (righe `ext_resource` e nodo in fondo): si tengono entrambe (PM).
