# Briefing M2.8 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m2.8/qualita-4` |
| Base | `task/m2.8-la-serva` a `2c59c9f` |
| Passo dell'ordine | 4 · Banco e verifica |

## Che cosa ho fatto

Il banco della serva, la candela più forte su delega del PM, i nascondigli.

| File | Modifica |
|---|---|
| `dev/SleeperBench.cs` | `sleeper_playability`, `sleeper_trades`, `sleeper_candle_reach` |
| `dev/SleeperScenarios.cs` | `sleeper_hiding_places`; il nascondiglio degli scenari è ora dietro le balle |
| `dev/SectionBench.cs`, `PlayabilityBench.cs` | Il percorso di riferimento si può riprendere da un altro punto; il bot si accorge del grido. Partite identiche |
| `shared/actors/Maid.tscn` | Candela: energia 1,0 → **2,4**, raggio 4,0 → **4,3 m** |

## La candela, prima e dopo

Personaggio predefinito, in linea di vista. Soglia 0,30.

| | Studio (1,0 · 4,0 m) | Della serva (2,4 · 4,3 m) | Obiettivo del PM |
|---|---|---|---|
| Petto in luce, in piedi, fino a | 0,70 m | **2,00 m** | 1,8–2,2 m |
| Petto in luce, accovacciato, fino a | mai, da 0,6 m in poi | 1,61 m | — |
| Petto più luminoso oltre 3 m | 0,06 | 0,12 | sotto 0,30 |
| Visto se resta in luce, 20 semi | **9/20** | **20/20** | ≥ 9 su 10 |

Scartate 2,5 · 4,2 m e 2,2 · 4,5 m: stessa portata, 2,00 m. Tarata su semi 500000 + i × 7919, giudicata su 1000 + i × 7919.

## Banco

*Normale*, personaggio predefinito, 50 semi.

| Percorso | Esito | Criterio |
|---|---|---|
| Riferimento, furtivo contro il muro | 50/50, 21,5 s, mai svegliata | A2, ≥ 80 % |
| Cammina al centro, campana ferma | svegliata 50/50 | A3, sempre |
| La sveglia e resta in piedi dov'era il rumore | visto 50/50 | A3, ≥ 90 % |
| La sveglia e si accovaccia dietro le balle | riesce 50/50, 45,1 s | A4, ≥ 70 % |

*Difficile*, 20 semi: uguale. *Principiante*, 20 semi: camminando la si sveglia 8 volte su 20, il resto uguale.

Gli altri abbinamenti, 20 semi:

| Veste | Svegliata salendo al centro | Visto se resta in luce |
|---|---|---|
| Boia, conciatore, ogni mestiere | 20/20 | 20/20 |
| Frate | Tagliaborse 16/20, altri 20/20 | 16/16, 20/20 |
| Becchino | Tagliaborse 2/20, altri 7/20 | 2/2, 7/7 |

## Righe proposte per il Changelog

### Aggiunto
- Banco della serva: percorso di riferimento, chi la sveglia, chi resta in luce, chi si nasconde, per ogni mestiere e veste (M2.8, CR-003)

## Dubbi

- **Le casse non sono un nascondiglio.** L'angolo ai piedi della scala, a sud-est, non ha nulla in mezzo tra il ladro e lei: con la candela nuova lì si è visti anche accovacciati. Dietro e accanto alle balle no.
- **Chi si nasconde riesce 50 volte su 50.** Il bot conosce il nascondiglio migliore e reagisce in 0,4–1 s: è la prova che si può, non quanto è facile.
