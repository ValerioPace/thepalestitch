# Ordini di lavoro, briefing e rapporti

Questa cartella è il **canale** tra il Project Manager (Claude su claude.ai) e il Team Leader (Claude Code sul PC del committente) con i suoi subagenti: non condividono una sessione, condividono il repository. Le regole del Team Leader sono in [`CLAUDE.md`](../../CLAUDE.md); ruoli e ciclo del task nel [Piano §1](../PLAN.md#1-modello-operativo); i branch nella [Guida §28.1](../tech/TECHNICAL_GUIDE.md#281-branch).

## Struttura

```
docs/tasks/
├── README.md                 questo file
├── _modelli/
│   ├── ORDINE.md             ordine di lavoro (PM)
│   ├── BRIEFING.md           briefing di un passo (subagente)
│   └── RAPPORTO.md           rapporto di consegna (Team Leader)
└── M<n>.<k>/                 una cartella per task del Piano (es. M1.6/)
    ├── ORDINE.md             PM, sul branch task/…, approvato dal committente
    ├── sub/<agente>-<p>.md   un briefing per passo, sul suo branch sub/…
    └── RAPPORTO.md           Team Leader, sul branch sub/m<n>.<k>/team-leader
```

## Branch

```
main ← develop ← feature/<nome> ← milestone/m<n>-<nome> ← task/m<n>.<k>-<nome> ← sub/m<n>.<k>/<agente>-<p>
       committente               committente e PM         Team Leader (D-29)       subagente (nel suo worktree)
```

| Branch | Chi ci scrive | Chi fa il merge, e dove |
|---|---|---|
| `sub/m<n>.<k>/<agente>-<p>` | un subagente, nel suo worktree (`.claude/worktrees/`), che ne fa il push | il Team Leader, nel task, dopo la verifica di `qualita` |
| `sub/m<n>.<k>/team-leader` | il Team Leader: solo il rapporto | il Team Leader, nel task, per ultimo |
| `task/m<n>.<k>-<nome>` | il PM: creazione e ordine; il Team Leader: merge dei `sub/…` (`pull --ff-only`, `merge --no-ff`, push), D-29 | il PM, nella milestone, quando il task è completo e verificabile |
| `milestone/m<n>-<nome>` | committente e PM | **il committente**, nella feature (`develop` solo lui) |
| `feature/<nome>`, `develop`, `main` | — | **solo il committente** |

## Sincronizzazione tra le corsie

È aperta una sola milestone di codice alla volta: il PM crea il suo branch quando la precedente è chiusa o mergiabile, e le modifiche fondamentali si propagano solo in avanti ([ciclo di vita delle milestone](../MILESTONES.md)).

Con più Team Leader in parallelo (D-30) la milestone è il punto unico di sincronizzazione (committente, 8 dicembre 2026). Il PM e il committente scrivono sulla milestone [`STATO.md`](STATO.md): task aperti con corsia e Team Leader, **ordini di sincronizzazione** (per esempio «unisci la milestone nel tuo task») e **ordini di chiusura**. Ogni Team Leader lo legge dalla milestone remota all'avvio e all'inizio di ogni passo, esegue gli ordini rivolti al suo task e conferma nel rapporto. Le revisioni di un ordine già in esecuzione arrivano in `M<n>.<k>/REVISIONI.md`. I turni del PC stanno in `turni/<task>.md`, uno per task, ciascuno scritto solo dal suo Team Leader sul suo task e letto dagli altri dai branch remoti.

## Ciclo

```mermaid
sequenceDiagram
    participant C as Committente
    participant PM as Project Manager
    participant TL as Team Leader
    participant SA as Subagenti
    PM->>C: task/… con ORDINE.md in bozza
    C->>PM: approva o corregge
    C->>TL: avvia Claude Code: «esegui docs/tasks/M1.6/ORDINE.md»
    TL->>SA: un passo ciascuno, nel proprio worktree
    SA->>SA: modifica, test, briefing, push di sub/…
    TL->>SA: qualita verifica ogni sub/…
    TL->>TL: merge --no-ff dei sub/… nel task, push del task (D-29)
    TL->>C: RAPPORTO.md su sub/…/team-leader: «M1.6 in verifica»
    C->>PM: «rivedi M1.6»
    PM->>PM: revisione del task integrato, verify Linux, Changelog dai briefing
    PM->>C: esito; osservazioni critiche al Team Leader
    PM->>PM: merge del task nella milestone
```

1. **Ordine.** Il PM crea `task/m<n>.<k>-<nome>` dalla punta della milestone e vi committa `M<n>.<k>/ORDINE.md` dal modello. L'ordine è *Bozza* finché il committente non lo approva; da quel momento è *Approvato* e non cambia più: una correzione è una nuova revisione con data, in fondo all'ordine.
2. **Esecuzione.** Il committente avvia Claude Code nella radice del repository e gli chiede di eseguire l'ordine. Il Team Leader porta la sua cartella sul task e affida i passi ai subagenti: ognuno lavora nel suo worktree, che parte dalla punta del task (o dal branch del passo precedente, in sequenziale), e consegna il suo branch `sub/…` con il briefing.
3. **Verifica dei passi.** `qualita` verifica ogni branch `sub/…` nel proprio worktree; nessuno verifica il proprio lavoro.
4. **Merge nel task e rapporto (D-29, 8 dicembre 2026).** Il Team Leader aggiorna il task (`git pull --ff-only`), vi unisce i `sub/…` verificati nell'ordine dei passi (`git merge --no-ff origin/sub/…`) e ne fa il push. Consegna `M<n>.<k>/RAPPORTO.md` sul branch `sub/m<n>.<k>/team-leader`, unito per ultimo: stato (*In verifica* o *Bloccato*), branch uniti nell'ordine e punta del task che ne risulta, criteri, numeri prima e dopo, deviazioni, domande, tempi e costi.
5. **Revisione del PM.** Il PM rivede il task integrato, ogni branch `sub/…` e il suo briefing, rilancia quando serve il `verify` sul task integrato (`bash tools/setup-cloud.sh --verify`, partite di riferimento Linux), consolida nel Changelog le righe dei briefing dopo averle controllate, aggiorna Piano, Backlog e nota di ripresa. Le osservazioni critiche tornano al Team Leader: quelle **urgenti** con un nuovo passo dello stesso task, le altre in un backlog concordato con il committente.
6. **Chiusura.** Un task è completo quando tutti i suoi passi sono uniti e il task integrato è verde; il PM lo unisce alla milestone. Una milestone è completa quando lo sono tutti i suoi task; il merge nella feature o in `develop` lo fa il committente.

## Chi scrive che cosa

| Documento | Project Manager | Team Leader | Subagenti |
|---|---|---|---|
| `ORDINE.md`, `_modelli/` | scrive | legge | leggono |
| `sub/<agente>-<p>.md` (briefing) | rivede | — | scrivono |
| `RAPPORTO.md` | legge | scrive | — |
| Codice, scene, risorse, test, scenari | rivede | — | scrivono, nel perimetro del passo |
| Technical Guide, Architettura | rivede | — | aggiornano per il codice che cambia |
| Changelog | consolida dai briefing | — | propongono le righe nel briefing |
| Piano, Backlog, Roadmap, Nota di ripresa, Registro degli strumenti, Design | scrive | propone nel rapporto | — |
| `dev/golden/linux/` | rigenera | — | — |
| `dev/golden/windows/` | — | — | `qualita`, se l'ordine lo dice |
| `CLAUDE.md`, `.claude/` | propone, il committente approva | legge | leggono |

## Partite automatiche e gameplay

I task di gameplay primario si sviluppano con i Team Leader. Il PM rivede **su richiesta** le partite automatiche che i Team Leader gli forniscono (banco, scenari, rapporti delle partite) e manda le sue osservazioni critiche se ce ne sono: le urgenti si eseguono subito, le altre vanno in un backlog da concordare con il committente.
