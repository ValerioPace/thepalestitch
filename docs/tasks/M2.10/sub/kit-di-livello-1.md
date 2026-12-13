# Briefing M2.10 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.10/kit-di-livello-1` · codice in `2faf47c` |
| Base | `task/m2.10-suono-minimo` a `dd3ecae` |
| Passo dell'ordine | 1 · Sintesi, banca dei suoni, bus |
| Build e test | 0 avvisi · 519 test verdi (nel worktree; 10 nuovi in `SoundSynthTests`) |
| Verifica di `qualita` | vedi rapporto del Team Leader (controllo rapido nel worktree `m2.10-qualita`) |

Eseguito dal Team Leader B senza lo strumento Agent (sessione cloud): produzione nel worktree `/home/claude/wt/m2.10-kit-di-livello-1`, verifica in un worktree separato.

## Che cosa ho fatto

Sintetizzatore puro (`SoundSynth`, otto generatori), banca dei suoni come dati (`SoundBank` + `SoundDef`, `sound_bank.tres`, 13 chiavi di S3) e layout dei bus di S2. Nessun nodo nelle scene: il gioco non cambia.

| File | Modifica |
|---|---|
| `shared/audio/synth/SoundSynth.cs` (+ `.uid`) | nuovo: `SoundGenerator`, `SynthParams`, `SoundSynth.Generate` (PCM 16 bit mono 22 050 Hz, picco −1,4 dBFS, `Random` a seme costante per generatore e variante) |
| `shared/audio/SoundBank.cs` (+ `.uid`) | nuovo: risorsa `[GlobalClass]` residente (`ResidentResources.Keep`), `ReferenceRadius`, `Sounds`, `Find`, `Validate` |
| `shared/audio/SoundDef.cs` (+ `.uid`) | nuovo (vedi dubbi): una voce della banca, con `Check` |
| `shared/audio/sound_bank.tres` | nuovo: 13 voci |
| `default_bus_layout.tres` | nuovo, radice del progetto |
| `tests/…/ThePaleStitch.Tests.csproj` | una riga: compila `shared/audio/synth/**` |
| `tests/…/Tests/SoundSynthTests.cs` | nuovo, 10 test |
| Guida §21.8, Architettura §4 e §13.9 | documentazione |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `default_bus_layout.tres` | `Effects` / `Ambience` / `Voice` / `Music` | −6 / −8 / −4 / −10 dB, tutti verso `Master` | S2 |
| `sound_bank.tres` | `ReferenceRadius` | 9 m | S2 |
| `sound_bank.tres` | `VolumeDb` dei passi | 0 dB | S2 |
| `sound_bank.tres` | `VolumeDb` altri | `bell_toll` 0, `lock_scrape` −6, `lock_open` −3, `door_open` −3, `guard_shout` −2, `alarm_sting` −3 | proposta del TL, da ritoccare al playtest (S2 alternativa) |
| `sound_bank.tres` | bus | passi, serratura, porte → `Effects`; campana → `Ambience`; grido → `Voice`; accordo → `Music` | proposta del TL |
| `sound_bank.tres` | posizionati | `lock_scrape` (UnitSize 4, Max 30 m), `guard_shout` (6, 45 m) | ordine §4.2 (Tool e Voice all'origine) |
| `sound_bank.tres` | timbri | lunghezze 0,16–0,45 s per i passi, campana 196 Hz con giro di 3,2 s, accordo su 55 Hz, grido 180→260 Hz | scelte di sintesi del TL, solo presentazione |

## Test e scenari

`SoundSynthTests` legge la banca e il layout come testo (come `ArchetypeTests`) e genera **ogni** suono della banca: stessi byte a due chiamate (A7); picco ≤ −1 dBFS e > −6 dBFS; durata uguale a `Seconds`; ogni chiave su un bus del layout con volume ≤ 0 dB; le 13 chiavi di S3; passi a 0 dB con 4 varianti diverse fra loro; solo la campana in anello, chiusa sul silenzio; i cinque bus di S2 verso `Master`.

## Righe proposte per il Changelog

### Aggiunto
- Suono generato da codice (M2.10, CR-007 prima parte, S1): `ThePaleStitch.Audio.SoundSynth`, otto generatori (passo, assi che scricchiolano, campana, raschio, scatto, cigolio della porta, grido senza parole, accordo d'allarme), deterministici, nessun file audio (G11).
- Banca dei suoni `shared/audio/sound_bank.tres` (`SoundBank`, `SoundDef`, residenti per ADR-022) con le 13 chiavi di S3 e il raggio di riferimento dei passi (9 m = 0 dB).
- Layout dei bus `default_bus_layout.tres`: `Master`, `Effects` −6, `Ambience` −8, `Voice` −4, `Music` −10 dB (S2).

## Dubbi, scelte lasciate aperte, rischi

- **`SoundDef.cs` è un file in più** rispetto alla tabella del §4: in Godot una risorsa C# annidata vuole il suo file con il nome della classe. Sta in `shared/audio/`, cartella assegnata per intero alla corsia (eccezioni del §4).
- **Chiavi delle assi:** `step_creakingwood` e `step_wallwood` (nome della superficie `SurfaceType` in minuscolo, la stessa regola delle altre cinque).
- **Tempo di caricamento «prima»:** una sonda GDScript (`-s`) su questo progetto non termina in headless; il costo della sintesi si misura direttamente nel passo 2 (`SoundBoard.SynthesisMs`, cronometro intorno alla generazione) e lo riporta lo scenario del passo 3. La differenza di caricamento del prologo è quella misura.
- I volumi non di S2 e i timbri sono proposte da sentire al playtest.
