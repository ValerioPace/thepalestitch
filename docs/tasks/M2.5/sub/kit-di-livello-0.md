# Briefing M2.5 · passo 0 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.5/kit-di-livello-0` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `d71a64c` (S-4: milestone `af873c3` nel task) |
| Passo dell'ordine | Revisione 1, passo 0 · Casa percorribile dalle guardie (FIX-020) |
| Build e test | 0 avvisi (nel worktree); test unitari nel controllo rapido di `qualita` |
| Verifica di `qualita` | nel rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (strumento Agent non disponibile in questa sessione cloud), nel worktree `/home/claude/wt/m2.5-kit-di-livello-0`.

## Che cosa ho fatto

Cinque `NavigationLink3D` attraversano i varchi da 1 m della casa che l'erosione della mesh chiudeva; i due delle porte li accende `DoorLeaf.Open()`. Un `NavigationObstacle3D`, solo per la mesh, toglie il tratto di solaio a ovest della cima della rampa su cui la guardia tagliava l'angolo e si incastrava. Il gioco del giocatore non cambia (nessun collider nuovo).

| File | Modifica |
|---|---|
| `levels/prologue/thepalestitch_prologue.tscn` | Nodo `World/MerchantHouse/NavLinks` (dopo `Roof`): link `Entrance` (spento), `KitchenDoor`, `Bales`, `StudyDoor` (spento), `ChamberDoor`, ostacolo `StairHeadKeepOff`; `LinkPath` su `World/Door` e su `World/MerchantHouse/First/Study/StudyDoor` |
| `shared/level_kit/DoorLeaf.cs` | `[Export] NodePath LinkPath` facoltativo: in `_Ready` il link segue lo stato della porta (spento se chiusa), in `Open()` si accende, nello stesso passo in cui i collider si spengono (differiti) |
| `dev/HouseGuardScenarios.cs` (nuovo), `dev/Scenarios.cs` (blocco `// M2.5`) | Scenario `house_guard_reachability` |
| Guida §26.14 | Punto 5 nuovo: collegamenti per le guardie e ostacolo solo-mesh; la prova cita lo scenario |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `NavLinks/*` | estremi (coordinate della casa, origine (22; 0; −12)) | `Entrance` (0; 0,5; 4,75)↔(0; 0,5; 3) · `KitchenDoor` (−2,25; 0,5; 1)↔(−0,5; 0,5; 1) · `Bales` (2,5; 0,5; 0,75)↔(2,5; 0,5; −1,5) · `StudyDoor` (0; 3,5; −2,25)↔(0; 3,5; −0,5) · `ChamberDoor` (−2,25; 3,5; −3)↔(−0,25; 3,5; −3) | Mappa delle isole della mesh cotta (scenario temporaneo, sotto); assi dei varchi della pianta di M2.4 |
| `NavLinks/StairHeadKeepOff` | posizione, sagoma, altezza | (2,5; 2,9; −1,75), 1 × 0,5 m (x 24…25, z −14…−13,5 nel mondo), 1 m | Il tratto di solaio a fianco della cima della rampa |

Nessun numero nel C#.

## Mappa della mesh prima del passo (sezione `trap`)

Isole trovate campionando la mesh ogni 0,25 m (scenario temporaneo, non committato): al piano terra la strada, il fondaco con il piede della rampa, il fondaco a nord delle balle, la cucina; al primo piano il corridoio con la cima della rampa, lo studio, la camera; nessuna collegata alle altre se non fondaco–rampa–corridoio. Dopo il passo, al primo piano il tratto x 23,75…25,25, z −14,25…−13,75 non è più nella mesh (ostacolo) e il corridoio resta collegato alla rampa.

## Pianerottolo (punto 3 della revisione)

**Non costruito.** La rampa (`stair_ramp`, 3,6 m in pianta) sbuca a z −14 direttamente nel corridoio, che è già un solaio di 2 m (z −16…−14) davanti alla cima: il pianerottolo c'è già. L'incastro non era davanti alla cima ma **di fianco**: il tratto di solaio a ovest della parte alta della rampa (x 23…25, z −14…−13,5) è a 0,15–0,25 m sopra la rampa, la mesh lo collega alla rampa (gradino sotto `agent_max_climb`) e la guardia diretta a ovest ci andava contro con la capsula. Un link dalla cima al corridoio non impedisce quel taglio (il percorso sceglie la via più corta), un parapetto cambierebbe il percorso del giocatore: ho usato un `NavigationObstacle3D` che agisce **solo sulla mesh** (nessun collider, evitamento spento). È una variante della revisione: la segnalo nei dubbi.

## Test e scenari

`house_guard_reachability` (FIX-020): la guardia della strada, cervello spento, camminata dalla sua locomozione lungo la mesh alla velocità d'indagine (2,4 m/s), dal vicolo (−8,5; 0; −9,5):
- porte chiuse (caricamento normale): non entra mai nella casa;
- sezione `house` (ingresso aperto, studio chiuso): raggiunge il corridoio, non lo studio;
- sezione `trap` (le due porte aperte): fondaco, fondaco tra le balle, cucina, metà della scala, corridoio, studio, camera, tutti entro 50 s (17,8–25,0 s).
Con `--negative` (link spenti dopo il caricamento) 8 controlli su 10 falliscono: lo scenario può fallire.

Controlli del produttore: le stesse mete a 1,5 e 2,4 m/s dalla strada davanti alla porta, tutte raggiunte; la sosta più lunga è di 1,1 s a 1,5 m/s sul fianco della rampa vicino al piede (25,24; 0,81; −11,24), poi la guardia riparte (il caso di M2.9 §7 punto 2, che qui si risolve da solo).

## Righe proposte per il Changelog

### Corretto
- Le guardie attraversano le porte e i varchi della casa del mercante e salgono al primo piano senza incastrarsi in cima alla rampa: collegamenti di navigazione per ogni varco, accesi dalle porte quando si aprono, e un tratto di solaio tolto dalla sola mesh (FIX-020, M2.5).

## Dubbi, scelte lasciate aperte, rischi

1. **Ostacolo solo-mesh invece del pianerottolo o del link** (vedi sopra): variante del punto 3 della revisione, da approvare dal PM.
2. **Accensione dei link a partita in corso:** accendere `Entrance` quando la serratura cede cambia la mappa di navigazione mentre la guardia della strada cammina; l'agente ricalcola il percorso. Le partite di riferimento lo dicono (controllo rapido di `qualita`).
3. `World/Door` non sta sotto `World/MerchantHouse`: la riga `LinkPath` sulla porta d'ingresso è fuori dai «soli nodi sotto `World/MerchantHouse`» della revisione, ma la revisione stessa chiede il `LinkPath` sul `DoorLeaf`.
4. Guida §29.2 (tabella degli scenari): la riga di `house_guard_reachability` non l'ho scritta (la revisione ammette solo §26.14); la propongo per il passo 4.
