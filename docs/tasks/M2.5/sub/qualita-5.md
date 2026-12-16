# Briefing M2.5 · passo 5 · qualita (in corso, fermo su D-09 di F)

| | |
|---|---|
| Branch | `sub/m2.5/qualita-5` · ultimo commit: vedi il branch (compilabile, **non unito nel task**) |
| Base | `sub/m2.5/qualita-4` a `a79a734` |
| Passo dell'ordine | 5 · Banco per sezioni e partite delle sezioni nuove |
| Build | 0 avvisi |
| Stato | **Fermo** (ordine §8): un negligente di F riesce 50/50; partite di F e di `interior_reference` **non** registrate |

Eseguito dal Team Leader A nel ruolo di `qualita` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-qualita-5`.

## Che cosa ho fatto

| File | Modifica |
|---|---|
| `dev/SectionBench.cs` (nuovo) | Percorsi per sezione; `playability_sections` (tabella per sezione, D-09 di F); `trap_reference`, `trap_careless_stays`, `trap_careless_runs` (via `Measure`: D-09, partite, `--difficulty`); `InteriorPlayabilityReference` e `InteriorReferenceRoute` spostati qui, con la fine all'inizio della sezione `trap` (S3); un bot della trappola preso da qualunque guardia (fine dell'`Attempt`) |
| `dev/PlayabilityBench.cs` | tolti solo i due metodi dell'interno (spostati) |
| `dev/Scenarios.cs` | quattro righe nel blocco `// M2.5` |
| Guida §29.3 | Banco per sezioni, percorsi e comandi |

Lo scenario dell'interno resta registrato come `interior_playability_reference`, così continua a entrare nel filtro delle partite del controllo rapido (`playability_reference`); la chiave delle partite resta `interior_reference`.

## Misure (Linux cloud, *normale*, prologo, su `af56f29`)

| Percorso | Semi | Riusciti | Tempo | Cause |
|---|---|---|---|---|
| `trap_reference` | 10, poi 50 | **50/50 (100 %)** | 27,5 s in tutti i semi | — |
| `trap_careless_stays` | 10, poi 50 | **0/50 (0 %)** | presi a 46,8–47,3 s | 50 × `TrapGuardA` `Recognised` nello studio |
| `trap_careless_runs` | 10, poi 50 | **50/50 (100 %)** | 21,7 s in tutti i semi | — |

D-09 di F: riferimento ≥ 80 % **sì**; ogni negligente ≤ 10 % **no** (`trap_careless_runs` 100 %). Ordine §8: mi fermo, nessun ritocco. Cause: le guardie nascono fuori dalla porta a 20 s, hanno come prima meta il fondaco dietro la porta (22,5; 0; −10) e arrivano al primo piano solo verso 38 s (lanterna oltre 2,5 m a 38,0 s); chi corre all'ingresso passa il corridoio tra 20 e 22 s, chi aspetta 3 s e passa al buio tra 23 e 28 s. In entrambi i casi nessuna guardia è al primo piano: il riferimento non incontra mai le lanterne.

Banchi non fatti per il blocco: negligenti a *principiante* (30 semi), `playability_sections`, `interior_reference` sulla punta (30 semi), partite Linux di F e di `interior_reference`.

## Righe proposte per il Changelog

### Aggiunto
- Banco per sezioni: strada, interno D–E e trappola F, ciascuna con i suoi percorsi, partendo dai punti di controllo; tabella per sezione (M2.5, criterio d'uscita di M2).

## Dubbi, scelte lasciate aperte, rischi

1. Il blocco è nel rapporto del Team Leader (§7), con le leve del PM.
2. Tutti i semi danno la stessa partita in F (stessi tempi al decimo): la trappola dipende pochissimo dal seme. Il banco a 50 semi di F misura quindi un solo comportamento.
