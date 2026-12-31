# Ordine di lavoro M2.25 · Tetti e mercato: suono, corpo, conseguenze

| | |
|---|---|
| Stato | **Approvato** per intero dal committente il 31 dicembre 2026 (D-65). Prima la parte 1, poi la parte 2 |
| Milestone | M2 · Il prologo completo |
| Voci | CR-069, CR-072 |
| Decisioni | D-47, D-53, D-54, D-56 (il percorso non si alleggerisce), D-58, D-59, D-65 |
| Branch | `task/m2.25-tetti-e-mercato` |
| Corsia | Livelli · Team Leader B, dopo M2.16 |
| Stima | Parte 1: 1½ g · Parte 2: 1½ g |

## 1. Che cosa si vede nel video (3:33–4:25)

| Fatto | Causa verificata dal PM |
|---|---|
| **Silenzio assoluto** su tetti e mercato: la traccia audio è a zero dal primo tetto alla fine | In `rooftops.tscn` manca il nodo del suono. I passi sulle tegole esistono già |
| Cerchi di rumore enormi, e nessuno reagisce | **Nessuno ascolta**: arcieri e inseguitori non sono collegati al rumore. I cerchi promettono una conseguenza che non c'è |
| 3:42–3:44: quasi due secondi sulle tegole, poi un saltello sul bordo, senza cadere | Lo scivolo arriva al massimo a 3,0 m/s, il passo è 3,2: **camminando si vince sempre sulla pendenza** |
| Salto, scivolata e camminata sono indistinguibili | Il corpo è rigido: cambia solo l'ombra |
| 4:18–4:25: le due guardie arrivano a pochi metri e sembrano guardare altrove | Corrono su un **percorso scritto** e non lo lasciano mai. Quando lo perdono di vista per 1 s prendono la posa di chi cerca, ma continuano a correre |

## 2. Parte 1 · Difetti e resa (nessuna partita cambia)

1. **Suoni** (CR-069): nodo del suono nella scena; passi su piombo, tegole e assi, atterraggio, tegola che si stacca, asse che scricchiola e cede, corda tesa, freccia che passa e che si pianta, ferita, grida, grondaia, chiusino. Generati come gli altri.
2. **Il corpo si legge.** Salto: slancio, braccia larghe, ginocchia all'atterraggio. Tegole: ginocchia piegate, busto all'indietro, braccia fuori, e qualche tegola che rotola giù. Pose del manichino, non animazioni definitive.
3. **Le guardie guardano lui** quando lo vedono; la posa di chi cerca solo se si fermano davvero.

## 3. Parte 2 · Conseguenze (D-65)

1. **Il rumore conta.** Chi fa un rumore che arriva a un arciere gli dà la direzione **anche nell'ombra**: tira verso quel punto, con meno precisione. Al passo o furtivi, l'ombra protegge come oggi.
2. **Nel mercato si può seminarli.** Se corri ti vengono dietro dritti. Se sparisci in silenzio dietro i banchi si fermano 3 s nell'ultimo punto in cui ti hanno sentito, poi frugano le corsie.
3. **Le tegole si fanno temere.** Lo scivolo arriva a 4,2 m/s verso il bordo: nella metà esterna camminare non basta, bisogna correre o saltare via. Topo di Tetto con il suo vantaggio.

## 4. Criteri

| # | Criterio |
|---|---|
| A1 | Parte 1: `verify` verde e tutte le partite identiche |
| A2 | In fotogrammi interi, a occhio: chi salta, chi scivola e chi cammina si distinguono |
| A3 | Parte 2: riferimento ≥ 80 % per mestiere; chi corre dritto ≤ 10 % a 200 semi |
| A4 | Parte 2: nel mercato chi si muove in silenzio guadagna almeno 3 s su chi corre rumoroso alla stessa distanza |
| A5 | Parte 2: chi cammina nella metà esterna delle tegole cade; chi reagisce entro 0,4 s si salva ≥ 90 % |
