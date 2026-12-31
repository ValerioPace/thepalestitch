# Ordine di lavoro M2.23 · I difetti visti nel video

| | |
|---|---|
| Stato | **In esecuzione** dal 31 dicembre 2026, dal video di gioco del committente (4 min 27 s, milestone `8a2ddde`) |
| Milestone | M2 · Il prologo completo |
| Voci | FIX-022 |
| Decisioni | D-53, D-55, D-56, D-59 |
| Branch | `task/m2.23-difetti-dal-video` |
| Corsia | Livelli · Team Leader C, dopo il passo 1 di M2.19 |
| Stima | 1 giornata |

## 1. I difetti

| # | Nel video | Che cosa si vede | Causa verificata dal PM | Correzione |
|---|---|---|---|---|
| 1 | 2:57–3:33 | Un `!` rosso sospeso nello studio, per tutta la scena | È il segno della serva, due piani sotto: i segni si vedono attraverso solai e muri. Vale anche per i `?` delle guardie | Un segno si vede solo se il piano di chi lo porta è visibile. Il `!` della serva si spegne dopo 3 s |
| 2 | 2:45–3:33 | In studio e camera l'HUD dice **Selciato** | Al primo piano manca la zona di superficie: vale il valore predefinito, e i passi fanno il rumore della pietra | Assi, ×1,25, in tutto il primo piano. È un cambio di gioco: misurare casa e trappola prima e dopo |
| 3 | 3:45–4:24 | Punti bianchi sospesi sui muri e in aria | Sono le frecce conficcate: si vede solo l'impennaggio bianco, l'asta è scura | L'asta si vede, l'impennaggio è meno bianco; dopo 6 s la freccia svanisce |
| 4 | 4:00, 4:03, 4:21 | «[E] Forza il chiusino» scritto **sopra** i fili di salute e fiato | Da trovare nell'HUD | La riga dell'azione sta sempre sopra i fili, a ogni risoluzione prevista |
| 5 | 2:57–3:27 | Dopo la candela lo studio è nero: non si vedono mercante, porta né imposta | Nessuna luce di fondo | Lama di luna dall'imposta, **solo visiva**: il sensore del giocatore non cambia |
| 6 | 5 volte | «Suona la campana dell'abbazia. Finché suona…» a ogni rintocco, e i comandi a ogni ripartenza | Il suggerimento non ricorda di essere già apparso | Una volta per partita. Resta la nota in alto a destra |
| 7 | Sempre | Il puntatore del mouse al centro dello schermo | Da trovare | Nascosto durante il gioco; torna in pausa e nei menu |

## 2. Passi

1. `kit-di-livello`: difetti 1–7, ciascuno con un test o uno scenario che prima fallisce. 2. `qualita`: misure del difetto 2 e immagini **intere** a 1280 × 720 di ogni punto, prima e dopo.

La serva (corpo, respiro, testo) è di M2.22: qui si tocca solo il suo segno, dopo che M2.22 è nella milestone.

## 3. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; strada e cortile identici; casa e trappola cambiano solo per il difetto 2 |
| A2 | Con le assi: riferimento della casa ≥ 80 %, chi corre ≤ 10 %; trappola secondo il suo banco |
| A3 | Nessun segno visibile da un piano all'altro, nelle quattro rotazioni |
| A4 | Nessun testo dell'HUD sovrapposto, a 1280 × 720, 1600 × 900 e 1920 × 1080, in italiano e in inglese |
