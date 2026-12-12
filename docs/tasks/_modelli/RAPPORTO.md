# Rapporto M<n>.<k> · <Titolo>

| | |
|---|---|
| Stato | In verifica · Bloccato |
| Ordine | [ORDINE.md](ORDINE.md), approvato il <data> |
| Branch del rapporto | `sub/m<n>.<k>/team-leader` · `<hash>` |
| Base | `task/m<n>.<k>-<nome>` a `<hash>` |
| Inizio · fine | <data e ora> · <data e ora> |
| Esito del verify | VERIFY: GREEN · RED — <n> test (<n> d'architettura), <n> controlli negli scenari |

## 1. In breve

Tre righe: che cosa è stato fatto, che cosa cambia nel gioco, se c'è qualcosa che il committente deve decidere.

## 2. Branch da unire, nell'ordine

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` |
|---|---|---|---|---|
| 1 | `sub/m<n>.<k>/<agente>-1` | `<hash>` | [sub/<agente>-1.md](sub/<agente>-1.md) | GREEN · RED |

## 3. Criteri di accettazione

Uno per ogni criterio dell'ordine, nello stesso ordine, verificati da `qualita` sui singoli branch. Il `verify` sul task integrato lo rilancia il PM dopo i merge.

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | … | Verificato · Non verificato · Da playtest | comando, scenario, numero |

## 4. Numeri prima e dopo

| Misura | Prima (`<commit>`) | Dopo (`<commit>`) |
|---|---|---|
| Banco, percorso di riferimento (50 semi) | … % | … % |
| Negligenti (10 semi ciascuno) | …/10 · …/10 · …/10 | … |
| Partite di riferimento | — | identiche · rigenerate in `windows/` (perché) |
| … | | |

Numeri nuovi introdotti (risorsa, campo, valore, origine):

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|

## 5. Che cosa è cambiato

Riepilogo per passo (il dettaglio è nei briefing):

| Passo | File principali | Modifica |
|---|---|---|

## 6. Deviazioni dall'ordine

Ogni differenza tra ciò che l'ordine chiedeva e ciò che è stato fatto, con il motivo. «Nessuna» se non ce ne sono.

## 7. Domande e blocchi

Decisioni che servono al committente o al PM, ciascuna con le opzioni viste e ciò che il Team Leader ha lasciato in sospeso. «Nessuna» se non ce ne sono.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: le righe stanno nei briefing dei passi; qui solo ciò che riguarda il task nel suo insieme.
- **Backlog**: voci da chiudere o mettere *In verifica*, voci nuove trovate durante il lavoro (con titolo, tipo, priorità proposta, descrizione).
- **Piano, Guida, Architettura**: altro da aggiornare che il Team Leader non poteva toccare.

## 9. Checklist di playtest proposta

1. Che cosa provare — che cosa aspettarsi.

## 10. Tempi e costi

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| Team Leader | — | — | | dal comando `/cost` a fine sessione (lo legge il committente) |
| `gameplay-ia` | | produzione | | dal risultato dell'Agent |
| `kit-di-livello` | | produzione | | |
| `qualita` | | qualità | | |
| **Totale produzione** | | | | |
| **Totale qualità** | | | | |
| **Quota qualità** | | | % del tempo · % dei token | obiettivo < 35 % ([CLAUDE.md §5.5](../../../CLAUDE.md)) |

Banchi completi eseguiti (commit, semi, grado, esito), per il registro di `STATO.md` §5.

Note sul lavoro dei subagenti: attese, conflitti, rifacimenti, che cosa conviene cambiare negli agenti o nei modelli.
