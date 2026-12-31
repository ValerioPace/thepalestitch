# Rapporto M2.22 · La serva si deve notare

| | |
|---|---|
| Stato | In verifica |
| Ordine | [ORDINE.md](ORDINE.md) |
| Base | `task/m2.22-la-serva-si-nota` a `7622bbf` |
| Esito | QUICK: GREEN — 921 test, 96 controlli. Verify completo non eseguito: l'ordine lo unisce a quello di M2.21 |

## 1. In breve

La serva ora si legge come una donna che dorme, nelle due rotazioni del video del committente per prime. Respira, si sente, e il respiro si ferma quando la disturbi. Regole, numeri, letto e udito non cambiano.

## 2. Branch uniti

| # | Branch | Briefing |
|---|---|---|
| 1 | `sub/m2.22/gameplay-ia-1` | [sub/gameplay-ia-1.md](sub/gameplay-ia-1.md) |

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | Controllo rapido verde, partite e `sleeper_*` identici | **Verificato** | Partite di riferimento identiche; tutti gli `sleeper_*` verdi; riferimento della casa 10/10 in 21,5 s, come in M2.8 |
| A2 | Si riconosce una persona, in fotogrammi interi | **Verificato in tre rotazioni su quattro** | [dalla porta](img/porta-0.jpg), [dal primo gradino](img/gradino-2.jpg). Nella quarta rotazione la casa accanto copre tutta la cucina, da entrambi i punti: resta il respiro |
| A3 | Il movimento della coperta si nota in 2 s | **Verificato sui fotogrammi, da confermare in gioco** | Tra i due fotogrammi cambiano 318 pixel su un'area di 36 × 25: è un movimento piccolo |
| A4 | La scritta una volta, anche ripartendo da `house` | **Verificato** | `maid_told_once`, due partite di fila |

## 4. Deviazioni dall'ordine

La brace del focolare, nella sola scena visiva, è più piccola e più scura: copriva la testa della serva e attirava l'occhio più di lei. La luce di gioco del focolare non cambia.

## 5. Domande

Nessuna.

## 6. Checklist di playtest

1. Entrare in casa e fermarsi: compare la scritta, si sente il respiro, più forte verso la scala.
2. Camminare sui gradini consumati: il respiro si ferma.
3. Giudicare timbro e volume del respiro: nessuno li ha ancora ascoltati.
