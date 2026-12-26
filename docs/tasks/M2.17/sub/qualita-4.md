# Briefing M2.17 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m2.17/qualita-4` · ultimo commit `591bb91` |
| Base | `sub/m2.17/resa-grafica-2` |
| Passo dell'ordine | 4 · Verifica |
| Build e test | 0 avvisi · 746 test verdi (task integrato) |
| Verifica | QUICK GREEN sul task integrato `ec8be4e`: 746 test, 369 controlli |

## Che cosa ho fatto

Tre scenari in `dev/RoofDressingScenarios.cs`, registrati in `dev/Scenarios.cs`.

| Scenario | Criterio | Esito |
|---|---|---|
| `roofs_dressing_matches_scenes` | A4 | Verde. Alla prima esecuzione era rosso: i cantonali sporgevano 7,9 cm; corretti a 5 |
| `roofs_feet_follow_the_tiles` | A5 | Verde. Con `--negative` fallisce, come deve: piedi a 37–40 cm dalle tegole |
| `roofs_frame_time` | A6 | Serve una finestra e il PC: qui lascia solo una nota |

## Numeri introdotti o cambiati

Nessuno di gioco.

## Righe proposte per il Changelog

Nessuna in più.

## Dubbi, scelte lasciate aperte, rischi

- Nel cloud chi ha scritto e chi ha verificato sono la stessa sessione: manca la revisione indipendente di `CLAUDE.md` §5.1.
