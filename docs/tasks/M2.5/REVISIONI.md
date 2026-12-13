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
