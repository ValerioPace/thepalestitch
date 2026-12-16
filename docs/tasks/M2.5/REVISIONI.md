# Revisioni dell'ordine M2.5 in corso

Prevalgono sull'ordine (`CLAUDE.md` §1).

## Revisione 1 · 13 dicembre 2026 · arbitrato del PM sul blocco B-1 (casa non percorribile dalle guardie, FIX-020)

**Problema** (rapporto Bloccato di M2.5, `3b4b3ec`): la mesh di navigazione del prologo ha `agent_radius` 0,5 ed è cotta all'avvio con le porte chiuse; nessun varco da 1 m della casa è percorribile, e in cima alla rampa la guardia diretta a ovest si incastra contro lo spigolo del solaio.

**Scelta del PM (opzione d, più un pianerottolo come in a):** si correggono **solo i nodi della casa**, senza toccare `agent_radius` (cambierebbe la strada) né il momento della cottura in `LevelAttempt`.

**Passo 0 · Casa percorribile dalle guardie** (prima del passo 1; produzione `kit-di-livello`, verifica `qualita`; branch `sub/m2.5/kit-di-livello-0`). Eccezione dichiarata al perimetro del §5 per questo solo passo:
1. un `NavigationLink3D` bidirezionale per ogni varco e porta della casa (strada → fondaco, fondaco → cucina, fondaco tra le balle, corridoio → studio, corridoio → camera e gli altri della pianta), con gli estremi sulle due regioni della mesh già cotta, nella **scena di gioco** sotto `World/MerchantHouse/NavLinks` (ADR-021);
2. `DoorLeaf` (`shared/level_kit/DoorLeaf.cs`) riceve un `[Export] NodePath LinkPath` facoltativo: il link della porta nasce disattivato se la porta è chiusa e si attiva quando la porta si apre (stesso passo fisico della rimozione dei collider); i varchi senza porta hanno il link sempre attivo;
3. in cima alla rampa un **pianerottolo** di almeno 1 × 1 m sulla griglia di D-24 (solaio o modulo `floor`), oppure, se la pianta non lo permette, un `NavigationLink3D` dalla cima della rampa al corridoio; niente parapetti che cambino il percorso del giocatore;
4. scenario `house_guard_reachability`: una guardia di prova raggiunge dal vicolo ogni stanza della casa (fondaco, cucina, scala, corridoio, studio, camera) con le porte aperte, ed è fermata dalle porte chiuse; con `--negative` fallisce. Rientra nel controllo rapido del passo.

**Partite:** strada, cortile e `interior_reference` **identiche seme per seme** (nel prologo in graybox non ci sono guardie nella casa). Se cambiano, ci si ferma.

**File ammessi nel passo 0:** `levels/prologue/thepalestitch_prologue.tscn` (solo nodi sotto `World/MerchantHouse`), `levels/prologue/prologue_visual.tscn` solo se serve il blocco grigio del pianerottolo, `shared/level_kit/DoorLeaf.cs`, `dev/` (scenario e registrazione nel blocco M2.5 di `dev/Scenarios.cs`), test, Guida §26.14 (ricetta della stanza: links e pianerottolo). `LevelAttempt.cs` resta intoccato.

**Coordinamento:** M2.10 (Team Leader B) aggiunge nodi `Audio` in fondo alla stessa scena: nessuna sovrapposizione di righe attesa; il PM risolve i conflitti al merge. Il resto dell'ordine M2.5 non cambia; la stima sale di ½ giornata.

## Revisione 2 · 16 dicembre 2026 · scelta del committente sul blocco B-2 (D-09 di F: il negligente che corre riesce 50/50)

**Problema** (rapporto Bloccato `5982316`): le guardie impiegano circa 18 s a salire, la fuga dall'abbaino circa 2 s; chi esce subito passa sempre e F non mette alla prova nulla. Inoltre i 50 semi di F danno la stessa partita: il banco misura una partita sola.

**Scelta del committente (16 dicembre 2026): l'imposta dell'abbaino si forza.** Aprire l'imposta non è più istantaneo: è un'**azione tenuta e rumorosa**, come la serratura della strada. Le guardie che entrano la sentono e salgono a cercare da dove viene il rumore.

**Passo 6 · Imposta da forzare** (dopo il passo 5 già pushato; produzione `kit-di-livello`, verifica `qualita`; branch `sub/m2.5/kit-di-livello-6`):
1. l'imposta dell'abbaino (`DoorLeaf` della camera) si apre con un'interazione tenuta (riusare il meccanismo di `LockInteraction` o un componente gemello nel kit, senza duplicare la logica: decide il Team Leader e lo dichiara); durata proposta **5 s a *normale*, 6 s a *principiante*, 4 s a *difficile*** come numeri di dati (difficoltà o export della scena, G4, nessun default nel C#); interromperla non azzera il progresso oltre il 50 %;
2. durante la forzatura, un rumore `Tool` sul `NoiseBus` a intervalli regolari (proposta: ogni 1 s, raggio che arriva alla scala dal piano terra), avanzato nel passo fisico (FIX-007), mascherato dalla campana come ogni altro rumore;
3. le guardie della trappola, sentendolo, cercano verso il punto del rumore con il comportamento esistente (nessun nuovo stato del cervello);
4. le partite della strada e della casa fino a E restano identiche; cambiano solo quelle di F.

**Passo 5 da riallineare** (stesso branch `sub/m2.5/qualita-5` portato sopra il passo 6, oppure `sub/m2.5/qualita-7`):
- percorsi di F: **riferimento** che forza l'imposta quando le guardie sono lontane o nel fondaco e si nasconde se salgono; **negligente che corre** (forza subito appena entrano le guardie); **negligente che resta** nello studio; eventualmente **negligente che forza con la guardia in vista**;
- **varietà tra i semi:** se i semi di F danno partite identiche, il banco non misura nulla. Il Team Leader verifica da dove dovrebbe venire la casualità (sguardi e scelte di caccia da `Actor.Random`, tempo d'ingresso con una variazione dai dati) e la riporta; se manca, lo dichiara nel rapporto come blocco, senza inventarla;
- D-09 su F a 50 semi: riferimento ≥ 80 %, negligenti ≤ 10 %; misure intermedie a 30 semi appaiati;
- partite Linux di F e di `interior_reference` in un commit separato, da esaminare dal PM.

**Deviazione del passo 0 approvata dal PM:** in cima alla rampa l'ostacolo di sola navigazione al posto del pianerottolo o del link, perché la rampa sbuca già sul solaio.

**Fuori da M2.5:** l'instabilità di `section_start_is_deterministic` (M2.6) sotto carico va nel Backlog come difetto; non si tocca qui.

## Revisione 3 · 16 dicembre 2026 · scelta del committente sul blocco B-3 (negligente che corre ancora 50/50, semi senza varietà)

**Scelta del committente: guardie vicine e varietà dal seme.** Restano l'imposta da forzare (5 · 6 · 4 s per grado) e il raggio del rumore a **20 m** (approvato: 251 m avrebbero portato il rumore in strada).

**Passo 8 · Guardie vicine** (`kit-di-livello`, `sub/m2.5/kit-di-livello-8`, dopo il passo 7): solo dati di scena. Le guardie della trappola entrano dal **piede della scala** (o dal fondaco a ridosso della scala) e la loro **prima meta di caccia è al primo piano** (corridoio o pianerottolo), così arrivano di sopra in 5–8 s dall'ingresso; poi cercano con il comportamento esistente. Il tempo d'ingresso scritto (20 s a *normale*, ×`ScriptedGraceScale`) resta.

**Passo 9 · Varietà dal seme** (`gameplay-ia` per la parte del cervello, `kit-di-livello` per l'ingresso; branch `sub/m2.5/<agente>-9`): solo per le guardie della trappola, mai per la ronda della strada (le partite della strada restano identiche):
- ritardo d'ingresso per guardia, da 0 a 3 s, estratto da `RunSeed`/`Actor.Random` della guardia (numero nei dati della scena o della difficoltà, G4);
- a parità tra nascondigli candidati nella caccia, scelta dal generatore della guardia invece che dall'ordine fisso; se questo tocca il cervello comune, un'opzione dell'archetipo o della scena accesa solo nella trappola, spenta per default.
Prova: sui 50 semi di F almeno 10 storie distinte (tempi d'arrivo al primo piano o ordine delle stanze), riportate nel rapporto.

**Banco** (passo 7 riallineato): riferimento ≥ 80 % e negligenti ≤ 10 % su F a 50 semi; se il riferimento scende sotto l'80 % il Team Leader lo riscrive (attesa nascosto finché le guardie non scendono o passano oltre, poi forzare); se D-09 non rientra con questi soli dati, ci si ferma e si riporta la misura, senza cambiare altri numeri.

## Revisione 4 · 16 dicembre 2026 · scelta del committente sul blocco B-4: F come scena di tensione, la prova vera dopo

**Scelta del committente: chiudere ora e rifare dopo** («chiudere in fretta il gameplay del prologo e tornarci per iterazioni»). In M2.5 il momento F è una **scena di tensione**: le guardie entrano, la campana batte, l'imposta si forza in 5 s con rumore; la mossa giusta è uscire in fretta.

**Banco di F, ridefinito:**
- **riferimento:** il percorso che forza l'imposta appena può (oggi «negligente che corre»), deve riuscire ≥ 80 % su 50 semi;
- **negligenti:** chi resta nello studio, e chi forza con una guardia in vista nella stanza (se il secondo non si può scrivere senza logica nuova, basta il primo), ≤ 10 %;
- il vecchio riferimento prudente si toglie dal banco (resta, se utile, come scenario informativo non giudicato).

**Si tengono** i passi 6–9 già uniti nel task: imposta da forzare, guardie al piede della scala, ritardo d'ingresso dal seme, parità entro **1,5 m** tra nascondigli sciolte dal seme (tolleranza approvata dal PM), archetipo `trap_watchman.tres`. Strada e cortile identici.

**Passo 10** (`qualita`, `sub/m2.5/qualita-10`): banco di F ridefinito come sopra, partite Linux di F e di `interior_reference` in un commit separato da esaminare dal PM, verify completo, rapporto *In verifica*.

**Backlog (PM):** voce nuova «La trappola F come prova vera» con le opzioni B-3/B-4 del rapporto (prima meta indicata dalla scena, rumore della forzatura che chiama tutta la casa, ronda del primo piano a fine caccia, forzatura più lunga), da riprendere in un'iterazione del prologo.
