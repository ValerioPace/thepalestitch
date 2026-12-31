# Briefing M2.25 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.25/kit-di-livello-1` |
| Base | `task/m2.25-tetti-e-mercato` a `19aa63e`, riallineato con la milestone (`166bd07`) |
| Passo dell'ordine | Parte 1 · Suoni, corpo, sguardi. Nessuna partita cambia |
| Build e test | 0 avvisi · 961 test verdi |
| Verifica | Controllo rapido GREEN su copia pulita (`9bed9b7`): 961 test, 344 controlli; un avviso noto di Jolt tollerato. Dopo, solo documenti |

## Che cosa ho fatto

**Suoni.** In `rooftops.tscn` mancava il nodo del suono: ora c'è, con una banca sua di 19 suoni generati e `RoofSounds`, che ascolta ciò che già succede. Piombo e tegole suonano diversi. L'arciere si sente tendere, la freccia partire, passare e piantarsi.

**Corpo.** Il manichino ha braccia e gambe, che si vedono solo in posa: slancio e braccia larghe nel salto, ginocchia all'atterraggio; sulle tegole ginocchia piegate, busto verso monte, braccia fuori in equilibrio, e tegole che rotolano giù.

**Guardie.** Finché lo vedono, corpo e lanterna disegnati sono girati verso di lui, anche se corrono altrove. La posa di chi cerca (lanterna alta, testa che gira) solo quando sono ferme davvero.

## Prove

| Che cosa | Esito |
|---|---|
| Audio registrato dal motore | Prima: silenzio assoluto (−∞ dB) per tutta la parte sui tetti. Ora: fra −34 e −23 dB nei secondi in cui succede qualcosa |
| Occhi sul ladro | 243 passi su 243 (scarto sotto 18°) |
| Posa di chi cerca mentre corrono | 0 passi su 179 |
| Sintesi della banca | 53 ms, come quella del prologo (54). Il tetto di S2 è 50: superato di poco da entrambe, in questo ambiente |
| Partite | Registrate: identiche. Tetti, mercato e Canale, prima (`19aa63e`) e dopo (`9bed9b7`), 10 semi (50 per i negligenti del mercato): 136 righe di esiti su 136 identiche |

## Il crash trovato durante le misure, e la correzione

**Osservato: una volta sola.** Nella misura delle partite dopo il cambio (`574580f`), all'inizio di `market_whole_flight`, il programma è caduto. Non è tornato in circa 1450 ricariche della scena né in 3 minuti a macchina carica.

**La causa.** Un suono posizionato (`AudioStreamPlayer3D`) riscrive i volumi a ogni passo di fisica. Godot cancella i valori vecchi due fotogrammi dopo, contando che il thread audio li abbia già letti. In uno scenario un fotogramma dura decimi di millisecondo, e il thread audio può leggere memoria già liberata. La traccia, disassemblata, cade proprio nella copia di quei valori, e il sorgente di Godot 4.7 conferma lo schema.

**Provocato apposta**, con `gdb`: il solo thread audio trattenuto 20 ms in quel punto e la memoria liberata riempita di scarto, con il `SoundBoard` e la banca dei tetti in una scena vuota.

| | Crash | Letture trattenute |
|---|---|---|
| Prima della correzione (`574580f`) | 3 prove su 3 | entro la 2ª, la 6ª e la 15ª |
| Dopo (`9bed9b7`) | 0 prove su 4 | fra 775 e 869 per prova |

La traccia dei tre crash provocati ha in cima gli stessi due indirizzi di quello osservato.

**La correzione.** `SoundBoard` non usa più suoni posizionati: calcola la distanza quando il suono parte, con la curva del motore (`SoundSynth.DistanceDb`), e scrive il volume solo a suono fermo. Vale per tutte le banche. Anche il prologo ne aveva due (scasso e grido), con lo stesso rischio, mai visto. `ArchitectureTests.Nobody_uses_a_placed_audio_player` li vieta in script, scene e risorse; oggi non ce n'è nessuno. Nella milestone e nei task aperti li usava solo il `SoundBoard`.

**Nel gioco vero** il rischio era minimo ma non nullo: cresce senza sincronia verticale, quando i fotogrammi sono brevi.

## Proposta di voce per il Backlog: direzione dei suoni con i bus

La correzione toglie il destra e sinistra, che a uno stealth serve: sentire da che parte arriva un passo è informazione di gioco. È **provvisoria** per questo.

- **Che cosa:** tre bus per ogni categoria che ne ha bisogno (sinistra, centro, destra) con `AudioEffectPanner`; il `SoundBoard` sceglie il bus quando il suono parte, dall'angolo fra camera e origine.
- **Limite:** la direzione resta quella della partenza. Basta per suoni brevi; un suono lungo che si sposta va spezzato.
- **Stima:** 1 giornata: bus e regola pura con test (½), ascolto in cuffia e taratura (½). Cambia `default_bus_layout.tres` e il test S2 dei cinque bus.
- **Alternativa:** aspettare una correzione di Godot e tornare ai suoni posizionati. Va segnalato a monte: lo decide il committente.

## Immagini (intere, 1280 × 720)

| Cammina | Salta |
|---|---|
| ![](../img/1-cammina.jpg) | ![](../img/2-salta.jpg) |

| Scivola | Lo guardano |
|---|---|
| ![](../img/3-scivola.jpg) | ![](../img/4-lo-guardano.jpg) |

**A2, a occhio mio.** Le quattro sagome si distinguono, soprattutto per le mani chiare. Ma il ladro resta scuro su un tetto scuro: nei fotogrammi interi si vede che *fa qualcosa di diverso*, non sempre che cosa. In movimento dovrebbe aiutare. Lo giudica il playtest.

## Righe proposte per il Changelog

### Aggiunto
- CR-069: i suoni dei tetti e del mercato.
- CR-072 (parte 1): pose del corpo in salto e sulle tegole, tegole che rotolano, guardie che guardano il ladro.

### Corretto
- I puntini della sagoma non compaiono più sul corpo del ladro per colpa delle sue stesse vesti.

## Dubbi, scelte lasciate aperte, rischi

- **Il grido delle guardie nel prologo è quasi inudibile**, da prima: con la camera a 40 m e la sua curva (6 e 45 m) arriva circa 35 dB sotto. Non l'ho cambiato; conviene riguardarlo.
- **Nessuno ha ascoltato i suoni.** Ho misurato che ci sono, non che siano belli. Servono le cuffie del committente.
- **Da fermi il silenzio resta.** Suona solo ciò che succede. Un fondo di vento e città lo toglierebbe, ma l'ordine non lo elenca: lo propongo, non l'ho aggiunto.
- **La sagoma attraverso i muri** (`silhouette.gdshader`) cambia in tutto il gioco: chi sta a meno di 0,6 m dietro qualcosa di sottile può non mostrare il tratteggio. File non elencato nell'ordine; senza, le braccia riempivano il corpo di puntini.
- **La luce della lanterna non si gira** con la guardia: è quella che conta per il sensore, e girarla cambierebbe le partite. Fra lanterna disegnata e centro della luce ci può essere fino a circa un metro.
- **Gli arcieri** si girano come prima, solo quando tendono: ruotarli sposterebbe l'arco, quindi le frecce.
- **M2.19** usa ancora i numeri di generatore 8–10, ora presi dal Canale: li rinumero quando riallineo la diga.
