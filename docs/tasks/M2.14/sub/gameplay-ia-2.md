# Briefing M2.14 · passo 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.14/gameplay-ia-2` |
| Base | `task/m2.14-frecce-e-inseguitori` a `35b4932` |
| Passo dell'ordine | 2 · Regole pure |
| Build e test | 751 test verdi (cloud, Linux) |
| Verifica di `qualita` | Solo test unitari: il gioco non usa ancora queste regole; il controllo rapido è quello del passo 3 |

## Che cosa ho fatto

| File | Modifica |
|---|---|
| `shared/rules/ArrowRules.cs` | Lancio v₀ = (bersaglio − arco − ½gT²) ÷ T, posizione al tempo t, mira d'anticipo, imprecisione, distanza freccia–corpo, ricarica, scelta della freccia da riusare |
| `shared/rules/HealthRules.cs` | Ferita, morte, barcollamento, quota del filo |
| `shared/rules/PursuitRules.cs` | Vista persa e ritrovata, velocità, percorso scritto |
| `ArrowRulesTests.cs` | 21 casi, tra cui l'esempio del Design n. 6 (17 m/s, 37°) e «dritto colpito, svolta mancata» |

## Numeri introdotti o cambiati

Nessuno: i numeri arrivano dai `.tres` nei passi 3–5.

## Righe proposte per il Changelog

Nessuna: niente di visibile.

## Dubbi, scelte lasciate aperte, rischi

- Imprecisione di 0,15 m: letta come raggio massimo, distribuita uniforme sul disco.
- Ricarica di 3 s: letta da un tiro al successivo, con la corda negli ultimi 0,5 s.
