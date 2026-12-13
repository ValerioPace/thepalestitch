# Rapporto M2.4 · La casa del mercante in graybox (fetta P1, senza la trappola)

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 13 dicembre 2026 (S1–S5 come proposte) |
| Branch del rapporto | `sub/m2.4/team-leader` (nato da `3cfb29f`) |
| Base | `task/m2.4-casa-del-mercante` a `19764d2`; punta finale del task `3cfb29f` più il merge di questo rapporto |
| Inizio · fine | 13 dicembre 2026, 09:37 · 17:10 (ora italiana), con un'interruzione per il limite d'uso tra il passo 5 e la ripresa delle 15:31 |
| Esito del verify | **VERIFY: GREEN** su `76023b0` (task integrato, passi 1–7 e S-3; Linux, `tools/verify.sh`): 478 test, 391 controlli negli scenari, 1 avviso di Jolt ammesso. Dopo il verify: +4 test di `MerchantHouseGridTests` (482 verdi), nessuno scenario cambiato |

Eseguito dal Team Leader B in una **sessione cloud Linux** (D-38) **senza lo strumento Agent**. Ho eseguito io ogni passo nel ruolo dell'agente indicato, ciascuno in un worktree proprio (`/home/claude/wt/m2.4-<agente>-<passo>`). Ogni controllo rapido è un passo separato, fatto nel worktree di verifica `/home/claude/wt/m2.4-qualita`, mai in quello di produzione.

## 1. In breve

Dietro la porta del mercante adesso c'è la casa:
- fondaco con le balle di lana, cucina con la brace;
- scala lungo il muro, con tre gradini consumati che scricchiolano;
- corridoio sul vano della scala; studio con il buco della serratura, il registro con il soprannome e il mercante che gira la testa mentre la candela si spegne, a tempo fermo;
- camera con l'abbaino che chiude il prologo.

Prima c'è il contratto: `LevelAttempt` con le sezioni, `InteriorZone`, `InteriorOpening`, il kit modulare sulla griglia di D-24, `DoorLeaf`, `PeepHole`, `LevelExit`. Le partite della strada e del cortile sono **identiche seme per seme dopo ogni passo**.

Il committente deve confermare due scelte (§7): **come si entra nello studio** e **la casa senza falde**.

## 2. Branch da unire, nell'ordine

Il PM ha già unito i passi 1–2 nella milestone con `3eec9c3` (S1). Ordini di sincronizzazione eseguiti: **S-2** → `fd21018`, **S-3** → `4643651`, con i conflitti di documentazione risolti: la Guida §26.12 resta a M2.6, le mie ricette diventano §26.13 e §26.14; nell'Architettura convivono le righe di `Checkpoint` e di `LevelExit`.

| # | Branch | Ultimo commit | Briefing | Merge nel task | Controllo rapido |
|---|---|---|---|---|---|
| 1 | `sub/m2.4/kit-di-livello-1` | `62f9410` | [sub/kit-di-livello-1.md](sub/kit-di-livello-1.md) | `a18b3c0` | GREEN (partite identiche; `caught_then_quit` rosso come atteso fino al passo 2) |
| 2 | `sub/m2.4/qualita-2` | `3ca32a0` | [sub/qualita-2.md](sub/qualita-2.md) | `eedeaa3` | GREEN |
| 3 | `sub/m2.4/kit-di-livello-3` | `c201497` | [sub/kit-di-livello-3.md](sub/kit-di-livello-3.md) | `fde0ccd` | GREEN |
| 4 | `sub/m2.4/kit-di-livello-4` | `a0ae0be` | [sub/kit-di-livello-4.md](sub/kit-di-livello-4.md) | `bfcfa90` | GREEN |
| 5 | `sub/m2.4/kit-di-livello-5` | `d417544` | [sub/kit-di-livello-5.md](sub/kit-di-livello-5.md) | `de13739` | GREEN |
| 6 | `sub/m2.4/kit-di-livello-6` | `0289181` | [sub/kit-di-livello-6.md](sub/kit-di-livello-6.md) | `0d5b643` | GREEN |
| 7 | `sub/m2.4/qualita-7` | `f8555ac`, poi `b796000` | [sub/qualita-7.md](sub/qualita-7.md) | `68f5705`, poi `3cfb29f` | GREEN |

**Dopo S-2, i controlli rapidi hanno usato i soli scenari di partita** (`playability_reference`, `playability_careless`), come chiesto dal PM. I due filtri prendono anche i percorsi del cortile e, dal passo 7, `interior_playability_reference`; non prendono `playability_dawdling` né `playability_by_difficulty`. A questi si aggiungono gli scenari del passo. Durata: da 63 a 80 s.

Il passo 7 ha **due commit separati**:
- `f8555ac` porta le partite di riferimento Linux `dev/golden/linux/interior_reference.json`, generate con `--update-golden` solo per il percorso nuovo, con l'autorizzazione del PM per questa sessione: **da esaminare prima del merge nella milestone**;
- `b796000` è un test aggiunto dopo il primo merge (A7 sulla scena).

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde | **Verificato su Linux** | `tools/verify.sh` su `76023b0`: GREEN, 478 test, 391 controlli, 1 avviso Jolt ammesso. Il `verify.ps1` su Windows va fatto sul PC |
| A2 | Partite di strada e cortile identiche dopo ogni passo | **Verificato** | Controllo rapido di ogni passo e `verify`: 7 percorsi × 10 semi identici. Prologo confrontato con `golden/linux/` del repository; cortile con le partite Linux registrate in locale sulla base `19764d2`, non versionate, come deciso dal PM |
| A3 | Il ciclo del tentativo vive solo in `LevelAttempt` | **Verificato** | `LevelAttemptContractTests` (sorgenti e scene), `level_attempt_cycle` 18/18, `caught_then_quit_stays_in_menu` |
| A4 | `InteriorZone` riporta edificio, piano e stanza; i varchi nominano stanze esistenti | **Verificato** | `interior_zones_report_the_place` 5/5. I 7 varchi della casa sono controllati a mano contro le 6 stanze (§5); un controllo automatico sulla casa non c'è |
| A5 | Avvio da sezione dichiarato e deterministico | **Verificato** | `house_section_starts_declared` 14/14 (`house`, `trap`) |
| A6 | Strada invariata; casa raggiungibile per piano solo a porta aperta; sottotetto e retro no | **Verificato** | `house_reachability` 39/39: strada **385 m²** in tutte e tre le fasi; casa: terra 44,3 m², primo piano 30,8 m² (44,0 con lo studio aperto), sottotetto 0. Nove immagini `house_reachability_<fase>[_floorN].png` nel report |
| A7 | Casa sulla griglia e dentro l'involucro; moduli con le misure del §4.3 | **Verificato** | `LevelKitModuleTests` (35), `MerchantHouseGridTests` (4: 128 moduli sulla sotto-griglia e ruotati di 90°, moduli e arredi dentro x 17…27, y 0…7, z −16…−8) |
| A8 | Gradini consumati ×1,6 al centro, ×0,7 lungo il muro | **Verificato** | `worn_steps_creak` 5/5 |
| A9 | Buco della serratura solo visivo | **Verificato** | `keyhole_is_only_a_look` 7/7: guardia e campana identiche con e senza lo sguardo, nessun rumore |
| A10 | Registro con il soprannome in inglese e italiano | **Verificato** | `ledger_names_the_alias` 4/4, `LocalizationTests` |
| A11 | Momento E | **Verificato** | `merchant_turns_his_head` 13/13 |
| A12 | L'abbaino chiude il prologo | **Verificato** | `dormer_ends_the_prologue` 4/4 |
| A13 | Scena visiva di soli blocchi grigi; separazione rispettata | **Verificato** | `SceneSeparationTests`; nella scena visiva solo `MeshInstance3D`, `PrismMesh` e `CSGBox3D` senza collisione, con i materiali grigi di oggi |
| A14 | Percorso `interior_reference`, partite nuove, 30 semi | **Verificato su Linux** | `interior_playability_reference`: 30/30, 27,3 s. Partite Linux in `f8555ac`; **partite Windows da registrare sul PC** (§7) |
| A15 | `ArchitectureTests` verdi; nessun file fuori dal §5 | **Verificato, con una deviazione** | `ArchitectureTests` verdi. Unico file fuori perimetro: una riga di `LocalizationTests.cs` (§6) |

## 4. Numeri prima e dopo

| Misura | Prima (`19764d2`) | Dopo (`76023b0`) |
|---|---|---|
| Partite del prologo (4 percorsi × 10) | Riferimento | Identiche |
| Partite del cortile (3 × 10) | Riferimento Linux locale | Identiche |
| Mappa della strada | 385 m² (Linux; 382,5 nel codice) | 385 m² |
| Banco della strada | Registro STATO §5: 92 % (46/50) e negligenti 0 % | Non rimisurato: partite identiche (D-21, ordine §3) |
| Percorso D–E (nuovo, S2) | — | 30/30 su Linux, 27,3 s (D-09 non giudicato) |

Numeri nuovi:

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| Moduli (`shared/level_kit/modules/*.tres`) | misure | §4.3 dell'ordine; falda 2 × 1 × 2 m | §4.3, S3; misure della falda scelte da me |
| `SurfaceZone` | `CreakingWood`, `WallWood` | ×1,60, ×0,70 | S4 |
| `House/Lights/Candle`, `Embers` | energia, raggio | 1,0 e 4 m; 0,4 e 2,5 m; con ombre | S3 |
| `Prologue` | `PageSeconds`, `HeadTurnSeconds` | 6 s, 1,5 s | S3 |
| `LevelAttempt` | `RestartSeconds` | 4 s | ordine §4.1 |

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `shared/level_kit/LevelAttempt.cs`, `LevelSection.cs`, `InteriorZone.cs`, `InteriorOpening.cs` (con `IDoor`, approvato dal PM); `PrologueLevel.cs`, `GroupYard.cs` e le loro scene; `dev/scenes/InteriorSmoke.tscn` | Il contratto del tentativo e degli interni; ADR-023 |
| 2 | `dev/HouseScenarios.cs`, `dev/ReachabilityMap.cs` (piani), `dev/Scenarios.cs`, `LevelAttemptContractTests` | Scenari del contratto, mappa per piani |
| 3 | `shared/level_kit/modules/**`, `rules/ModuleRules.cs`, `LevelKitModuleTests` | Kit modulare (7 moduli); i muri hanno l'origine sulla faccia posteriore, così un muro perimetrale sta sulla sotto-griglia con la faccia sul bordo |
| 4 | `DoorLeaf.cs`, `PeepHole.cs`, `LevelExit.cs`, `SurfaceZone.cs` | Componenti della casa e due superfici in coda |
| 5 | `thepalestitch_prologue.tscn`, `prologue_visual.tscn` | Schizzo quotato (`534d03f`); involucro vuoto con le partite identiche (`48c10c0`); casa completa (`d417544`) |
| 6 | `PrologueLevel.cs`, scena, `strings.csv` (e traduzioni rigenerate) | Serratura → casa; buco della serratura; registro; momento E con `Tween` nel passo fisico e `ProcessMode`; abbaino; avvio da `house` e `trap`. Il giocatore va sul marcatore **solo** quando la sezione parte al caricamento, non quando la si raggiunge giocando (come chiesto dal PM con S-3) |
| 7 | `dev/HouseScenarios.cs`, `dev/PlayabilityBench.cs` (solo il percorso nuovo), `MerchantHouseGridTests`, `golden/linux/interior_reference.json` | Scenari della casa, percorso D–E, A7 sulla scena |

## 6. Deviazioni dall'ordine

1. **Niente Agent.** Ho eseguito i passi io, in worktree separati; produzione e verifica sono rimaste distinte. I passi 3 e 4 sono stati prodotti uno dopo l'altro, non in parallelo, partendo dalla stessa punta.
2. **Una riga in `tests/…/LocalizationTests.cs`** (passo 6, `kit-di-livello`): `{nickname}` è ammesso tra i segnaposto. Il test voleva che ogni segnaposto fosse un'azione, e la pagina del registro chiesta dall'ordine lo rendeva rosso.
3. **Sottotetto pieno, senza falde** (§4.5 «solaio e falde»): con la cima piatta a 7 m le falde avrebbero abbassato la sagoma e cambiato l'ombra sul cortile. Il modulo `roof_pitch` esiste.
4. **Abbaino** come finestra alta nella parete ovest della camera, chiusa da un'imposta `DoorLeaf`: il tetto è piatto, quindi un abbaino vero non c'è.
5. **Come si entra nello studio:** finito lo sguardo dal buco della serratura, la porta si apre (§7).
6. **Partite Linux di `interior_reference`** nel repository (`f8555ac`), con l'autorizzazione del PM: **in deroga a CLAUDE.md §2**, che riserva `dev/golden/linux/` al PM. Le partite Windows mancano.
7. **Controlli rapidi** dopo S-2 con i due filtri di partita invece di `--scenario=playability` (indicazione del PM). Il `verify.sh --quick` arrivato con S-3 non l'ho usato: dopo S-3 ho fatto direttamente il `verify` completo.

## 7. Domande e blocchi

Nessun blocco. Da decidere o confermare:

1. **Entrata nello studio:** va bene che la porta si apra alla fine dello sguardo? In alternativa: una seconda interazione sulla porta, oppure la porta già aperta.
2. **Casa senza falde e abbaino nella parete:** si possono accettare per il graybox, oppure le falde vanno sopra i 7 m dove il piano della luna lo permette (fascia a nord-est)? Questo cambierebbe la sagoma ma non l'ombra.
3. **Partite di riferimento:** il PM esamina `f8555ac` (Linux, `interior_reference`) e fa registrare le Windows sul PC (`--scenario=interior_playability_reference --update-golden`). Le partite Linux del cortile, oggi solo locali, le registra il PM come ha detto.
4. **Prompt e pavimenti:** i pavimenti del primo piano non hanno una superficie e contano come selciato. Serve una zona di assi?

## 8. Proposte per i documenti del Project Manager

- **Changelog:** le righe sono nei sette briefing.
- **Backlog:**
  - CR-014 seconda parte (`LevelAttempt`, `InteriorZone`, `LevelExit`): *In verifica*.
  - CR-056 (navigazione cotta dal kit): *In verifica*, chiusa da `LevelAttempt`.
  - `dev/LoadYard.cs` ancora sul vecchio ciclo: voce nuova a bassa priorità, «`LoadYard` su `LevelAttempt`».
  - Voce nuova: «controllo automatico dei varchi della casa (ogni `InteriorOpening` nomina stanze esistenti)». Oggi c'è solo sulla scena di prova.
- **Guida e Architettura:** aggiornate nei passi; ADR-023 scritto. Il PM aggiunga a ADR-023 la frase su `IDoor` approvata.
- **Briefing del passo 3:** cita ancora la «Guida §26.12»; dopo S-3 la sezione è la §26.13.

## 9. Checklist di playtest proposta

1. Partita completa dal vicolo all'abbaino: la serratura apre la porta, il prologo non finisce lì; la campana continua.
2. Nel fondaco, accovacciati dietro le balle: riparo basso; sulla paglia gli anelli del rumore sono piccoli e l'HUD dice «Paglia».
3. Scala al centro: sui tre gradini chiari gli anelli crescono e l'HUD dice «Assi che scricchiolano». Lungo il muro: anelli piccoli, «Assi lungo il muro». Salita e discesa senza scivolare.
4. Dal corridoio si vede l'abbaino attraverso la porta della camera.
5. Buco della serratura con E: candela e mercante di spalle; si esce con V e poi con S. Dopo, la porta dello studio è aperta.
6. Registro in inglese e in italiano, con due soprannomi diversi (creazione del personaggio).
7. Momento E guardando la guardia in strada (prima persona): la guardia resta ferma, la testa gira, la candela si spegne, poi tutto riparte.
8. Abbaino: cartello di fine e ritorno al menu dopo 7 s.
9. Cattura in strada e ripartenza. Cattura dopo la serratura: con M2.6 si riparte dentro la porta, sezione `house`.
10. *Debug › Collisioni visibili* nella casa: muri, solai, rampa e arredi coincidono con i blocchi grigi; nessun buco nelle facce esterne.

## 10. Tempi e costi

Stime dagli orari dei comandi: senza lo strumento Agent non ci sono durate né token per subagente.

| Agente | Passi | Tipo | Durata |
|---|---|---|---|
| Team Leader | Lettura, merge, sincronizzazioni, rapporto | — | circa 45 min |
| `kit-di-livello` | 1, 3, 4, 5, 6 | produzione | circa 90 min (15 + 14 + 10 + 35 + 16) |
| `qualita` | 2, 7 (scenari) | produzione | circa 40 min (13 + 27, con le prove `--negative` e i 30 semi) |
| `qualita` | Controlli rapidi (1, 1+2, 3, 4, 5, 6, 7), partite «prima», `verify` | qualità | circa 40 min (8 + 7,5 + 7,3 + 1,3 + 1,3 + 1,1 + 1,1 + 1,2 + 7,1, più la lettura dei report) |
| **Totale produzione** | | | circa 130 min |
| **Totale qualità** | | | circa 40 min |
| **Quota qualità** | | | **circa 24 % del tempo**, sotto l'obiettivo del 35 % |

Token: solo quelli della sessione del Team Leader (`/cost`).

Attese del PC con il Team Leader A:
- circa 4 min alle 09:37–09:47;
- circa 4 min alle 10:19–10:28.

Turni M2.4 in `docs/tasks/turni/m2.4.md`: 09:48–10:12, 10:28–10:31, 15:45–15:52.

Banchi completi: nessuno sulla strada, perché le partite sono identiche. Percorso D–E: 30 semi su Linux, grado *normale*, 30/30 (`f8555ac`).

Note sul metodo:
- Le scene della casa sono generate da uno script del Team Leader fuori dal repository e inserite al posto del solo blocco `World/MerchantHouse`. Nel repository vanno le scene, non lo script.
- Per risparmiare la reimportazione la cartella `.godot` è stata copiata tra i worktree.
- Il controllo rapido con i soli scenari di partita dura circa 70 s contro i circa 7 min di `--scenario=playability`: è la ragione principale per cui la quota della qualità è scesa sotto il 35 %.
