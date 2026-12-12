# Briefing M1.7 · passo 3 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.7/gameplay-ia-3` · ultimo commit: quello di questo briefing (la punta del branch) |
| Base | `task/m1.7-due-guardie-e-sentinella` @ `ca79315` (passi 1 e 2 uniti) |
| Passo dell'ordine | 3 · `AlertNetwork`: grida, contagio a vista, filtro dei passi alleati (§4.3, scelte S2, S3, S6) |
| Build e test | 0 avvisi · 372 test unitari verdi (nel worktree; erano 325) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

Le guardie della stessa fazione si passano l'allarme solo con i sensi. Chi entra *in caccia* o dà l'allarme grida (`NoiseKind.Voice` sul `NoiseBus`, 14 m); un compagno che lo sente, al passo dopo, si volta, va a indagare sul punto del grido (o lo aggiunge alla caccia) e sale almeno a *sospettoso*. Chi vede un compagno in indagine, perlustrazione o caccia sale di un gradino, fino a *sospettoso*, una volta per compagno e per episodio. I passi dei compagni si ignorano.

| File | Modifica |
|---|---|
| `shared/rules/GroupRules.cs` (+ `.uid`) | Nuovo, puro: `Shouts`, `LevelAfterShout`, `LevelAfterSight`, `EventsAfterShout`, `EventsAfterSight`, `Ignores`; costanti strutturali `ShoutFloor` e `SightCeiling` (= *sospettoso*, S2 e S3) |
| `shared/actors/AlertNetwork.cs` (+ `.uid`) | Nuovo: registro statico per fazione (`Of`, `Count`, `AreCompanions`), popolato dai componenti in `_EnterTree`/`_ExitTree` |
| `shared/actors/components/AlliesComponent.cs` (+ `.uid`) | Nuovo componente: grido (`AfterStep`), casella delle grida dei compagni (`Receive`, `TakeShout`), stato visibile a doppio buffer e contagio (`SpotSearchingCompanions`); letture per scenari e overlay |
| `shared/actors/Watchman.tscn` | Due righe: `ext_resource` dello script e nodo `Allies` in fondo (dopo `Brain`) |
| `shared/actors/Actor.cs` | Proprietà `Allies`; `Allies?.AfterStep()` in `_PhysicsProcess` dopo i presentatori |
| `shared/actors/components/PerceptionComponent.cs` | `OnNoise`: passi di un compagno ignorati, voce di un compagno consegnata ad `AlliesComponent`; nuovo `SeesInFocus(point)` (cono focale + un raggio con la query riusata) |
| `shared/actors/components/AwarenessComponent.cs` | `HearShout()`, `SeeCompanion()` (parte degli eventi, con `GroupRules`) |
| `shared/actors/brain/WatchBrain.cs` | `Perceive` sovrascritto: prima le notizie dei compagni, poi i sensi; `AnswerShout` |
| `shared/actors/brain/WatchStates.cs` | `HuntState.Call(place)`: il punto del grido diventa il prossimo da controllare; `Target` e `Called` lo mostrano |
| `shared/actors/archetypes/ArchetypeDef.cs` | Campi `Faction` (enum `Faction`: `Unset` = 0, `Watch` = 1) e `ShoutRadius`, validati |
| `shared/actors/archetypes/watchman.tres`, `sentry.tres` | `Faction = 1`, `ShoutRadius = 14.0` |
| `tests/.../GroupRulesTests.cs` | Nuovo |
| `tests/.../GroupArchitectureTests.cs` | Nuovo (A11) |
| `tests/.../ArchetypeTests.cs` | `The_watch_shouts_to_its_companions` (due casi) |
| `docs/tech/ARCHITECTURE.md` | §13.3 (riga del componente, chiamate nuove), §13.5 (fazione e grido), §13.7 (stato, schema, determinismo, contratti) |
| `docs/tech/TECHNICAL_GUIDE.md` | §22.0 (nodo `Allies`, numeri negli archetipi), §22.1 (nota sull'udito), nuova §22.9 con numeri ed esempio |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `watchman.tres`, `sentry.tres` | `ShoutRadius` | 14 m | Approvato (ORDINE §4.3, proposta 14 m) |
| `watchman.tres`, `sentry.tres` | `Faction` | 1 (`Watch`) | ORDINE §4.3 punto 4 («oggi `Watch` per entrambi») |
| `ArchetypeDef.Validate` | intervallo di `ShoutRadius` | [1, 60] m | Controllo di sanità, come gli altri `Between`; non è un numero di gioco |
| `GroupRules` | `ShoutFloor`, `SightCeiling` | *sospettoso* | Strutturali, dalle scelte S2 e S3 (come i livelli di `AwarenessRules`) |

Nessun altro numero: «in cima al gradino» riusa `AwarenessRules.ToTopOf` (come la fine di un'indagine seria). Nessun numero nuovo nel C# dei componenti.

## Determinismo e «nessun effetto con una guardia»

- **Passo successivo per tutti (G8).** Il grido emesso nel passo *n* viene messo nella casella di chi lo riceve con il numero del passo fisico (`Engine.GetPhysicsFrames()`) e si consuma solo in un passo > *n*, nel `Perceive` del ricevente; l'udibilità (`NoiseBus.CanHear`) si calcola allora, dalla posizione d'inizio passo del ricevente. Per il contagio ogni attore pubblica alla fine del passo occhi, «in perlustrazione» ed episodio, e tiene lo stato del passo prima: chi guarda legge sempre quello del passo precedente. I raggi colpiscono solo il mondo statico (`OccluderMask`). L'ordine dei `Tick` quindi non conta. Prova: nella sonda, la guardia che riceve il grido nello stesso passo dell'emettitore (viene dopo nell'albero) non reagisce prima del passo successivo.
- **Nessuna casualità** nella rete (anche controllato da `GroupArchitectureTests`); `Actor.Random` non è toccato. L'ordine di `Brain.Tick` non cambia: si aggiungono `WatchBrain.Perceive` (sovrascrittura del passo esistente) e `Allies.AfterStep()` in `Actor._PhysicsProcess` dopo i presentatori.
- **Con una guardia sola**: la propria voce si scarta come ogni proprio rumore (`noise.Source == attore`); senza compagni nel registro il contagio non lancia raggi; il filtro dei passi riguarda solo sorgenti `Actor` della stessa fazione (il giocatore non lo è). Il grido viene comunque emesso: lo vedono solo l'anello dei rumori (grafica) e gli strumenti di `dev/`.

## Test e scenari

- `GroupRulesTests` (39 casi): quando si grida (ingresso in caccia, allarme, non restandoci, non negli altri cambi); dopo un grido almeno *sospettoso*, in cima al gradino, mai più basso, il cacciatore resta in caccia; dopo la vista un gradino, in cima al gradino successivo, tetto *sospettoso* anche ripetendo; filtro dei passi.
- `GroupArchitectureTests` (6 casi): `AlertNetwork.cs`, `AlliesComponent.cs`, `GroupRules.cs` non nominano `Player…`, `IPerceivable`, `Perceivables`, `Target`; non usano `Random`, `RunSeed`, `GD.Rand…`.
- `ArchetypeTests`: fazione e grido di `watchman.tres` e `sentry.tres`.
- Build `-warnaserror`: 0 avvisi. Test unitari: 372 verdi.
- **Partite del prologo, nel worktree, sul codice finale:**

  | Scenario | Esito |
  |---|---|
  | `playability_reference --runs=10` | 10/10, **10 partite identiche** |
  | `playability_careless_standing --runs=10` | 0/10, **10 identiche** |
  | `playability_careless_walking --runs=10` | 0/10, **10 identiche** |
  | `playability_careless_torch --runs=10` | 0/10, **10 identiche** |
  | `alert_rises_with_time`, `alert_fades_after_a_scare` | 17/17, 8/8 |
  | `hunting_guard_walks_alley_to_the_end` | 12/12 |
  | `archetypes_are_valid`, `group_yard_loads` | 10/10, 20/20 |
  | `guard_hears_walking_from_behind`, `suspicious_round_has_extra_stops`, `calm_guard_never_enters_alley` | 1/1, 10/10, 1/1 |

  Nessuna riga `ERROR`/`WARNING` in questi lanci (la prima importazione del worktree ha dato i soliti errori dei font non ancora importati).
- **Sonda temporanea nel cortile** (`dev/ProbeGroup.cs`, non committata): grido emesso all'ingresso forzato in caccia; il compagno a 8,6 m lo sente al passo dopo, indaga esattamente sul punto del grido, sale a *sospettoso* (sospetto invariato, 0); l'emettitore non sente sé stesso; passo di un compagno ignorato, passo del giocatore indagato; compagno visto indagare → un gradino (*calmo* → *inquieto*), una volta sola in 10 passi; stesso seme due volte → stessa storia dopo 8 s.
- `verify` completo e banchi a 50 semi non lanciati (PC condiviso): li fa `qualita`.

## Righe proposte per il Changelog

### Aggiunto
- Rete d'allarme (CR-034, M1.7 S2, S3): una guardia che entra in caccia o dà l'allarme grida (rumore `Voice` di 14 m, smorzato dai muri); un compagno della stessa fazione che la sente si volta, va a indagare sul punto del grido (in caccia lo aggiunge ai nascondigli da controllare) e sale almeno a *sospettoso*. Chi vede un compagno in indagine, perlustrazione o caccia sale di un gradino, fino a *sospettoso*, una volta per compagno e per episodio. Tutto passa dai sensi e vale dal passo fisico successivo, qualunque sia l'ordine delle guardie.
- `AlertNetwork` (registro per fazione), `AlliesComponent` (nodo `Allies` della guardia), regole pure `GroupRules` con `GroupRulesTests`; regola d'architettura `GroupArchitectureTests`: la rete non conosce il giocatore e non estrae numeri casuali (A11).
- `ArchetypeDef.Faction` (`Watch`) e `ArchetypeDef.ShoutRadius` (14 m) in `watchman.tres` e `sentry.tres`, validati all'avvio.

### Modificato
- Le guardie ignorano i passi dei compagni della stessa fazione (dalla CR-015); le grida no.

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **`NoiseBus` basta.** `NoiseEvent.Source` (un `Node3D`) dice chi ha emesso il rumore: con `AlertNetwork.AreCompanions` (un altro `Actor` della stessa `Faction`) la sorgente si riconosce senza toccare `NoiseBus` né `GameEvents` (S6). `AlarmRaised` e `AlertLevelChanged` non sono serviti: il grido nasce dal confronto del livello e dell'allarme prima e dopo il passo, dentro l'attore.
2. **Il grido con una guardia sola fa l'anello dei rumori.** Nel prologo, quando la guardia entra in caccia o dà l'allarme, `NoiseRingSpawner` (in `shared/senses/`, ascolta `Emitted`) disegna un anello di 14 m. È solo grafica: non cambia le partite (verificato) né l'HUD; il giocatore può vederlo come segnale leggibile. Se il committente non lo vuole nel prologo, l'alternativa è gridare solo se la fazione ha almeno un altro membro nella scena (una riga in `AfterStep`): è una scelta di design, non l'ho fatta.
3. **«Un gradino» e «almeno sospettoso» portano in cima al gradino** (`AwarenessRules.ToTopOf`), come la fine di un'indagine seria (§22.7): il gradino tiene per `1/EventFade` (120 s con i valori base) prima di scendere. Portare solo al fondo del gradino lo farebbe perdere al primo passo tranquillo, cioè non si vedrebbe.
4. **Ordine nella reazione al grido:** indagine (+0,35 d'inquietudine) e scatto di testa (+0,10) come per ogni rumore, poi il tetto minimo di *sospettoso*. Una guardia già sospettosa oltre circa 2,55 che sente un grido passa quindi *in caccia* per le regole d'inquietudine esistenti, non per il grido: «almeno sospettoso» lo permette. Il sospetto (0–1) non cambia.
5. **Grido in caccia: una casella sola.** Il punto del grido diventa il prossimo nascondiglio da controllare; un grido più recente sostituisce quello ancora in sospeso. Una coda di più punti richiederebbe un numero (la capienza): non l'ho introdotto.
6. **Chi conta come «in perlustrazione» per il contagio:** gli stati `Investigate`, `Search`, `Hunt` (l'ordine li equipara a «lanterna alzata e segno sopra la testa»). La sentinella senza lanterna conta allo stesso modo; il compagno in allarme (`Alert`) no, perché grida. La vista del compagno non tiene conto della luce su di lui: con la lanterna alzata è visibile, una sentinella senza lanterna al buio verrebbe vista lo stesso.
7. **Più grida nello stesso passo:** si risponde alla più vicina udibile; a parità esatta di distanza vince la prima arrivata (ordine dei `Tick`): improbabile, ma è l'unico punto in cui l'ordine potrebbe contare.
8. **Il registro degli episodi** (`Dictionary` per compagno) e la casella delle grida allocano solo alla prima occorrenza; nessuna allocazione per passo.
9. **Architettura §13.4 / §13.5.** L'ordine indica §13.4 per `Faction`, ma gli archetipi sono in §13.5 (dove il passo 2 ha messo `Duty`): ho messo lì la fazione.
10. **Nel cortile** la sentinella usa ancora `watchman.tres` con `Sentry = true` (cono 20 m): il collegamento a `sentry.tres` è del passo 4. Con 24 m di cono la sentinella vedrà più spesso i compagni perlustrare al centro del cortile: da guardare con il banco del cortile.
