# Ordini di lavoro e rapporti

Questa cartella è il **canale** tra il Project Manager (Claude su claude.ai) e il Team Leader (Claude Code sul PC del committente): i due non condividono una sessione, condividono il repository. Le regole del Team Leader sono in [`CLAUDE.md`](../../CLAUDE.md); ruoli e ciclo del task nel [Piano §1](../PLAN.md#1-modello-operativo).

## Struttura

```
docs/tasks/
├── README.md                 questo file
├── _modelli/
│   ├── ORDINE.md             modello dell'ordine di lavoro (PM)
│   └── RAPPORTO.md           modello del rapporto di consegna (Team Leader)
└── M<n>.<k>/                 una cartella per task del Piano (es. M1.6/)
    ├── ORDINE.md             scritto dal Project Manager, approvato dal committente
    └── RAPPORTO.md           scritto dal Team Leader alla consegna
```

## Ciclo

```mermaid
sequenceDiagram
    participant C as Committente
    participant PM as Project Manager
    participant TL as Team Leader
    PM->>C: ORDINE.md in bozza (branch del task)
    C->>PM: approva o corregge
    C->>TL: avvia Claude Code: «esegui docs/tasks/M1.6/ORDINE.md»
    TL->>TL: esegue con i subagenti, verify verde
    TL->>C: RAPPORTO.md + commit sul branch del task
    C->>PM: «verifica M1.6»
    PM->>PM: verifica indipendente, golden Linux, Piano, Backlog, Changelog
    PM->>C: esito + checklist di playtest
    C->>C: playtest e merge nella milestone
```

1. **Ordine.** Il PM crea il branch del task dalla punta della milestone e vi committa `M<n>.<k>/ORDINE.md` dal modello. L'ordine è *Bozza* finché il committente non lo approva; da quel momento è *Approvato* e non cambia più: una correzione è una nuova revisione con data, in fondo all'ordine.
2. **Esecuzione.** Il committente avvia Claude Code nella radice del repository e gli chiede di eseguire l'ordine. Il Team Leader lavora sul branch del task, secondo la modalità indicata (sequenziale o parallela).
3. **Rapporto.** Il Team Leader consegna `M<n>.<k>/RAPPORTO.md` dal modello, sullo stesso branch: stato (*In verifica* o *Bloccato*), criteri verificati, numeri prima e dopo, deviazioni, domande, proposte per i documenti del PM, tempi e costi.
4. **Verifica del PM.** Il PM verifica in modo indipendente (verify su Linux, partite di riferimento Linux, revisione del diff), aggiorna Piano, Backlog, Changelog e nota di ripresa con un suo commit sullo stesso branch, e prepara la checklist di playtest.
5. **Playtest e merge** del committente.

## Chi scrive che cosa

| Documento | Project Manager | Team Leader |
|---|---|---|
| `ORDINE.md`, `_modelli/` | scrive | legge |
| `RAPPORTO.md` | legge | scrive |
| Codice, scene, risorse, test, scenari | rivede | scrive, nel perimetro dell'ordine |
| Technical Guide, Architettura | rivede | aggiorna per il codice che cambia |
| Piano, Backlog, Changelog, Roadmap, Nota di ripresa, Registro degli strumenti, Design | scrive | propone nel rapporto |
| `dev/golden/linux/` | rigenera | — |
| `dev/golden/windows/` | — | rigenera, se l'ordine lo dice |
| `CLAUDE.md`, `.claude/` | propone, il committente approva | legge |
