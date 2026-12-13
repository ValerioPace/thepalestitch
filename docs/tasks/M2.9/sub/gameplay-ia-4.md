# Briefing M2.9 · passo 4 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.9/gameplay-ia-4` · ultimo commit: quello di questo briefing (codice in `a93ef83`) |
| Base | `task/m2.9-sensi-su-piu-piani` a `d523bfb` (passi 1 e 2 uniti) |
| Passo dell'ordine | 4 · Sotto-scena visiva della guardia; contratto `Visual` del giocatore |
| Build e test | 0 avvisi · 505 test verdi |
| Verifica di `qualita` | QUICK GREEN su `a93ef83` (`--scenarios=interior_playability_reference,floor_,scenes_load,scene_reload_survives_gc`), nessuna riga `ERROR`/`WARNING`; partite di strada, interno e cortile identiche seme per seme (80 storie uguali alla base) |

Passo eseguito dal Team Leader in persona (sessione cloud senza strumento Agent), in un worktree separato da quello di verifica.

## Che cosa ho fatto

Le tre mesh della guardia passano in una sotto-scena visiva istanziata come nodo `Visual`; la scena di gioco tiene solo ciò che il gioco legge. Il contratto `Visual` di guardia e giocatore è scritto nella Guida e nell'Architettura. Nessun file di `shared/player/` toccato.

| File | Modifica |
|---|---|
| `shared/actors/bodies/watchman_visual.tscn` (nuova) | Radice `Node3D` senza script; `Body`, `Helm`, `Nasal` alle trasformazioni e con i materiali di prima |
| `shared/actors/Watchman.tscn` | Le tre `MeshInstance3D` e le loro cinque sotto-risorse lasciano il posto al nodo `Visual` (istanza), nella stessa posizione dell'elenco; restano `Collision`, `Lantern` con `Glass` (S3), `Eyes`, `NavAgent`, `Mark`, componenti |
| Guida §22.0; Architettura §13.9 | Il corpo che si vede, contratto `Visual` (guardia e giocatore), stato di `bodies/` |

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

Nessun test nuovo qui: `SceneSeparationTests` sugli attori è del passo 5.

## Righe proposte per il Changelog

### Modificato
- La guardia ha una sotto-scena visiva, `shared/actors/bodies/watchman_visual.tscn`, istanziata come nodo `Visual` di `Watchman.tscn` (M2.9, C-3, ADR-021): la corsia Resa la veste senza toccare cervelli e sensi. Il giocatore ha già il suo `Visual` (`Mannequin.tscn`, assegnato alla Resa, S1).

## Dubbi, scelte lasciate aperte, rischi

- **Nota ad ADR-021 per gli attori** (da riportare nel rapporto): il contratto `Visual` è «figlio diretto del corpo, all'origine, il gioco non ne legge i figli». Il giocatore ne legge però la **rotazione** (`PlayerController` orienta i punti laterali del corpo con `Visual.GlobalBasis.X`): chi veste il giocatore non deve ruotare `Visual` per conto suo.
- `Glass` resta figlio di `Lantern` (S3): unica `MeshInstance3D` nella scena di gioco, eccezione dichiarata per il test del passo 5.
