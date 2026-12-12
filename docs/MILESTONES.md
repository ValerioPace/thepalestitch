# The Pale Stitch — Ciclo di vita delle milestone

| | |
|---|---|
| Stato | **Approvato** dal committente il 12 dicembre 2026, con le scelte del §9 |
| Documenti collegati | [Roadmap](ROADMAP.md) · [Piano](PLAN.md) · [STATO](tasks/STATO.md) · [Guida §28](tech/TECHNICAL_GUIDE.md) · [`CLAUDE.md`](../CLAUDE.md) |

Una milestone è una **fase del gioco** con un criterio di uscita: si apre, si lavora, si chiude, e solo allora comincia la successiva. Questo documento dice quando e da chi si aprono e si chiudono i branch delle milestone, che cosa si può preparare prima, e come si propagano le modifiche fondamentali quando una milestone chiusa va riaperta.

## 1. Principi (committente, 12 dicembre 2026)

1. La milestone successiva si apre **solo quando la precedente è completa o mergiabile**. Aprirne una su una base parziale porta rework o sincronizzazioni complesse.
2. Il branch della milestone lo crea **sempre il PM**, e ci aggancia i task.
3. Una milestone chiusa **si può riaprire**, ma nel rispetto delle fasi del gioco.
4. Una modifica fondamentale (architettura, algoritmi, schemi) fatta in una milestone **va propagata** a tutte quelle che vengono dopo.

## 2. Stati di una milestone

```mermaid
stateDiagram-v2
    [*] --> Pianificata
    Pianificata --> Aperta: cancello di apertura (§3)
    Aperta --> InChiusura: tutti i task consegnati
    InChiusura --> Aperta: correzioni
    InChiusura --> Chiusa: cancello di chiusura (§4)
    Chiusa --> Riaperta: modifica necessaria (§6)
    Riaperta --> Chiusa: task di riapertura chiuso e propagato
```

| Stato | Branch | Che cosa si fa | Chi |
|---|---|---|---|
| **Pianificata** | nessuno | Pre-produzione (§5): design, trattamenti, bibbie, decisioni, ordini scritti e approvati. Nessun codice | PM e committente |
| **Aperta** | `milestone/m<n>-<nome>` dalla punta della precedente **chiusa** | Task in corsie parallele (D-30), ognuno sul suo `task/m<n>.<k>-…` | PM crea milestone e task; Team Leader eseguono |
| **In chiusura** | invariato | Nessun task nuovo. Si chiudono quelli consegnati: verify Linux, playtest, criteri di uscita della Roadmap §4 | PM e committente |
| **Chiusa** | invariato, più un tag | Il PM la marca con il tag `m<n>-chiusa`; il committente la unisce in feature, `develop` e il rilascio | PM (tag), committente (merge e rilascio) |
| **Riaperta** | invariato | Un solo task di riapertura `task/m<n>.<k>-…` per la modifica, poi propagazione (§6) e nuova chiusura | PM, un Team Leader |

**Una sola milestone di codice aperta alla volta.** Il parallelismo sta dentro la milestone, **sui task, quando possibile** (corsie e Team Leader, D-30), non tra milestone. L'unica eccezione è una milestone chiusa riaperta per una modifica che va propagata in avanti.

## 3. Cancello di apertura

Il PM propone l'apertura di M<n+1>, il committente la approva, quando M<n> è:

- **Chiusa**, oppure
- **Mergiabile**: tutti i suoi task sono *Chiusi*, oppure *In verifica* con verify Linux verde e il solo playtest da fare; nessun task *Bloccato*; criteri di uscita misurati; nessuna modifica fondamentale in sospeso.

All'apertura, nello stesso commit di governo: branch della milestone dalla punta della precedente, branch dei primi task, `STATO.md` della nuova milestone (il file si sposta con la cabina di regia), ordini con lo stato *In esecuzione*.

## 4. Cancello di chiusura

- Tutti i task *Chiusi* e uniti nella milestone dal PM.
- Verify Linux verde sulla punta della milestone; partite di riferimento coerenti su Linux e Windows.
- Criteri di uscita della Roadmap §4 verificati e scritti nel Piano.
- Playtest del committente sulla punta della milestone.
- Documenti allineati: Piano, Backlog, Changelog, nota di ripresa, prospetto per gli investitori.
- Il PM pone il tag `m<n>-chiusa`, toglie i file temporanei (per esempio `docs/tasks/PC.md`, le `REVISIONI.md` riportate negli ordini) e propone l'apertura della successiva.

## 5. Prima dell'apertura: la pre-produzione

Mentre M<n> è aperta, per M<n+1> si può preparare tutto ciò che **non è codice**:

- documenti di design, trattamenti, bibbie, mappe e storyboard;
- decisioni del committente;
- ordini di lavoro scritti e approvati, salvati nel Project e nel repository sulla milestone aperta, in `docs/tasks/M<n+1>.<k>/ORDINE.md` con lo stato *Approvato, in attesa dell'apertura di M<n+1>*.

All'apertura gli ordini sono pronti e i Team Leader partono senza attesa. Se un ordine dipende da un risultato di M<n> che è cambiato, il PM lo rivede prima di creare il task.

## 6. Modifiche fondamentali e propagazione

**Che cosa è fondamentale.** Una modifica che cambia ciò su cui altro codice o altre milestone si appoggiano: contratti e interfacce (`IPerceivable`, `GameEvents`, `NoiseBus`, kit di livello), regole in `shared/rules/`, numeri degli archetipi e delle difficoltà, struttura dei moduli e regole d'architettura, formato delle partite di riferimento e dei salvataggi, convenzioni (scena di gioco e scena visiva, griglia).

**Dove si fa.** Nella milestone **più bassa** che ne ha bisogno, secondo le fasi del gioco:

- se quella milestone è aperta, è un task come gli altri;
- se è chiusa, il PM la **riapre** con un task di riapertura, con un ordine che dichiara la modifica, le milestone a valle toccate e il piano di propagazione.

**Come si propaga.** Sempre **in avanti**, mai all'indietro:

1. il task di riapertura si chiude e il PM lo unisce nella milestone riaperta;
2. il PM unisce la milestone riaperta in quella successiva (`git merge --no-ff milestone/m<n>` dentro `milestone/m<n+1>`) e così via fino a quella aperta;
3. ogni task aperto della milestone corrente riceve un ordine di sincronizzazione in `STATO.md` e unisce la milestone nel task;
4. verify Linux a ogni passo della catena; partite di riferimento rigenerate solo dove la modifica cambia il gameplay, dichiarate nel registro.

Ogni modifica fondamentale ha un ADR e una riga nel registro delle propagazioni (§7). Una correzione locale a una milestone già chiusa (un difetto che non tocca contratti) segue lo stesso percorso, ma senza ADR.

**Perché in avanti.** Le milestone seguono le fasi del gioco: ciò che sta sotto deve valere per ciò che sta sopra. Correggere sopra e riportare sotto con cherry-pick produrrebbe storie divergenti e partite di riferimento non confrontabili.

## 7. Registro

`STATO.md` della milestone aperta ha due tabelle in più:

| Milestone | Stato | Aperta il | Chiusa il | Tag |
|---|---|---|---|---|

| Data | Modifica fondamentale | Milestone di origine | Propagata a | ADR |
|---|---|---|---|---|

## 8. Situazione al 12 dicembre 2026

- **M1 · Fondamenta modulari: Aperta.** M1.1–M1.6 chiusi; M1.7 e M1.8 in esecuzione. Poi *In chiusura*: verify Linux, playtest, criteri di uscita, rilascio `0.3.0`.
- **M2 · Prologo completo: Pianificata.** Pre-produzione in corso (Design n. 3, Design n. 4); ordine M2.1 approvato e in attesa.
- **Correzione.** Il 12 dicembre il PM ha creato `milestone/m2-prologo-completo` e `task/m2.1-lookdev-procedurale` mentre M1 era ancora aperta, contro il principio 1. Nessun lavoro è partito su quei branch (identici alla punta di M1 del 12 dicembre). M2.1 è sospeso in `STATO.md`. Il committente ha approvato la cancellazione dei due branch (S3): dal cloud la cancellazione di branch remoti è rifiutata, quindi li cancella il committente; si ricreano all'apertura di M2.
- **M3 · Corpi veri, M4 · Capitolo 1, M5 · Bestiario, M6 · Prodotto: Pianificate**, in sequenza (S2).

## 9. Scelte approvate (12 dicembre 2026)

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Mergiabile basta per aprire la successiva | **Sì**, con il solo playtest da fare sull'ultimo task | Solo a milestone chiusa |
| S2 | M2 e M3 in sequenza | **Sì**: una milestone di codice alla volta; le corsie di M2 coprono anche la resa | Due milestone aperte insieme, come nella Roadmap |
| S3 | Branch M2 e M2.1 creati oggi | **Cancellarli ora** (sono vuoti) e ricrearli all'apertura | Lasciarli fermi, da riallineare a M1 chiusa |
| S4 | Tag di chiusura | **`m<n>-chiusa`** posto dal PM sulla milestone; i tag di versione (`v0.3.0`) li pone il committente quando servono | Nessun tag |
