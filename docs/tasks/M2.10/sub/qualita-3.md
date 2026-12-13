# Briefing M2.10 · passo 3 · qualita

| | |
|---|---|
| Branch | `sub/m2.10/qualita-3` · codice in vedi `git log` (commit `test(M2.10): scenari del suono…`) |
| Base | `sub/m2.10/kit-di-livello-2` (`59d8253`) |
| Passo dell'ordine | 3 · Scenari e regole d'architettura del suono |
| Build e test | 0 avvisi · 529 test verdi (10 nuovi: 1 + 6 regole del suono, 3 confini di `shared/audio`) |
| Verifica | i 5 scenari `sound_*`: 16 controlli verdi; con `--negative` 16 su 16 falliscono |

Eseguito dal Team Leader B senza lo strumento Agent, nel worktree `/home/claude/wt/m2.10-qualita-3`.

## Che cosa ho fatto

Scena `SoundSmoke` e cinque scenari che provano il cablaggio del suono sui contatori di `SoundBoard`; regole d'architettura che dicono che il gioco non dipende dal suono e che il suono ascolta soltanto.

| File | Modifica |
|---|---|
| `dev/SoundScenarios.cs` (+ `.uid`) | nuovo: `sound_steps_follow_surface`, `sound_bell_follows_mask`, `sound_lock_and_door`, `sound_shout_and_alarm`, `sound_survives_scene_reload` |
| `dev/scenes/SoundSmoke.tscn` | nuova: camera, terreno, `Bell` (ogni 6 s, 3 s), sette `SurfaceZone` (dati), `Lock`, `Door`, `Audio` |
| `dev/Scenarios.cs` | blocco `// M2.10` … `// end M2.10` |
| `tests/…/ArchitectureTests.cs` | modulo `shared/audio` ↔ `ThePaleStitch.Audio`; `shared/audio/` non usa `Actors`, `Player`, `UI`; `The_game_does_not_depend_on_the_sound` (nessun `.cs` fuori da `shared/audio/`, `levels/`, `dev/` usa `ThePaleStitch.Audio`, nessuna scena o risorsa fuori da `levels/` e `dev/` rimanda a `shared/audio/`); `The_sound_only_listens` (niente `_PhysicsProcess`, `NoiseBus.Emit`, scritture di `AmbientMask`/`Reset`, metodi che alzano `GameEvents`, `AddToGroup`, corpi fisici). `levels/` e `frontend/` erano già vietati a `shared/` |
| Guida §29.2 | righe degli scenari |

## Numeri

| Misura | Valore |
|---|---|
| Sintesi in Godot (`SoundBoard.SynthesisMs`, Debug, cloud carico) | 32,3 ms e 22,7 ms ai due caricamenti del prologo (budget 50 ms) |
| Caricamento del prologo nello scenario (`c.Load`, con allineamento dei fotogrammi) | 285 ms e 102 ms |
| Passi, volume per superficie al passo (raggio 4,5 m × rumorosità) | ciottoli −6,0; paglia −13,0; ghiaia −1,9; legno −4,1; fango −9,1; assi consumate −1,9; assi lungo il muro −9,1 dB |
| Furtivo / passo / corsa sui ciottoli | −15,6 / −6,0 / 0,0 dB; sotto la campana (maschera 0,8) −5,7 dB |
| Campana | errore massimo rispetto a `20·log10(maschera)` 0,00 dB |

## Righe proposte per il Changelog

### Aggiunto
- Scenari del suono (M2.10): `sound_steps_follow_surface`, `sound_bell_follows_mask`, `sound_lock_and_door`, `sound_shout_and_alarm`, `sound_survives_scene_reload`, sulla scena `dev/scenes/SoundSmoke.tscn`; con `--negative` falliscono tutti.
- Regole d'architettura del suono: il gioco non dipende da `ThePaleStitch.Audio`; `shared/audio/` non emette rumori né eventi, non scrive la maschera, non ha passo fisico, gruppi né corpi.

## Dubbi, scelte lasciate aperte, rischi

- Le superfici di `SoundSmoke` sono dati: lo scenario ne legge tipo e rumorosità e annuncia la superficie con `GameEvents.Player`, come fa il giocatore; non c'è un giocatore che cammina.
- Il «leaked at exit» non si vede da dentro uno scenario: lo giudica il `verify` sull'intero giro.
- La modalità a martello di M2.5 non è nella milestone: lo scenario la simula tenendo alta la maschera senza nuovi rintocchi.
