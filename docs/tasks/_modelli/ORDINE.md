# Ordine di lavoro M<n>.<k> · <Titolo>

| | |
|---|---|
| Stato | Bozza · Approvato il <data> dal committente |
| Milestone | M<n> · <nome> — [Piano §3](../../PLAN.md) |
| Voci del backlog | <CR-…, FIX-…> — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | <D-…> (tutte prese; nessuna decisione aperta) |
| Branch del task | `task/m<n>.<k>-<nome>`, creato dal PM da `milestone/m<n>-<nome>` a `<commit>`; il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | Gameplay · Livelli e contenuti · Resa · Piattaforma ([Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) |
| Branch dei passi | `sub/m<n>.<k>/<agente>-<passo>`, uno per passo (§4), più `sub/m<n>.<k>/team-leader` per il rapporto |
| Tipo | Rifacimento puro (partite identiche) · Cambio di gameplay (partite rigenerate) |
| Modalità | Sequenziale · Parallela |
| Stima | <giornate> |

## 1. Obiettivo

Che cosa cambia per il gioco e per il codice, in tre righe al massimo. Perché adesso.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| … | playtest, F3, Inspector… |

Che cosa **non** deve cambiare.

## 3. Prima di cominciare

Misure da prendere sulla punta di partenza (diventano il «prima» del rapporto): scenari, valori dal vivo, banco. Il banco del «prima» si **riusa** dal registro di `STATO.md` §5 se la punta di gameplay non è cambiata; altrimenti 30 semi, con l'estensione a 50 nella zona grigia ([CLAUDE.md §5.3](../../../CLAUDE.md)). Indicare per quali passi serve qualcosa in più del controllo rapido (§5.1).

## 4. Passi

Numerati, ciascuno con l'agente che lo esegue, il suo branch e i file che può toccare. In modalità parallela i passi dello stesso gruppo partono insieme dalla punta del task e toccano file disgiunti; in sequenziale un passo che dipende da un altro parte dal suo branch. Il Team Leader unisce i branch al task nell'ordine dei numeri (D-29).

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | … | `gameplay-ia` · `kit-di-livello` · `qualita` | A | task · `sub/…-<n>` | `sub/m<n>.<k>/<agente>-1` | `…` |

Per ogni passo, il dettaglio: che cosa fare, contratti da rispettare (nomi, eventi, interfacce), numeri da usare con la loro origine (decisione, Backlog, misura).

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| `…` | tutto il resto; in particolare `…` |

**Proprietà.** File e contratti che la corsia possiede in questo task, e quelli di altre corsie che usa senza modificarli (per esempio: `NoiseBus` si usa con `Emit`, non si cambia).

**Dividendo.** Che cosa il task regala alle altre corsie (un contratto, un componente, una misura) e chi lo userà. Un task senza dividendo va motivato.

**Partite di riferimento.** Identiche su tutti i livelli esistenti, oppure quali cambiano e perché: solo la corsia Gameplay, un task alla volta.

## 6. Criteri di accettazione

Ogni criterio ha la sua prova. Il Team Leader li riporta uno per uno nel rapporto.

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` | `tools\verify.ps1` |
| A2 | Partite di riferimento: identiche seme per seme · rigenerate in `dev/golden/windows/` | `verify` · `--update-golden` |
| A3 | D-09: riferimento ≥ 80 %, negligenti ≤ 10 % su 50 semi (solo per i cambi di gameplay; nei rifacimenti bastano le partite identiche) | banco |
| A… | … | scenario `…`, test `…` |

## 7. Documentazione

Sezioni della Guida e dell'Architettura da aggiornare, e in quale passo. Le righe del Changelog stanno nei briefing dei passi; le proposte per il Backlog nel rapporto. Il PM le consolida al merge.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine), i rischi specifici di questo task e che cosa fare se si presentano.

## 9. Consegna

Branch `sub/…` pushati, ciascuno con il suo briefing in `docs/tasks/M<n>.<k>/sub/`; rapporto in `docs/tasks/M<n>.<k>/RAPPORTO.md` sul branch `sub/m<n>.<k>/team-leader`; checklist di playtest da proporre.

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
