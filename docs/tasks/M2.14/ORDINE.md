# Ordine di lavoro M2.14 · Fuga dai tetti: frecce, salute, inseguitori

| | |
|---|---|
| Stato | **Approvato** dal committente il 26 dicembre 2026, compresi gli inseguitori che rallentano quando ti perdono di vista |
| Milestone | M2 · Il prologo completo |
| Voci | CR-064, CR-063 (salute), CR-059 (certificazione del riuso delle frecce) |
| Decisioni | D-47, D-48, D-49, D-51, D-54, D-55; D-09, D-37; [Design n. 6](../../design/06-fuga-dai-tetti.md) §3 bis, §4, §4 bis, §5 |
| Branch | `task/m2.14-frecce-e-inseguitori`, creato dal PM dalla milestone |
| Corsia | **Gameplay** · Team Leader A |
| Tipo | **Cambio di gameplay solo nei tetti**; strada, casa, trappola e cortile identici |
| Stima | 3½ giornate |

## 1. Obiettivo

Riempire i tetti vuoti. Il committente ha giocato M2.7: «non male», difficile, ma ingenuo, perché nulla minaccia chi corre. Frecce, inseguitori e salute danno una ragione a ogni scelta già presente: riparo, zig-zag, fiato.

**Il percorso di M2.7 non si alleggerisce (D-56, committente).** Le sue cadute venivano da rincorsa e tempo di salto sbagliati, e «ci possono stare»; le tegole hanno senso. La fuga non è una passeggiata nemmeno nel prologo, e non è un gioco di piattaforme: **il giocatore deve capire quando riprendere fiato e come nascondersi**. Salto, tegole e assi restano com'erano, compresa l'asse cedevole a 1,5 s. Le frecce e gli inseguitori danno peso a fiato e nascondigli, non aggiungono altri salti difficili.

## 2. Che cosa vedrà il committente

Frecce che salgono dalla strada con una scia chiara e un segno a terra; il personaggio colpito che barcolla; il filo della salute che si strappa; due lanterne che escono dall'abbaino e si avvicinano; guardie che corrono in strada; chi si ferma allo scoperto o corre dritto viene colpito.

## 3. Passi

| # | Passo | Agente | Contenuto |
|---|---|---|---|
| 1 | Ripari e terreno | `kit-di-livello` | Colombaia spostata e terreno esteso (§4), nelle due scene (gioco e visiva). Superficie «Tegole» (§5 bis). Nessun'altra modifica al percorso. **Consegnato da solo e subito al PM**: M2.17 lo aspetta (§5 ter) |
| 2 | Regole pure | `gameplay-ia` | `ArrowRules` (lancio, posizione al tempo t, mira d'anticipo), `HealthRules`, con test |
| 3 | Frecce e arcieri | `gameplay-ia` | `ArrowPool`, `ArcherPost`, spartiti in `.tres`; guardie in strada su percorsi scritti |
| 4 | Salute, barcollamento, HUD | `gameplay-ia` | Filo che si strappa; Strangolatore ×0,5 sul barcollamento |
| 5 | Inseguitori | `gameplay-ia` | Due lanterne su percorso scritto, senza navigazione; rallentano quando ti perdono di vista (§5) |
| 6 | Banco di G, certificazione | `qualita` | §6 |

Passi in sequenza; il 4 e il 5 in parallelo se i file sono disgiunti.

## 4. Linee di tiro, provate sulla scena di M2.7

Simulazione del PM sui collider reali; quota di mira: petto. **Il tempo di volo decide se un riparo ripara**: una freccia lenta ricade dall'alto e lo scavalca.

| Arciere | Posizione (X · Z) | Batte | Volo | Riparo e area protetta in piedi |
|---|---|---|---|---|
| Strada est | 11 · 1,5 | G1 | 1,0 s | Argano, 5,8 m² |
| Strada di mezzo | −1 · 2 | G2 | 1,0 s | Comignoli, 11–16 m² ciascuno |
| Strada ovest | −16 · 2 | G3 | 1,0 s | Colmo crollato, 10,9 m² |
| Vicolo dietro il granaio | −24 · −25 | G4, poi G5 | 0,8 s | Colombaia **spostata**, 5,8 m² |

- **Colombaia:** dov'è oggi protegge al massimo 1,3 m², e ingrandirla non basta (1,7 m²). Va messa sul lato ovest di G4, tra l'arciere e il tetto: centro (−17,6; −20,4), 0,8 × 2,0 × 2,0 m. Protegge 5,8 m² attorno a (−15,9; −19,1) e lascia liberi l'arrivo del salto e l'asse. Metà di G4 resta comunque battuta.
- Il terreno della scena finisce a Z = −24: va esteso di almeno 2 m verso nord per l'arciere del vicolo.
- Ogni riparo obbligatorio protegge almeno 4 m²: lo controlla uno scenario.
- Volo a 1,2 s vietato dove c'è un riparo obbligatorio: argano e colmo perdono metà dell'area o più.
- Due arcieri insieme su G1 lasciano 1,1 m²: **mai due sullo stesso riparo**.
- Una freccia che incontra un muro, un tetto o un riparo ci resta piantata.

> **Correzione del PM, 26 dicembre 2026, 19:30.** Le posizioni e le aree per G1, G2 e G3 qui sopra sono **sbagliate**: la simulazione non contava i muri delle case, e dalla strada la metà nord dei tetti è irraggiungibile (misura del Team Leader A nel motore). Arcieri ammessi anche a nord delle case (Z tra −14 e −18), sempre uno solo attivo per tetto. Per ogni tetto si sceglie, misurando, la postazione che raggiunge almeno il 60 % del percorso e lascia un riparo da almeno 4 m² entro 3 m dal percorso; a parità, volo più breve. Con questa condizione 1,2 s è ammesso. Le scelte finali stanno nel rapporto.

## 5. Numeri di partenza

| Voce | Valore |
|---|---|
| Colpo a segno | entro 0,45 m dal corpo |
| Imprecisione | 0,15 m, dal seme |
| Preavviso | corda 0,5 s prima, segno a terra per tutto il volo |
| Ricarica | 3 s, 4 s a *principiante* |
| Danno | 60 su 100; 40 a *principiante* |
| Barcollamento | 0,5 s: comandi ridotti, non bloccati |
| Prima freccia | non prima di 3 s dall'inizio di `roofs` |
| Personaggio in ombra | mira all'ultimo punto in cui è stato visto |
| Inseguitori | partono dopo 12 s (16 a *principiante*), 4 m/s, presa a 1,2 m |
| Inseguitori che ti perdono di vista | dopo 1 s senza linea di vista scendono a 2 m/s e alzano la lanterna; appena ti rivedono tornano a 4 m/s |
| Frecce riusate | insieme fisso creato con la scena, prese in ordine; le più vecchie piantate si riusano per prime |

**Fiato e nascondigli.** Il percorso è lungo circa 73 m: gli inseguitori sarebbero alla bottega dopo 30 s (34 a *principiante*), il giocatore automatico ci mette 22 s riposando. Restano circa 8 s da spendere: bastano per tre soste brevi dietro i ripari, non per aspettare. Nascondersi ne fa guadagnare altri, perché li rallenta, ma non li ferma. Nessun suggerimento nuovo a schermo oltre a quello del fiato già presente.

### 5 bis. Superficie «Tegole»

Sui tetti l'HUD scrive «Selciato», perché il terreno senza zona vale selciato. Aggiungere `SurfaceType.Tiles` in fondo all'elenco, chiave `SURFACE_TILES` (Tegole / Roof tiles), con **lo stesso rumore del selciato (1,00)**: cambia solo la scritta.

**Passo 1b (committente, 26 dicembre 2026).** Le assi non sono tegole: sono di legno e si sentono come legno. `CatPlank` e `SoundPlank` valgono `Wood` (1,25); `YieldingPlank` e `RottenPlank` valgono `CreakingWood` (1,60), così l'orecchio avvisa che cedono. La zona sparisce con l'asse rotta. Tempi, salti e tenuta invariati.

**Passo 1c (committente, D-58): si scivola di più verso il bordo.** L'accelerazione sulle tegole dipende dalla distanza percorsa nella fascia: da 1,5 m/s² al limite interno a 5,5 m/s² al bordo, massimo 3 m/s (oggi 3 m/s² ovunque). Da fermo, tempi calcolati: dal limite interno al vuoto 0,88 s (oggi 0,73); da 0,55 m dal bordo 0,59 s (oggi 0,61); da 0,30 m 0,38 s (oggi 0,45). Gli scenari dei tetti di M2.7 devono restare verdi senza toccare le soglie.

### 5 ter. Convivenza con M2.17

Il Team Leader C veste i tetti in parallelo ([M2.17](../M2.17/ORDINE.md)). Dopo il passo 1 `rooftops_visual.tscn` è suo: non lo si tocca più. Restano di M2.14 `rooftops.tscn`, `RooftopsLevel.cs`, `PlayerController.cs` e HUD. Appena il passo 1 è verificato e unito nel task, avvisare il PM con il push: il PM lo porta nella milestone e scrive S-12.

D-05 sospesa solo in questa scena (D-49). Numeri nei `.tres` (G4), tutto nel passo fisico (G8).

> **Taratura finale (PM, 26 dicembre 2026, 20:45).** Con i numeri qui sopra chi correva dritto passava sempre. Ora la corda parte quando il giocatore prende la via del tetto, la prima freccia arriva da 2 s, la ricarica è 2,5 s (3,5 a *principiante*); l'arciere trattiene la freccia finché il giocatore è in volo. Gli inseguitori deviano verso chi vedono sullo stesso tetto, solo sulla sommità. Il barcollamento toglie la corsa, non gli altri comandi.

## 6. Misure e criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; strada, casa, trappola, cortile identici |
| A2 | Riferimento ≥ 80 % su 50 semi **per ogni mestiere**; scarto tra il migliore e il peggiore ≤ 10 punti (D-54) |
| A3 | Negligenti ≤ 10 %: corsa dritta senza ripari, fermo allo scoperto, corsa senza riprendere fiato |
| A4 | Ogni riparo obbligatorio protegge almeno 4 m² dal suo arciere |
| A5 | Ogni freccia a segno ha avuto corda e segno a terra visibili prima |
| A6 | Riuso certificato secondo CR-059: byte creati per passo, picchi, freccia riusata uguale a una nuova, insieme esaurito senza errori; misura sul PC di riferimento |
| A7 | Ripartenza ancora sotto 2 s |
| A8 | Chi usa i ripari riesce più spesso di chi corre sempre, a parità di semi; una sosta dietro ogni riparo è possibile senza essere raggiunti |

**Giocatore umano.** Il giocatore automatico di M2.7 riesce 10 volte su 10, una persona no: serve a dire che il percorso è possibile, non quanto è difficile. Il riferimento di questa sezione ha 0,25 s di ritardo sulle reazioni e 0,3 m di errore sui punti di salto. Se scende sotto l'80 % si ritoccano frecce e inseguitori, **mai** salto, tegole e assi.

## 7. Quando fermarsi

Un mestiere sotto l'80 % senza un ritocco previsto dall'ordine; un riparo che non protegge; una partita fuori dai tetti che cambia; il riuso che non passa la certificazione.

## 8. Consegna

Al PM, mai al committente (D-55): il playtest si fa sulla milestone dopo il merge.
