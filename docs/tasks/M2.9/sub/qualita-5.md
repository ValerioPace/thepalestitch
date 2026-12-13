# Briefing M2.9 · passo 5 · qualita

| | |
|---|---|
| Branch | `sub/m2.9/qualita-5` · ultimo commit: quello di questo briefing (codice in `37bc9c8`) |
| Base | `task/m2.9-sensi-su-piu-piani` a `dddd7a3` (passi 1–4 uniti) |
| Passo dell'ordine | 5 · Equivalenza dell'udito, `StepMeter` allineato, separazione degli attori, misure «dopo» |
| Build e test | 0 avvisi · 509 test verdi (+4 di `SceneSeparationTests`) |
| Verifica | QUICK GREEN su `37bc9c8` (`--scenarios=interior_playability_reference,floor_,load_twelve_actors,hearing_is_unchanged,scene_reload_survives_gc`): 47 controlli, nessuna riga `ERROR`/`WARNING`; partite identiche seme per seme (80 storie uguali alla base). `hearing_is_unchanged --negative`: rosso alla coppia di bordo (raggio = distanza = 11,219 m) |

Passo eseguito dal Team Leader in persona (sessione cloud senza strumento Agent), in un worktree separato da quello di verifica.

## Che cosa ho fatto

L'udito nuovo è confrontato con quello di prima su 5385 coppie del cortile: zero differenze. Il misuratore conta i raggi come li lancia il codice di oggi; il carico riporta «prima» e «dopo». I test di separazione coprono anche gli attori. Gli scenari della fascia passano dalle chiamate per riflessione a quelle dirette.

| File | Modifica |
|---|---|
| `dev/HearingReference.cs` (nuovo, con `.uid`) | Copia letterale di `AudibleRadius`/`CanHear` a `b9870ae` (con le sue allocazioni) e contatore dei raggi; `LooseCanHear`, uscita anticipata non stretta per il negativo |
| `dev/FloorScenarios.cs` | `hearing_is_unchanged`; `RaiseGaze`, `LowerGaze`, `StoreyTolerance` chiamati direttamente (via la riflessione del passo 2); lo scenario dello sguardo alzato controlla `GazeRaised` e `BandAbove` |
| `dev/Scenarios.cs` | Registrazione di `hearing_is_unchanged` nel blocco `// M2.9` (file non elencato al passo 5: una riga, dichiarata) |
| `dev/StepMeter.cs` | Percezione: niente raggi per punti fuori fascia, presenza e urto solo con testa e petto in fascia; udito: niente raggi oltre il raggio, replica con la sonda del misuratore |
| `dev/LoadScenario.cs` | Nota con il «prima» di M2.9 accanto al «dopo»; budget e controlli invariati |
| `tests/…/SceneSeparationTests.cs` | `The_watchman_draws_nothing_but_the_glass_of_his_lantern` (S3: ammessa una mesh figlia di una luce `stealth_light`), `Actor_visual_scenes_have_no_gameplay` (`bodies/*_visual.tscn` e `Mannequin.tscn`: niente corpi, collider, marcatori, luci), `Actors_instance_their_visual_scene_as_Visual` (guardia e giocatore) |
| Guida §29.5 | Metodo allineato, byte e raccolte, tabella prima/dopo |

## Misure

**`hearing_is_unchanged`** (cortile `GroupYard`, 17 × 7 origini a terra, 7 ascoltatori a 1,62 m dentro e fuori dal cancello, raggi 1,5–14 m più una coppia di bordo per origine e ascoltatore): **5385 coppie**, 1056 udite, 4085 oltre il raggio; **zero differenze** sull'esito e sul raggio dopo i muri; raggi dell'udito 7064 → 1611 (**−77 %**).

**`load_twelve_actors`** (Linux cloud, 60 s, 3600 passi):

| Per passo | Prima (`b9870ae`) | Dopo (`37bc9c8`) |
|---|---|---|
| Raggi per attore, media · max | 0,850 · 4 | 0,823 · 3 |
| Raggi per passo, media · p95 · picco | 10,2 · 22 · 48 | 9,9 · 21 · 36 |
| · udito, media · max | 0,33 · 15 | 0 · 0 |
| Byte attori (media · p95 · max) | 1868 · 3808 · 5760 | 1868 · 3808 · 5760 |
| Byte sensore di luce (media) | 461 | 461 |
| Byte replica dell'udito (media · max) | 258 · 186 496 | 0 · 0 |
| Byte resto del thread (media · max) | 753 · 90 976 | 523 · 2848 |
| Raccolte gen0 · gen1 · gen2 | 0 · 0 · 0 | 0 · 0 · 0 |
| ms attori + sensi (media · p95) | 0,412 · 0,652 | 0,359 · 0,557 |

Budget del `verify` (1,3 medi, picco 72) non toccato: la misura migliora. Determinismo verde (impronte uguali fra le due corse; l'impronta cambia rispetto a prima perché ora non conta più i raggi non lanciati).

## Righe proposte per il Changelog

### Aggiunto
- Scenario `hearing_is_unchanged` (M2.9, G-2, A7): l'udito con uscita anticipata e sonda è identico a quello di prima su 5385 coppie del cortile, con il 77 % di raggi in meno.
- `SceneSeparationTests` sugli attori (M2.9, C-3, A10): la guardia non disegna nulla nella scena di gioco (salvo il vetro della lanterna, S3), le sotto-scene visive non hanno gioco, guardia e giocatore istanziano il loro `Visual`.

### Modificato
- Il misuratore del carico conta i raggi come il codice di oggi (fascia verticale, uscita anticipata dell'udito) e riporta byte per passo e raccolte, prima e dopo (M2.9, C-2, CR-059).

## Dubbi, scelte lasciate aperte, rischi

- **Byte degli attori invariati.** I 1868 byte per passo vengono dai wrapper gestiti delle chiamate al motore (dizionari dei raggi della vista, ecc.): i `using` li rilasciano subito ma non li evitano. Ridurli è lavoro di CR-017 (C-4).
- **Udito a zero nel carico.** Nel percorso del carico il giocatore striscia: tutti i suoi passi cadono oltre il raggio delle guardie, quindi l'udito non lancia più raggi. Il risparmio su un caso con rumori udibili è quello di `hearing_is_unchanged`.
