# Ordine di lavoro M<n>.<k> · <Titolo>

| | |
|---|---|
| Stato | Bozza · Approvato il <data> dal committente |
| Milestone | M<n> · <nome> — [Piano §3](../../PLAN.md) |
| Voci del backlog | <CR-…, FIX-…> — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | <D-…> (tutte prese; nessuna decisione aperta) |
| Branch | `task/m<n>.<k>-<nome>`, nato da `milestone/m<n>-<nome>` a `<commit>` |
| Tipo | Rifacimento puro (partite identiche) · Cambio di gameplay (partite rigenerate) |
| Modalità | Sequenziale · Parallela |
| Stima | <giornate> |
| Push del branch | Sì, solo `task/m<n>.<k>-<nome>` · No |

## 1. Obiettivo

Che cosa cambia per il gioco e per il codice, in tre righe al massimo. Perché adesso.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| … | playtest, F3, Inspector… |

Che cosa **non** deve cambiare.

## 3. Prima di cominciare

Misure da prendere sulla punta di partenza (diventano il «prima» del rapporto): banco a 50 semi, scenari, valori dal vivo.

## 4. Passi

Numerati, ciascuno con l'agente che lo esegue e i file che può toccare. In modalità parallela, i passi con lo stesso gruppo partono insieme; il Team Leader li integra nell'ordine dei numeri.

| # | Passo | Agente | Gruppo | File |
|---|---|---|---|---|
| 1 | … | `gameplay-ia` · `kit-di-livello` · `qualita` · Team Leader | A | `…` |

Per ogni passo, il dettaglio: che cosa fare, contratti da rispettare (nomi, eventi, interfacce), numeri da usare con la loro origine (decisione, Backlog, misura).

## 5. Perimetro

| Si possono modificare | Non si toccano |
|---|---|
| `…` | tutto il resto; in particolare `…` |

## 6. Criteri di accettazione

Ogni criterio ha la sua prova. Il Team Leader li riporta uno per uno nel rapporto.

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` | `tools\verify.ps1` |
| A2 | Partite di riferimento: identiche seme per seme · rigenerate in `dev/golden/windows/` | `verify` · `--update-golden` |
| A3 | D-09: riferimento ≥ 80 %, negligenti ≤ 10 % su 50 semi | banco |
| A… | … | scenario `…`, test `…` |

## 7. Documentazione

Sezioni della Guida e dell'Architettura da aggiornare. Proposte per Backlog e Changelog nel rapporto (le scrive il PM).

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine), i rischi specifici di questo task e che cosa fare se si presentano.

## 9. Consegna

Commit attesi (messaggi), rapporto in `docs/tasks/M<n>.<k>/RAPPORTO.md`, checklist di playtest da proporre.

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
