# Briefing M2.9 · passo 3 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.9/gameplay-ia-3` · ultimo commit: quello di questo briefing (codice in `b2c2f44`) |
| Base | `task/m2.9-sensi-su-piu-piani` a `d523bfb` (passi 1 e 2 uniti) |
| Passo dell'ordine | 3 · Udito con uscita anticipata e sonda riusata; `using` nei sensi |
| Build e test | 0 avvisi · 505 test verdi |
| Verifica di `qualita` | QUICK GREEN su `b2c2f44` (`--scenarios=interior_playability_reference,floor_,load_twelve_actors,guard_hears,scene_reload_survives_gc,shout`): 57 controlli, nessuna riga `ERROR`/`WARNING`; partite di strada, interno e cortile identiche seme per seme (le 80 storie uguali a quelle della base) |

Passo eseguito dal Team Leader in persona (sessione cloud senza strumento Agent), in un worktree separato da quello di verifica.

## Che cosa ho fatto

L'udito non lancia più raggi verso chi sta oltre il raggio del rumore (G-2) e riusa una query per ascoltatore invece di crearne una per muro; il sensore di luce rilascia subito i temporanei del motore. Nessun cambio di gioco: il risultato dell'udito è identico per costruzione (la prova su ≥ 1000 coppie è il passo 5).

| File | Modifica |
|---|---|
| `shared/senses/HearingProbe.cs` (nuovo, con `.uid`) | Query del raggio (solo occlusori) ed elenco dei muri esclusi, una per ascoltatore; nessun membro statico |
| `shared/senses/NoiseBus.cs` | `CanHear`: falso se `distanza > noise.Radius` prima di ogni raggio (confronto stretto). `AudibleRadius` e `CanHear` con la sonda come parametro facoltativo: con la sonda l'elenco si svuota, la query si riusa, `Exclude` si riassegna dopo ogni `Add`, il dizionario del risultato con `using`; senza, il codice di prima (`dev/StepMeter.cs` compila invariato) |
| `shared/senses/LightSensor.cs` | `using` sul dizionario di `IntersectRay` e sull'array di `GetNodesInGroup` (sul suo nucleo non tipizzato: `Array<Node>` non è `IDisposable`); il gruppo si rilegge a ogni misura come prima |
| `PerceptionComponent.cs` | `Ears` (la sonda), creata in `Attach`; `OnNoise` la passa a `CanHear` |
| `AlliesComponent.cs` | `TakeShout` usa la sonda della percezione |
| Guida §21.1, §21.6; Architettura §13.11 (regola 5) | Uscita anticipata, sonda, udito in 3D |

## Numeri introdotti o cambiati

Nessuno.

## Misura (`load_twelve_actors`, Linux cloud, misuratore del passo 2, non ancora allineato)

Raggi invariati (il misuratore conta ancora l'udito con l'algoritmo di prima: lo allinea il passo 5): 0,85 per attore, picco 48, impronta identica. Byte del «resto del thread», dove cade l'udito delle guardie: media **753 → 546** per passo (picco 90 976 → 87 472). Raccolte: 0 · 0 · 0 come prima.

## Righe proposte per il Changelog

### Modificato
- L'udito delle guardie non lancia raggi verso chi sta oltre il raggio del rumore e riusa una sonda per ascoltatore (`HearingProbe`) invece di una query e un array per muro (M2.9, G-2, C-2, CR-059); il sensore di luce rilascia subito dizionari e array del motore. Nessun cambio di gioco.

## Dubbi, scelte lasciate aperte, rischi

- **Marshalling di `Exclude`.** Riassegnare `Exclude` copia l'elenco nel lato nativo a ogni muro: nessun oggetto gestito nuovo, ma una copia nativa (al massimo 3 per rumore e ascoltatore). Il caso dell'ordine §8 (sonda non riusabile senza allocare) non si presenta: i byte gestiti dell'udito scendono.
- **Chiave `"rid"`.** `hit["rid"]` converte la stringa in `Variant` a ogni muro (allocazione nativa, come prima). Si può togliere con una chiave in cache in CR-017 se la misura sul PC lo chiede.
