# Stato della milestone e ordini di sincronizzazione

Questo file vive **solo sulla milestone** e lo scrivono solo il Project Manager e il committente. È il punto unico da cui ogni Team Leader, in ogni worktree, preleva lo stato della milestone, gli ordini di sincronizzazione e gli ordini di chiusura (principio del committente, 8 dicembre 2026: ognuno si occupa della sua corsia, conosce l'esistenza degli altri e lo stato della milestone).

Si legge sempre dalla milestone remota, mai dalla copia del proprio task, che può essere vecchia:

```bash
git fetch origin
git show origin/milestone/m1-fondamenta-modulari:docs/tasks/STATO.md
```

## 1. Milestone M1 · Fondamenta modulari

| Task | Corsia | Team Leader | Branch | Stato | Note |
|---|---|---|---|---|---|
| M1.1–M1.5 | — | — | uniti | Chiusi | 28 novembre 2026 |
| M1.6 | Gameplay | A | `task/m1.6-allerta-e-ronda-estesa` | **Chiuso**, unito nella milestone l'8 dicembre 2026 | Il branch resta come storia; non ci si scrive più |
| M1.7 | Gameplay | A (ripresa in sessione cloud autonoma) | `task/m1.7-due-guardie-e-sentinella` | **Chiuso**, unito nella milestone il 12 dicembre 2026 (`c96c238`); playtest del committente alla chiusura di M1 | Il branch resta come storia; non ci si scrive più. Rapporto in `docs/tasks/M1.7/RAPPORTO.md` |
| M1.8 | Livelli e contenuti | B | `task/m1.8-kit-di-livello` | **Chiuso**, unito nella milestone il 12 dicembre 2026 (`b800039`); playtest del committente alla chiusura di M1 | Il branch resta come storia; non ci si scrive più. Il Team Leader B è libero fino all'apertura di M2 |
| M2.1 | Resa | C | — | Passato a M2 (vedi lo `STATO.md` di M2) | Ordine approvato in `docs/tasks/M2.1/ORDINE.md`; parte quando M2 si apre |

Task aperti: **nessuno**. **M1 è mergiabile e in chiusura** (13 dicembre 2026). **La milestone di codice aperta è M2** (`milestone/m2-prologo-completo`, nata da questa punta il 13 dicembre): stato, ordini di sincronizzazione e turni si leggono da lì (`git show origin/milestone/m2-prologo-completo:docs/tasks/STATO.md`). Su questa milestone si scrive solo per la chiusura e per le correzioni che emergono dal playtest, poi portate in M2 (ciclo di vita §6).

Cancello di chiusura di M1 (ciclo di vita §4), che cosa manca:
1. **Playtest del committente** di M1.7 e M1.8 sulla punta della milestone (checklist nei rapporti; da non saltare: menu → prologo → cattura → menu più volte su Windows, FIX-018).
2. **Partite di riferimento Linux dei cortili** (`group_*`): oggi solo Windows; le rigenera il PM con `--update-golden` nel clone Linux.
3. **Prospetto per gli investitori** aggiornato (M1.6–M1.8, D-29…D-38).
4. **Tag `m1-chiusa`** del PM e rilascio `0.3.0` del committente; tolti i file temporanei (`docs/tasks/M1.8/REVISIONI.md`, già riportata nell'ordine).

Criteri d'uscita della Roadmap §4, misurati: partite di riferimento identiche prima e dopo i rifacimenti (prologo identico su Windows e Linux da M1.1 a M1.8); due guardie nello stesso livello che si passano l'allarme (M1.7, A4–A6); seconda variante solo con dati (`sentry.tres`, A7); test d'architettura verdi (406 test).

**Incidente del GC e ADR-022 (12 dicembre 2026, sera).** La verifica finale di M1.7 ha trovato un crash fatale di Godot .NET (`gchandle.is_released()`, guardia senza archetipo): corsa tra il GC di .NET e la cache delle risorse su risorse C# ricaricate, latente almeno dalla base di M1.7. Il committente ha approvato due protezioni, ora nella milestone: `SceneRouter.ChangeScene`, unica porta per i cambi di scena, svuota la coda dei finalizzatori prima di caricare; archetipi, profili e `DifficultyDef` restano residenti per tutto il gioco (`Core.ResidentResources`). Regole per tutti i task: **ADR-022** e Architettura §13.11 (nessun `Dispose` su ciò che non si possiede, nessun globale che tiene oggetti di scena, nessun `ChangeSceneToFile`/`ChangeSceneToPacked` fuori dal router, una risorsa globale nuova chiama `ResidentResources.Keep(this)`); test `Scene_changes_go_through_the_router_only` e scenario `scene_reload_survives_gc` nel `verify`. ADR-021 resta la scena visiva separata di M1.8.

**Verifica complessiva del PM (12 dicembre 2026, sera) · solo informazione.** Le valutazioni del PM su design, rendering, codice, piano e ordini sono in [`docs/VERIFICA-2026-12-12.md`](../VERIFICA-2026-12-12.md) sulla milestone; si leggono senza unire nulla: `git show origin/milestone/m1-fondamenta-modulari:docs/VERIFICA-2026-12-12.md`. **Nessun ordine è cambiato e questo non è un ordine di sincronizzazione**: M1.7 e M1.8 proseguono come sono, e nessun rilievo si corregge di propria iniziativa. Le modifiche proposte (§5 del rapporto) valgono solo quando il committente le approva e arrivano come revisione dell'ordine o come ordine nuovo. Per i task in corso il rapporto propone una sola cosa, non ancora approvata: nel passo 5 di M1.7 riportare anche le allocazioni di memoria. Chi nel proprio lavoro trova un fatto che conferma o smentisce un rilievo lo scrive nel briefing.

## 2. Ordini di sincronizzazione

Ogni ordine ha un numero, un destinatario e un modo di confermarlo. Il Team Leader li esegue **all'inizio di ogni passo** (e comunque prima di unire passi nel task), nell'ordine, e conferma nel rapporto, con l'hash del merge.

| # | Data | Per | Che cosa fare | Conferma |
|---|---|---|---|---|
| S-1 | 8 dic 2026, sera | Team Leader B (M1.8) | Unire la milestone nel task: `git merge --no-ff origin/milestone/m1-fondamenta-modulari`, poi push del task. Porta M1.6 chiuso (sblocca il passo 8), il nuovo `CLAUDE.md` §3, questo file, i turni e `docs/tasks/M1.8/REVISIONI.md`. Conflitto atteso al più in `dev/Scenarios.cs` (blocchi `// M1.x`): tenere entrambi i blocchi | **Eseguito** l'8 dicembre (`402b91d`) |
| S-2 | 8 dic 2026, sera | Team Leader A (M1.7) | Avviare M1.7 da `task/m1.7-due-guardie-e-sentinella`, che nasce già dalla milestone con M1.6 | Rapporto del passo 1 |
| S-4 | 12 dic 2026 | Team Leader C (M2.1) | **Annullato** lo stesso giorno: M2.1 non parte finché M1 non è chiusa. Non scrivere su `task/m2.1-lookdev-procedurale` | — |
| S-3 | 12 dic 2026 | Team Leader B (M1.8) | Riprendere da dove si è fermato: verifica indipendente del passo 6 da parte di `qualita`, poi passi 7, 8 (sbloccato: M1.6 è nella milestone), 9. Turni del PC con `docs/tasks/turni/m1.8.md`, non più `PC.md` | Rapporto del task |
| S-5 | 12 dic 2026, pomeriggio | Team Leader A (M1.7) | **Nuove regole di verifica (D-37).** Unire la milestone nel task (`git merge --no-ff origin/milestone/m1-fondamenta-modulari` in Bash, poi push del task): porta `CLAUDE.md` §3 e §5, `.claude/agents/qualita.md` e i modelli aggiornati. Dal passo successivo al merge valgono, e **prevalgono sull'ordine** dove l'ordine chiede di più: controllo rapido a ogni passo (§5.1), `verify` completo solo sul task integrato (§5.2), banco in due tempi (§5.3), Opus solo per la verifica indipendente finale (§5.4), tempi divisi tra produzione e qualità (§5.5). Restano come nell'ordine: lo **scenario di carico** con 12 attori (con gli altri registri chiusi) e il banco a 50 semi del prologo nella verifica finale. Il «prima» del banco del prologo si prende dal registro del §5, se `qualita-1B` non l'ha già misurato | Hash del merge nel rapporto o nel prossimo briefing |
| S-6 | 12 dic 2026, pomeriggio | Team Leader B (M1.8) | **Nuove regole di verifica (D-37).** Come S-5: unire la milestone nel task e applicare `CLAUDE.md` §5 dal passo successivo. Per il passo 7 basta il controllo rapido (partite di riferimento identiche, `SceneSeparationTests`, `scenes_load`, `prologue_reachability`, `prologue_is_wired_with_the_kit`). Il passo 8 (FIX-007) è un cambio di partite entro ±5 punti: banco a 30 semi sugli stessi semi del registro, esteso a 50 nella zona grigia, e **50 semi nella verifica finale** del task, perché cambia le partite | Hash del merge nel rapporto o nel prossimo briefing |

| S-7 | 12 dic 2026, sera | Team Leader A (M1.7) | **M1.8 è nella milestone** (`b800039`). Unire la milestone nel task (`git merge --no-ff origin/milestone/m1-fondamenta-modulari` in Bash, poi push), **dopo** la fine dello scenario di carico del passo 5 e prima del passo successivo o del `verify` finale. Porta il kit di livello, la scena visiva separata del prologo e FIX-007; le partite del prologo **non cambiano** (identiche su Windows e Linux). Conflitto atteso al più in `dev/Scenarios.cs` (blocchi `// M1.x`): tenere entrambi i blocchi. Il `verify` finale di M1.7 si fa sulla punta che contiene questo merge | Hash del merge nel rapporto |

Il comando `git merge --no-ff origin/milestone/…` in Bash non è ancora nella lista dei permessi di `.claude/settings.json`: Claude Code chiede conferma al committente. In PowerShell `git merge` è negato: si usa Bash.

## 3. Ordini di chiusura

Un task si chiude quando il PM lo unisce nella milestone; da quel momento il suo branch non riceve più commit e il Team Leader passa all'ordine successivo della sua corsia.

| Task | Chiuso il | Merge nella milestone |
|---|---|---|
| M1.6 | 8 dicembre 2026 | `7c12100` |
| M1.8 | 12 dicembre 2026 | `b800039` (verify Linux verde sul merge: 325 test, 182 controlli, partite Linux identiche) |
| M1.7 | 12 dicembre 2026 | `c96c238` (verifica finale `qualita-6` ACCETTABILE su `f9e9466`: due verify verdi, 406 test, 257 controlli) |

## 4. Turni del PC

Banchi a 50 semi, `verify` completi e scenari di carico non girano mai insieme. Ogni corsia tiene il suo registro **sul proprio task**, in `docs/tasks/turni/<task>.md` (`m1.7.md`, `m1.8.md`, `m2.1.md`), e ne fa il push. Prima di avviare un lavoro pesante il Team Leader:

1. `git fetch origin` e legge questo file dalla milestone per sapere quali task sono aperti;
2. legge l'ultima riga di ogni altro registro dal **task remoto** dell'altro: `git show origin/task/m1.7-due-guardie-e-sentinella:docs/tasks/turni/m1.7.md`;
3. se l'ultima riga dell'altro ha la fine vuota, aspetta e riprova; altrimenti aggiunge la propria riga (chi, cosa, inizio), la committa **direttamente sul proprio task** e ne fa il push;
4. a lavoro finito compila la fine, committa e fa il push.

`docs/tasks/PC.md` è stato tolto alla chiusura di M1.8 (12 dicembre 2026): valgono solo i registri in `turni/`.

Lo scenario di carico di M1.7 richiede che gli altri registri restino chiusi per tutta la sua durata. Ogni registro tocca solo il proprio file: al merge nella milestone non ci sono conflitti.

Dal 12 dicembre 2026 (D-37) il turno serve per il `verify` completo, i banchi a 30 o 50 semi, gli scenari di carico e i controlli rapidi oltre i 5 minuti ([CLAUDE.md §5](../../CLAUDE.md)).

## 5. Registro del banco

L'ultima misura completa del banco valida per la punta di gameplay della milestone. Un task il cui «prima» coincide con questa punta (nessun cambio di partite da allora) **non** rimisura: cita la riga. Lo aggiorna il PM a ogni merge che cambia le partite, dai rapporti.

| Punta di gameplay | Misurato su | Semi | Grado | Riferimento | Negligenti | Fonte |
|---|---|---|---|---|---|---|
| M1.8 unito (`b800039`; misura su `bd24c50`, stesso codice) | PC del committente (TL B) | 50 | *normale*, prologo | 92 % (46/50, media 55,8 s) | 0/50 · 0/50 · 0/50 | Rapporto M1.8 §10 |

| M1.7 unito (`c96c238`; misura su `f9e9466`) | Linux cloud (verifica finale) | 50 | *normale*, prologo | 92 % (46/50, media 55,8 s) | 0/50 · 0/50 · 0/50 | Rapporto M1.7 §3 |
| M1.7 unito (`c96c238`; misura su `f9e9466`) | Linux cloud (verifica finale) | 50 | *normale*, cortile `GroupYard` | 98 % (49/50, media 92,1 s) | 0/50 · 0/50 | Rapporto M1.7 §3 |

Né FIX-007 né M1.7 hanno cambiato le partite del prologo: la punta di gameplay del prologo è la stessa di M1.6 chiuso (`7c12100`, 92 %, 0 %), ora confermata su Windows e su Linux. Il cortile ha il suo primo riferimento a 50 semi. Prossimo cambio atteso: M2.5 (la trappola).
