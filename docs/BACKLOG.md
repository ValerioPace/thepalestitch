# The Pale Stitch — Backlog

| | |
|---|---|
| Versione del documento | 1.0 |
| Riferito al software | 0.0.1, commit `b5b2eec` |
| Data | 21 novembre 2026 |
| Documenti collegati | [Architettura](tech/ARCHITECTURE.md) · [Technical Guide](tech/TECHNICAL_GUIDE.md) · [Changelog](../CHANGELOG.md) · [Design](design/01-prologo-video-schermate.md) |

Elenco unico di tutto il lavoro da fare sul software, nato dall'analisi della bozza 0.0.1. Le voci chiuse o in verifica riportano l'esito e come è verificato; le altre si riferiscono al codice della versione 0.0.1.

## Legenda

| Campo | Valori |
|---|---|
| **Tipo** | **FIX** difetto del codice esistente · **CR** change request: evoluzione necessaria per il gioco o per la qualità del software · **NTH** nice to have: integrazione desiderabile, non indispensabile |
| **Priorità** | **P1** blocca o falsa il gameplay, da fare subito · **P2** prossima milestone · **P3** pianificabile · **P4** quando capita |
| **Stima** | **XS** < 1 h · **S** ≤ ½ giornata · **M** 1–3 giornate · **L** 1–2 settimane · **XL** oltre |
| **Stato** | Aperta · Decisione richiesta · In corso · **In verifica** (implementata e coperta dalla verifica automatica, in attesa del playtest del committente) · Chiusa |

Le stime sono riferite al lavoro di sviluppo con il supporto di Claude, escluse produzione di asset artistici e audio.

## Riepilogo

| Id | Titolo | Tipo | Priorità | Stima | Stato |
|---|---|---|---|---|---|
| FIX-001 | Giocatore e guardia si attraversano | FIX | P1 | XS | Chiusa |
| FIX-002 | Scatti visivi su monitor oltre 60 Hz | FIX | P2 | S | Chiusa |
| FIX-003 | Un rumore può abbassare il sospetto della guardia | FIX | P2 | XS | Chiusa |
| FIX-004 | La campana cancella le istruzioni della serratura | FIX | P2 | S | Chiusa |
| FIX-005 | Bloccare l'input rende il personaggio meno visibile | FIX | P3 | S | Chiusa |
| FIX-006 | Formula del mascheramento sonoro duplicata | FIX | P3 | XS | Chiusa |
| FIX-007 | Rumori e raycast eseguiti fuori dal passo fisico | FIX | P3 | S | In verifica (M1.8) |
| FIX-008 | Cambi scena persi ed eccezioni silenziose | FIX | P3 | S | Chiusa |
| FIX-009 | Nomi dei tasti scritti nei testi del tutorial | FIX | P3 | S | Chiusa |
| FIX-010 | Animazioni dei suggerimenti sovrapposte | FIX | P4 | XS | Chiusa |
| FIX-011 | Codice inutilizzato | FIX | P4 | XS | Chiusa |
| FIX-012 | `CharacterProfile.Variant` oscura il tipo `Godot.Variant` | FIX | P4 | XS | Chiusa |
| FIX-013 | Percorso della guardia ricalcolato a ogni passo fisico | FIX | P4 | S | Chiusa |
| FIX-014 | Il livello si ricarica sopra il menu dopo la cattura | FIX | P2 | XS | Chiusa |
| FIX-015 | La guardia resta incastrata negli angoli del percorso | FIX | P2 | XS | In verifica |
| FIX-016 | Partite non ripetibili con lo stesso seme | FIX | P1 | S | Chiusa |
| FIX-017 | Avviso del motore tollerato nel `verify` (Jolt, Godot #110724) | FIX | P4 | XS | Aperta |
| FIX-018 | Crash del GC sui cambi di scena (`gchandle.is_released()`) | FIX | P1 | M | In verifica (M1.7) |
| FIX-019 | Divergenza non spiegata di `load_twelve_actors` dopo il banco del cortile | FIX | P4 | S | Sorvegliata (anomalia del motore) |
| FIX-020 | Casa del mercante non percorribile dalle guardie | FIX | P1 | S | In verifica (M2.5, passo 0) |
| FIX-021 | `section_start_is_deterministic` instabile dopo `playability_reference` nello stesso processo | FIX | P3 | S | Aperta |
| CR-001 | Edifici che coprono il personaggio | CR | P1 | M | In verifica (graybox: M2.11, M2.13; moduli in M2.3) |
| CR-002 | Suono che gira gli angoli e passa dalle porte | CR | P2 | L | Aperta |
| CR-003 | Interno della casa del mercante (prologo D–G) | CR | P1 | L | In verifica (la serva **approvata dal committente** il 31 dic 2026) |
| CR-004 | Serratura come minigioco in prima persona | CR | P2 | M | Aperta |
| CR-005 | Uccisione silenziosa e trasporto dei corpi | CR | P2 | L | Aperta |
| CR-006 | Salvataggio e "Riprendi" | CR | P2 | M | In verifica (M2.6 in memoria, M2.12 su disco, D-41, D-46) |
| CR-007 | Sistema audio | CR | P2 | L | In corso (prima parte in verifica, M2.10; voce, musica e volumi dopo) |
| CR-008 | Costanti uniche per i layer fisici | CR | P3 | S | Chiusa |
| CR-009 | Catalogo del personaggio come risorse dell'editor, con validazione | CR | P3 | M | Aperta |
| CR-010 | Disaccoppiare HUD, giocatore e mondo | CR | P3 | M | Chiusa |
| CR-011 | Test automatici e integrazione continua | CR | P2 | M | In corso (parte 1 chiusa) |
| CR-012 | Fissare la versione dell'SDK | CR | P3 | XS | Chiusa |
| CR-013 | Gamepad e navigazione dei menu da tastiera | CR | P3 | M | Aperta |
| CR-014 | Livelli guidati da dati: trigger, obiettivi, eventi | CR | P2 | L | In verifica (parte 1 M1.8, parte 2 M2.4) |
| CR-015 | IA delle guardie, seconda versione (epica) | CR | P2 | L | Aperta |
| CR-016 | Mesh di navigazione calcolata nell'editor | CR | P4 | XS | Aperta |
| CR-017 | Registro delle luci per il sensore | CR | P4 | S | Aperta |
| CR-018 | Doti dei mestieri e abilità Lama, Veleno, Nerbo | CR | P2 | L | Aperta |
| CR-019 | Modelli, animazioni e ritratti definitivi | CR | P2 | XL | Aperta (epica: CR-041…CR-045) |
| CR-020 | Pannello di debug della furtività | CR | P2 | S | Chiusa |
| CR-021 | Chiudere i percorsi che aggirano la ronda del prologo | CR | P1 | S | Chiusa |
| CR-022 | Furtivo a interruttore | CR | P1 | XS | Chiusa |
| CR-023 | Percezione per parti del corpo | CR | P1 | M | In verifica |
| CR-024 | Visione periferica e sguardi della guardia | CR | P1 | M | In verifica |
| CR-025 | Allerta che cresce con il tempo | CR | P1 | M | Chiusa |
| CR-026 | Ronda adattiva e ricerca nei vicoli | CR | P1 | M | Chiusa |
| CR-027 | Test di giocabilità automatici | CR | P1 | M | In verifica |
| CR-028 | Partite di riferimento seme per seme | CR | P1 | S | Chiusa |
| CR-029 | Test d'architettura sulle dipendenze | CR | P1 | S | Chiusa |
| CR-030 | Attore a componenti e cervello a stati | CR | P1 | L | Chiusa |
| CR-031 | Archetipi e profili dei sensi come risorse | CR | P1 | M | Chiusa |
| CR-032 | Separare il condiviso dalle scene | CR | P1 | M | Chiusa |
| CR-033 | Punti percepibili agganciati allo scheletro | CR | P2 | M | Decisione richiesta |
| CR-034 | Dinamiche di gruppo: allarme e inquietudine condivisi | CR | P2 | M | In verifica (M1.7, trappola M2.5) |
| CR-035 | Budget di prestazioni e scenario di carico | CR | P2 | S | In verifica (M1.7) |
| CR-036 | Il bestiario: nuovi archetipi sugli stessi componenti | CR | P2 | XL | Aperta |
| CR-037 | Partite automatiche su larga scala con controlli di integrità | CR | P2 | M | Aperta |
| CR-038 | Ronde multiple e ricognizione verso le zone di sospetto | CR | P3 | L | Aperta |
| CR-039 | Bibbia visiva e scena di lookdev | CR | P2 | M | In verifica (M2.1; stile da approvare sul PC) |
| CR-040 | Luce visibile coerente con la luce di gioco | CR | P2 | M | Aperta |
| CR-041 | Pipeline degli asset 3D | CR | P2 | M | Decisione richiesta (D-20) |
| CR-042 | Kit modulare di Harrowmere | CR | P2 | L | Decisione richiesta (D-24) |
| CR-043 | Graybox articolato con scheletro umanoide | CR | P2 | M | Aperta |
| CR-044 | Protagonista e guardia: modelli, tinte e volti | CR | P2 | XL | Decisione richiesta (D-20, D-23) |
| CR-045 | Sistema di animazione | CR | P2 | L | Decisione richiesta (D-25) |
| CR-046 | Transizioni, regia e filmati in-engine | CR | P2 | L | Decisione richiesta (D-27) |
| CR-047 | Atmosfera ed effetti visivi | CR | P3 | M | Aperta |
| CR-048 | Budget di rendering e livelli di qualità | CR | P2 | S | Decisione richiesta (D-28) |
| CR-049 | Regressione visiva con immagini di riferimento | CR | P3 | S | Aperta |
| CR-050 | Salto, tegole, assi e discesa sui tetti | CR | P1 | M | In verifica (M2.7, M2.15) |
| CR-051 | Economia e debito del capitolo 1 | CR | P2 | L | Aperta |
| CR-052 | Dialoghi con scelte e conseguenze | CR | P2 | L | Aperta |
| CR-053 | Notorietà e civili che riconoscono il protagonista | CR | P2 | M | Aperta |
| CR-054 | Cani e olfatto: inseguimento nelle fogne | CR | P2 | L | Aperta |
| CR-055 | Documenti da esaminare e tabellone delle prove | CR | P3 | M | Aperta |
| CR-056 | Mesh di navigazione cotta dal kit (`NavigationBaker`) | CR | P3 | S | Aperta |
| CR-057 | Controllo della forma dell'area raggiungibile | CR | P3 | S | Aperta |
| CR-058 | Portata di `SceneSeparationTests` (mesh a runtime, `GridMap`, scene di `dev/`) | CR | P3 | S | Aperta |
| CR-059 | Gestione della memoria degli oggetti transitori (sensi, raggi, oggetti di scena) | CR | P3 | M | Aperta |
| CR-060 | La trappola F come prova vera | CR | P1 | M | In corso (M2.24) |
| CR-061 | Scenari indipendenti dalla lingua del sistema (cultura invariante nel `ScenarioRunner`) | CR | P3 | XS | Aperta |
| CR-062 | Suoni sintetizzati residenti per tutto il gioco (ADR-022) | CR | P4 | S | Aperta |
| CR-063 | Salute e fatica | CR | P1 | M | In verifica (fatica M2.7, salute M2.14) |
| CR-064 | Frecce, arcieri e inseguitori | CR | P1 | M | In verifica (M2.14) |
| CR-065 | Il Canale, momento H | CR | P1 | L | In corso (M2.16, M2.19) |
| CR-066 | Il prologo definitivo: corpi, animazioni, interni, luce, testi | CR | P1 | XL | Aperta (dopo la bozza completa) |
| CR-067 | Capacità che si rivelano, per mestiere | CR | P2 | L | Aperta (motivi da discutere) |
| CR-068 | Tetti che si leggono | CR | P1 | S | In verifica (M2.17; A6 sul PC) |
| CR-069 | Suono della fuga: corde, frecce, grida, chiusino | CR | P2 | S | Aperta |
| CR-070 | Corpo a corpo: bastone, ratti, spada, resa | CR | P1 | L | In corso (M2.20, M2.21) |
| CR-071 | Il dubbio diventa un gesto: la guardia guarda dietro il riparo | CR | P3 | M | Aperta, senza urgenza (D-64) |
| CR-072 | Tetti e mercato: il rumore ha conseguenze, corpo leggibile | CR | P1 | M | In corso (M2.25) |
| FIX-022 | Difetti del video del 31 dicembre 2026: segni tra i piani, superficie del primo piano, frecce, HUD, studio buio, suggerimenti, puntatore | FIX | P1 | M | In corso (M2.23) |
| NTH-001 | Menu opzioni | NTH | P3 | M | Aperta |
| NTH-002 | Accessibilità | NTH | P3 | M | Aperta |
| NTH-003 | Livelli di difficoltà | NTH | P4 | S | In corso (dati e profili fatti in M1.6; resta il menu) |
| NTH-004 | Il volto cambia le reazioni dei personaggi | NTH | P3 | M | Decisione richiesta |
| NTH-005 | Riepilogo della missione | NTH | P4 | S | Aperta |
| NTH-006 | Telemetria per i playtest | NTH | P4 | M | Aperta |
| NTH-007 | Altre lingue | NTH | P4 | S | Aperta |
| NTH-008 | Modalità foto | NTH | P4 | S | Aperta |
| NTH-009 | Integrazione con una piattaforma di distribuzione | NTH | P4 | M | Aperta |
| NTH-010 | Saltare il prologo per i giocatori esperti | NTH | P4 | S | Decisione richiesta |

## Ordine di lavoro

La pianificazione per milestone e task, con le decisioni da prendere prima di ciascuna milestone e il quadro di avanzamento, è nel [Piano dei task](PLAN.md). Le voci chiuse prima del 28 novembre 2026 citano le iterazioni 1 e 2 (milestone M0).

---

## FIX — Difetti

### FIX-001 · Giocatore e guardia si attraversano

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P1 | XS | `shared/player/Player.tscn`, `shared/actors/Watchman.tscn` |

**Problema.** Il giocatore può camminare attraverso la guardia, e la guardia attraverso il giocatore.

**Causa.** Il giocatore sta sul layer 2 e ha maschera 1 (solo il mondo); la guardia sta sul layer 3 e ha maschera 1. Nessuno dei due ha l'altro nella propria maschera, quindi `MoveAndSlide` non li considera ostacoli.

**Proposta.** Maschera del giocatore = mondo + guardie (1 + 4 = **5**); maschera della guardia = mondo + giocatore (1 + 2 = **3**). Da valutare se la guardia debba spingere il giocatore o fermarsi.

**Criteri di accettazione.**
- Il giocatore non può sovrapporsi alla guardia da nessuna direzione.
- La guardia in ronda non attraversa il giocatore fermo.
- La guardia continua a vedere il giocatore "a contatto" (regola dei 1,3 m).

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Maschere 5 e 3, nomi in `PhysicsLayers.PlayerMask`/`GuardMask`. La guardia si ferma contro il giocatore, non lo spinge. Verifica: test `ProjectConfigTests`, scenario `player_cannot_cross_guard`.

### FIX-002 · Scatti visivi su monitor oltre 60 Hz

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P2 | S | `project.godot`, `CameraRig`, `PlayerController` |

**Problema.** Giocatore e guardia si muovono 60 volte al secondo (passo fisico), la camera li insegue a ogni frame disegnato. Su un monitor a 120 o 144 Hz alcuni frame mostrano il personaggio fermo e altri spostato di un passo intero: il movimento appare a scatti.

**Proposta.** Attivare l'interpolazione fisica (`physics/common/physics_interpolation = true`): il motore disegna i corpi in una posizione interpolata tra due passi fisici. Chiamare `ResetPhysicsInterpolation()` quando un nodo viene teletrasportato (ricomincio del livello). Verificare che la camera segua la posizione interpolata.

**Criteri di accettazione.** A 144 Hz, camminando in linea retta, nessuno scatto visibile del personaggio rispetto allo sfondo.

**Esito** (iterazione 1, T-1.5, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Interpolazione fisica attiva, `physics_jitter_fix` a 0; camera e nodi mossi a ogni frame esclusi; la camera segue la posizione interpolata. Verifica: scenario `motion_is_smooth_at_144hz` (variazione 0,00 contro 1,18 senza interpolazione), test di configurazione.

### FIX-003 · Un rumore può abbassare il sospetto della guardia

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P2 | XS | `Watchman.OnNoise` |

**Problema.** `Suspicion = Min(0,9; Max(Suspicion, 0,4 + 0,3 × vicinanza))`. Se il sospetto era già 0,95, sentire un rumore lo porta a 0,9: un indizio in più rende la guardia **meno** sospettosa. Inoltre la vicinanza è calcolata dal piede della guardia, mentre la prova d'udito parte dagli occhi.

**Proposta.** `Suspicion = Max(Suspicion, Min(0,9; 0,4 + 0,3 × vicinanza))`, e usare la stessa posizione (gli occhi) in entrambi i calcoli.

**Criteri di accettazione.** Test unitario: con sospetto iniziale 0,95 un rumore vicino lascia il sospetto ≥ 0,95.

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Formula in `StealthRules.SuspicionAfterHearing`, distanza misurata dalle orecchie. Verifica: test unitari.

### FIX-004 · La campana cancella le istruzioni della serratura

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P2 | S | `Hud.ShowHint`, `Hud.SetBell`, `PrologueLevel.UpdateBell` |

**Problema.** Le istruzioni della serratura sono un suggerimento permanente. Se la campana suona mentre si scassina, il suo suggerimento (6 s) le sostituisce e poi svanisce: il giocatore resta senza istruzioni.

**Proposta.** Due canali distinti nell'HUD: suggerimenti di **contesto** (permanenti, legati a un'azione in corso) e **notifiche** temporanee. In alternativa, una pila di suggerimenti con priorità che ripristina il precedente alla scadenza.

**Criteri di accettazione.** Scassinando durante un rintocco, alla fine della notifica della campana le istruzioni della serratura sono di nuovo visibili.

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Due canali nell'HUD: `SetContextHint` e `Notify`. Verifica: scenario `lock_hint_survives_bell`.

### FIX-005 · Bloccare l'input rende il personaggio meno visibile

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P3 | S | `PlayerController._PhysicsProcess`, `UpdateVisibility` |

**Problema.** Quando `InputLocked` è vero (serratura, prima persona libera, cattura) l'andatura diventa *Furtivo* e la visibilità viene moltiplicata per 0,75. Scassinare rende quindi più difficili da vedere, ed è un effetto collaterale non dichiarato.

**Decisione** (D-03, 21 novembre 2026): visibilità neutra, ×1,0. Si implementa insieme a CR-022 con uno stato "in azione" separato dall'andatura.

**Criteri di accettazione.** Il fattore di visibilità durante un'azione in prima persona è quello deciso e configurabile dall'Inspector.

**Esito** (iterazione 1, T-1.2, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Risolta con CR-022: lo stato *Immobile* ha visibilità ×1,0 (D-03). Verifica: scenario `sneak_is_a_toggle`.

### FIX-006 · Formula del mascheramento sonoro duplicata

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P3 | XS | `NoiseBus.Emit`, `PlayerController.UpdateFootsteps` |

**Problema.** La riduzione dovuta al rumore ambientale (`1 − 0,6 × AmbientMask`) è scritta sia in `NoiseBus` sia in `PlayerController`, con il valore 0,6 ripetuto. Cambiandone uno solo, la barra del rumore dell'HUD smetterebbe di corrispondere a ciò che sentono le guardie.

**Proposta.** Un metodo pubblico `NoiseBus.Masked(float radius)` usato da entrambi; `Emit` restituisce il raggio effettivamente emesso.

**Criteri di accettazione.** Il valore 0,6 compare in un solo punto del codice.

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `NoiseBus.Masked` è l'unico punto; `Emit` restituisce il raggio emesso e la barra del rumore lo usa. Verifica: test unitari di `StealthRules`.

### FIX-007 · Rumori e raycast eseguiti fuori dal passo fisico

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P3 | S | `PrologueLevel.UpdateLock`, `NoiseBus`, `Watchman.OnNoise` |

**Problema.** I rumori della serratura sono emessi da `_Process`. Gli ascoltatori reagiscono subito con dei raycast, quindi le interrogazioni fisiche avvengono fuori da `_PhysicsProcess`. Oggi funziona perché la fisica gira sul thread principale; si romperebbe attivando la fisica su un thread separato, e rende il comportamento dipendente dagli FPS.

**Proposta.** Spostare la logica della serratura in `_PhysicsProcess`; in generale, far accodare i rumori a `NoiseBus` e consegnarli all'inizio del passo fisico successivo.

**Criteri di accettazione.** Nessun raycast eseguito fuori da `_PhysicsProcess` (verificabile con un controllo in debug).

**Esito** (M1, task M1.8, 12 dicembre 2026; *In verifica*, si chiude con il playtest a 60 e 144 Hz alla chiusura di M1). Serratura (`LockInteraction`) e campana (`AmbientNoiseSource`) avanzano nel passo fisico; l'ordine campana → serratura è dato da `process_physics_priority` (−2, −1); `NoiseBus` invariato (arbitrato del PM). Scenari `noises_are_emitted_in_physics` (0 rumori fuori dal passo fisico, prima 9 in tre partite) e `lock_time_is_fps_independent` (90 passi fisici a 60 e 144 Hz). Partite di riferimento identiche su Windows e Linux, banco a 50 semi invariato (46/50, negligenti 0/50).

### FIX-008 · Cambi scena persi ed eccezioni silenziose

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P3 | S | `SceneRouter.GoTo` |

**Problema.** (1) Una richiesta di cambio scena durante una dissolvenza viene scartata senza avvisi. (2) Il metodo è `async void`: un'eccezione al suo interno non arriva a nessuno e può lasciare `_busy` a vero, bloccando ogni cambio scena successivo. (3) Se il caricamento fallisce, la vecchia scena ricompare senza spiegazioni.

**Proposta.** Ricordare l'ultima richiesta ed eseguirla al termine della transizione in corso; `try/finally` per riportare sempre `_busy` a falso; registrare gli errori con `GD.PushError`.

**Criteri di accettazione.** Due chiamate ravvicinate portano alla seconda destinazione; un percorso inesistente produce un errore nel pannello Output e il gioco resta utilizzabile.

**Esito** (iterazione 1, T-1.5, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Coda dell'ultima richiesta, `try/catch/finally`. Verifica: scenario `scene_requests_are_not_lost`.

### FIX-009 · Nomi dei tasti scritti nei testi del tutorial

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P3 | S | `strings.csv` (`HINT_MOVE`, `HINT_LOOK`, `HINT_LOCKPICK`), `Hud` |

**Problema.** I suggerimenti dicono "WASD", "Ctrl", "E", "S", "V" in chiaro. Il prompt d'interazione invece legge il tasto reale dalla Input Map. Con tasti rimappati o con un gamepad i suggerimenti mentirebbero.

**Proposta.** Segnaposto nei testi (`{interact}`, `{move}`) sostituiti dall'HUD con `Hud.KeyLabel`.

**Criteri di accettazione.** Cambiando il tasto di `interact` nella Input Map, il suggerimento della serratura mostra il nuovo tasto.

**Esito** (iterazione 1, T-1.2, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Segnaposto `{azione}` e `{move}` riempiti da `Hud.FillKeys`. Verifica: test `LocalizationTests` (nessun tasto in chiaro, segnaposto validi), scenario `hint_keys_are_bound_keys`.

### FIX-010 · Animazioni dei suggerimenti sovrapposte

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P4 | XS | `Hud.FadeHint` |

**Problema.** Ogni comparsa o scomparsa di un suggerimento crea un nuovo tween sulla stessa proprietà senza fermare il precedente. Due chiamate ravvicinate producono un'opacità contesa.

**Proposta.** Conservare il tween in un campo e chiamare `Kill()` prima di crearne uno nuovo.

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Un solo tween, fermato con `Kill()`.

### FIX-011 · Codice inutilizzato

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P4 | XS | `GameState.HasProfile`, `SceneRouter.Boot` |

**Problema.** `HasProfile` viene scritto ma mai letto; la costante `SceneRouter.Boot` non è mai usata. (I valori `NoiseKind.Impact` e `Voice` sono inutilizzati ma previsti da CR-005 e CR-015: restano.)

**Proposta.** Rimuoverli, oppure usare `HasProfile` per avvisare quando il prologo viene avviato senza personaggio (F6 dall'editor).

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Rimossi `GameState.HasProfile` e `SceneRouter.Boot`.

### FIX-012 · `CharacterProfile.Variant` oscura il tipo `Godot.Variant`

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P4 | XS | `CharacterProfile`, `CharacterCreation`, `PlayerController` |

**Problema.** Dentro `CharacterProfile` il nome `Variant` indica la proprietà della tinta, non più il tipo `Godot.Variant` del motore. Oggi compila, ma il primo uso di `Variant` come tipo in quella classe darebbe un errore poco comprensibile, e chi legge confonde i due concetti.

**Proposta.** Rinominare la proprietà in `Dye` e il record in `DyeDef` (anche le chiavi `VARIANT_` possono restare).

**Esito** (iterazione 1, T-1.1, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `VariantDef` → `DyeDef`, `Variant()` → `Dye()`, `VariantId` → `DyeId`. Le chiavi di testo `VARIANT_*` restano invariate.

### FIX-013 · Percorso della guardia ricalcolato a ogni passo fisico

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P4 | S | `Watchman.StepTowards` |

**Problema.** `_agent.TargetPosition = target` viene assegnato 60 volte al secondo; il `NavigationAgent3D` ricalcola il percorso a ogni assegnazione. Con una guardia è irrilevante, con venti diventa un costo.

**Proposta.** Assegnare la meta solo quando cambia di più di 0,5 m.

**Esito, prima parte** (M1, task M1.3, 28 novembre 2026; *In verifica*). `LocomotionComponent` riassegna la meta solo quando cambia (`RetargetDistance` = 0): l'agente di Godot ricalcola il percorso a ogni assegnazione, anche dello stesso punto, quindi in ronda e in perlustrazione il calcolo passa da 60 al secondo a uno per tratto. Partite di riferimento identiche. Con la soglia di 0,5 m cambia un seme su dieci di `careless_torch` (misurato): la seconda parte si valuta in M1.6, quando le partite si rigenerano comunque.

**Esito, seconda parte** (M1, task M1.6, 8 dicembre 2026; **Chiusa** dopo il playtest del committente). `RetargetDistance` = 0,5 m, con le partite rigenerate insieme agli altri cambi di gameplay di M1.6 (Guida §22.6).

---

### FIX-014 · Il livello si ricarica sopra il menu dopo la cattura

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P2 | XS | `PrologueLevel.cs`, `Boot.cs` |

**Problema.** Trovato dal banco di scenari (iterazione 1). Dopo il banner "Visto", se il giocatore apre la pausa ed esce al menu prima dei 4 secondi, il prologo si ricarica da solo sopra il menu; con il codice ripulito dal motore, compare anche un'eccezione `ObjectDisposedException`.

**Causa.** Il ritardo usava `GetTree().CreateTimer()`: un timer dell'albero, che sopravvive al cambio di scena e poi richiama il livello già liberato.

**Esito** (iterazione 1, T-1.5, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Timer figli della scena (metodo `After`), che muoiono con il livello; stesso schema in `Boot`. Regola registrata come ADR-014. Verifica: scenario `caught_then_quit_stays_in_menu`, confermato fallire sul codice precedente.

---

### FIX-015 · La guardia resta incastrata negli angoli del percorso

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P2 | XS | `shared/actors/Watchman.tscn` (`NavAgent`) |

**Problema.** Trovato dagli scenari dell'iterazione 2: andando a indagare oltre la pila di casse, la guardia restava ferma contro lo spigolo, per sempre.

**Causa.** I punti del percorso calcolato stanno circa 0,5 m sopra il pavimento (altezza delle celle della mesh di navigazione). L'agente misura la distanza dagli angoli in 3D: con 0,5 m di dislivello non scende mai sotto la soglia di 0,5 m, quindi un angolo non risulta mai raggiunto e la guardia vi si appoggia contro.

**Esito** (iterazione 2, 28 novembre 2026; stato *In verifica*). `path_height_offset = 0,5` sull'agente: le distanze tornano orizzontali. Verifica: scenario `far_glimpse_lengthens_the_round` (la guardia raggiunge il punto d'indagine e i nascondigli).

---

### FIX-016 · Partite non ripetibili con lo stesso seme

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P1 | S | `TorchFlicker.cs`, `ScenarioContext.cs`, `PlayabilityBench.cs` |

**Problema.** Trovato costruendo le partite di riferimento (CR-028): due esecuzioni del banco con gli stessi semi davano storie diverse e, in un caso, esito opposto. D-10 promette che lo stesso seme ripete la stessa partita.

**Cause.** (1) Il tremolio delle torce e della lanterna usava un generatore casuale non legato al seme (`GD.Randf`, identificativo dell'istanza) e avanzava con i fotogrammi disegnati: la luce, che è gameplay, cambiava a ogni esecuzione e con la frequenza del monitor. (2) Negli scenari, il punto del ciclo tra fotogrammi disegnati e passi fisici al momento del caricamento dipendeva dagli scenari eseguiti prima.

**Esito** (28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Tremolio dal seme della partita (`RunSeed.For(percorso del nodo)`) e nel passo fisico; caricamento degli scenari allineato al ciclo di 12 fotogrammi; giocatore automatico che ragiona in passi fisici. Due `verify` completi consecutivi: partite identiche. Banco a 50 semi: 92 % (prima 94 %, con le torce casuali). Regole scritte nella Guida §29.4.


---

### FIX-017 · Avviso del motore tollerato nel `verify` (Jolt, Godot #110724)

| Tipo | Priorità | Stima | Componenti |
|---|---|---|---|
| FIX | P4 | XS | `tools/verify.ps1`, `tools/verify.sh`, Guida §29 |

**Problema.** Il motore stampa un avviso del pool di lavoro di Jolt (Godot #110724) che non dipende dal nostro codice. Il `verify` fallisce su ogni riga `WARNING`, quindi la revisione 3 di M1.6 lo tollera: solo nel testo esatto, contato e riportato.

**Proposta.** Togliere l'eccezione appena una versione di Godot corregge il difetto.

**Criteri di accettazione.** Con la versione corretta di Godot il `verify` è verde senza eccezioni.
---

## CR — Change request

### CR-001 · Edifici che coprono il personaggio

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| CR | P1 | M | Decisione richiesta |

**Contesto.** Nella vista isometrica le case alte nascondono il personaggio nei vicoli. Oggi l'unico rimedio è ruotare la camera. In un gioco stealth vedere il proprio personaggio è essenziale.

**Opzioni.**
1. **Sagoma attraverso i muri:** il personaggio, quando è coperto, si vede come silhouette colorata (secondo passaggio di rendering senza test di profondità).
2. **Muri che svaniscono:** gli edifici tra camera e personaggio diventano trasparenti o vengono tagliati con un cerchio attorno al giocatore (shader con posizione del giocatore).
3. **Tetti che si scoperchiano:** entrando in un edificio, il suo tetto e la facciata verso la camera spariscono.

Le opzioni 2 e 3 sono complementari (la 3 serve comunque per gli interni del mercante, CR-003).

**Criteri di accettazione.** In nessun punto del prologo il giocatore perde di vista il proprio personaggio senza ruotare la camera.

### CR-002 · Suono che gira gli angoli e passa dalle porte

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | L |

**Contesto.** Il suono oggi viaggia in linea retta e ogni muro lo attenua del 55 %. Non esiste il concetto di porta aperta, e un rumore dietro l'angolo di un vicolo aperto è attenuato come se ci fosse un muro.

**Proposta.** Calcolare la distanza **lungo la mesh di navigazione** (il percorso che il suono farebbe nell'aria) e confrontarla con il raggio; trattare porte e finestre come *portali* con un proprio fattore di passaggio (aperta 1,0, chiusa 0,3). Mantenere il metodo attuale come approssimazione per i rumori lontani.

**Criteri di accettazione.** Un passo dietro l'angolo di un vicolo aperto si sente quanto all'aperto; una porta che si apre aumenta il raggio udibile nella stanza accanto.

### CR-003 · Interno della casa del mercante (prologo D–G)

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| CR | P1 | L | Aperta |

**Contesto.** Il graybox finisce alla serratura. Il design prevede: scale che scricchiolano, buco della serratura, il mercante già morto con la bocca cucita, il cadavere che gira la testa, la trappola della ronda, la fuga dai tetti.

**Dipendenze.** CR-001 (opzione 3) per gli interni, CR-004 per la serratura, una prima versione dell'arrampicata per la fuga.

**Premessa narrativa** confermata il 21 novembre 2026 (vedi il [documento di design](design/01-prologo-video-schermate.md)). **Storyboard degli interni approvato l'8 dicembre 2026 (D-11)** nel [Design n. 4](design/04-prologo-interni.md), con il lavoro di M2 in quattro fette (P1–P4) e la nuova CR-050 per i tetti. Resta da scegliere la soluzione di CR-001 per gli interni (D-01).

### CR-004 · Serratura come minigioco in prima persona

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | M |

**Contesto.** Oggi scassinare è "tieni premuto E". La prima persona esiste per le azioni che contano: dovrebbero chiedere abilità al giocatore.

**Proposta.** Minigioco a perni: muovendo il mouse si cerca il punto in cui il perno cede; ogni errore produce un rumore di tipo `Tool`. L'abilità Dita allarga la zona giusta e riduce il rumore degli errori.

### CR-005 · Uccisione silenziosa e trasporto dei corpi

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | L |

**Proposta.** Interazione alle spalle di una guardia ignara → passaggio in prima persona → uccisione con durata e rumore dipendenti da Lama. Il corpo diventa un oggetto trasportabile (Nerbo riduce la lentezza) e un **indizio**: una guardia che vede un corpo passa direttamente all'allarme o a una ricerca. Richiede `NoiseKind.Impact` e una prima versione della CR-015.

### CR-006 · Salvataggio e "Riprendi"

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | M |

**Proposta.** Salvataggio in `user://saves/` in formato JSON con numero di versione: profilo del personaggio, livello, punto di controllo, stato degli oggetti persistenti. Punti di controllo all'inizio di ogni sezione; nessun salvataggio libero (**D-12, 8 dicembre 2026**), accanto a una difficoltà che non concede attese indefinite (CR-038, D-22). Nel prologo: ingresso nella casa del mercante e inizio della trappola ([Design n. 4](design/04-prologo-interni.md) §4); servono già in M2, prima del menu «Riprendi». Il pulsante "Riprendi" del menu si attiva se esiste un salvataggio.

**Criteri di accettazione.** Chiudere il gioco dopo la creazione del personaggio e riaprirlo permette di riprendere con lo stesso personaggio; un file di salvataggio di una versione precedente viene migrato o rifiutato con un messaggio.

### CR-007 · Sistema audio

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | L |

**Proposta.** Bus audio (Master, Musica, Effetti, Voce, Ambiente); passi con suono diverso per superficie collegati allo stesso evento di `NoiseBus`; campana, voce narrante del video (inglese e italiano), musica del menu. Il suono reale e il rumore di gioco devono restare coerenti: un passo più forte deve anche **sentirsi** più forte.

### CR-008 · Costanti uniche per i layer fisici

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | S |

**Contesto.** I numeri dei layer (1, 2, 4, 8, 16) sono scritti nelle scene e in `NoiseBus.WorldMask`. Un errore, come quello di FIX-001, è difficile da vedere.

**Proposta.** Classe statica `PhysicsLayers` con costanti nominate (`World`, `Player`, `Guards`, `Interactables`, `Surfaces`) e maschere composte; un test che confronta i valori con `[layer_names]` di `project.godot`; layer e maschere dei nodi principali impostati da codice in `_Ready`, o almeno verificati.

**Esito** (iterazione 1, T-1.4, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `Core/PhysicsLayers` è l'unica fonte nel codice; i test confrontano nomi in `project.godot` e valori nelle scene.

### CR-009 · Catalogo del personaggio come risorse dell'editor, con validazione

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | M |

**Proposta.** Trasformare `TradeDef`, `CostumeDef`, `VariantDef`, `VisageDef` in classi `Resource` con `[GlobalClass]` e proprietà `[Export]`: ogni mestiere e costume diventa un file `.tres` modificabile dall'Inspector senza programmare. Validazione all'avvio: sei abilità tra 1 e 5, somma 16, Id univoci, chiavi presenti nel CSV, almeno una tinta per costume. Un Id sconosciuto nel profilo deve produrre un errore, non un ripiego silenzioso.

### CR-010 · Disaccoppiare HUD, giocatore e mondo

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | M |

**Contesto.** L'HUD interroga giocatore e guardie a ogni frame; `PlayerController` e `SurfaceZone` si conoscono a vicenda (dipendenza circolare tra i namespace `Player` e `World`).

**Proposta.**
- Un bus di eventi di gioco (`GameEvents`: visibilità cambiata, sospetto cambiato, allarme, obiettivo) a cui l'HUD si iscrive.
- Interfacce piccole al posto dei tipi concreti: `ISurfaceSink` implementata dal giocatore, `IPerceivable` per tutto ciò che una guardia può vedere (giocatore, corpi, porte aperte).
- Obiettivo: nessun ciclo tra namespace, HUD dipendente solo dagli eventi.

**Esito** (M1, task M1.5, 28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `IPerceivable` (in `Senses`, estende `IBodyPoints`; gruppo `perceivable`) implementata dal giocatore: la percezione delle guardie non conosce più `PlayerController`. `GameEvents` in `Core` (stato del giocatore per l'HUD, sospetto, allarme, attore uscito): l'HUD dipende solo da `Core`, il livello riceve l'allarme da qualunque attore. `ISurfaceWalker` in `LevelKit`: il ciclo `Player` ↔ `LevelKit` non esiste più; nessun ciclo tra namespace. Otto regole d'architettura nuove sui confini dentro `shared/`; scenario `hud_follows_game_events`. Verifica: partite di riferimento identiche, banco a 50 semi 46/50 (92 %), `verify` verde (127 test, 89 controlli). `ObjectiveTracker` e gli obiettivi come eventi restano a CR-014 (M1.8).

### CR-011 · Test automatici e integrazione continua

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | M |

**Proposta.**
1. **Test unitari** (xUnit) in un progetto separato per la logica pura: formule di `CharacterProfile`, mascheramento di `NoiseBus`, validazione del catalogo, aggiornamento del sospetto (estratto in una funzione pura).
2. **Test di scena** con GdUnit4 per C#: il giocatore non attraversa i muri, la guardia entra in indagine a un rumore vicino, il cambio di lingua aggiorna la creazione personaggio.
3. **Smoke test** senza finestra: avvio di ogni scena principale per alcuni secondi con controllo degli errori nell'output.
4. **CI** su GitHub Actions: compilazione, test, smoke test a ogni push su `develop` e a ogni pull request.

**Criteri di accettazione.** Una pull request che rompe la compilazione o un test viene segnalata in rosso.

**Esito** (iterazione 1, T-1.3, novembre 2026; stato *In verifica*). **Parte 1 chiusa** (28 novembre 2026): test unitari (`tests/ThePaleStitch.Tests`, 44 casi), banco di 11 scenari, mappa di raggiungibilità, `tools/verify`. Esecutore in stile xUnit senza pacchetti, perché l'ambiente di Claude non raggiunge NuGet (ADR-011). **Parte 2 aperta:** xUnit vero, test di scena, CI su GitHub Actions.

### CR-012 · Fissare la versione dell'SDK

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | XS |

**Proposta.** Un file `global.json` in `thepalestitch_project/` che richiede l'SDK 10 (`"rollForward": "latestFeature"`): chi clona il progetto riceve un errore chiaro invece del problema incontrato all'installazione. Aggiornare il README con i prerequisiti (fatto in questa consegna).

**Esito** (iterazione 1, T-1.3, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `global.json` alla **radice del repository** (vale per il gioco e per i test), SDK 10.0.100 o successivo.

### CR-013 · Gamepad e navigazione dei menu da tastiera

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | M |

**Proposta.** Associare a ogni azione anche i comandi del gamepad; movimento analogico (oggi `GetVector` lo supporta già); gestione del focus in tutti i menu, in particolare nella creazione personaggio dove i pulsanti sono generati da codice; icone dei tasti nell'HUD in base all'ultimo dispositivo usato.

### CR-014 · Livelli guidati da dati: trigger, obiettivi, eventi

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | L |

**Contesto.** `PrologueLevel` contiene logica valida solo per quel livello: soglie sulla coordinata X per il tutorial, campana, serratura, fine livello. Ogni nuovo livello richiederebbe una classe nuova.

**Proposta.** Componenti riusabili configurati nell'editor: `TutorialTrigger` (area che mostra un suggerimento), `ObjectiveTracker`, `AmbientNoiseSource` (la campana come nodo con inviluppo configurabile), `LevelExit`. La classe del livello si riduce a collegare questi componenti, o sparisce.

**Esito della parte 1** (M1, task M1.8, 12 dicembre 2026; *In verifica* fino al playtest di M1). Kit in `shared/level_kit/`: `PatrolRoute`, `SearchPointSet` (base comune `PointSetNode`, contratto con la guardia invariato), `AmbientNoiseSource`, `TutorialTrigger`, `ObjectiveTracker`, `LockInteraction` con `ILockpicker`; regole pure in `shared/level_kit/rules/`. `PrologueLevel` collega soltanto, senza `_Process`; `dev/scenes/KitSmoke.tscn` funziona senza script di livello. Scena di gioco separata dalla scena visiva (`prologue_visual.tscn`, `SceneSeparationTests`, ADR-021). Area raggiungibile 385 m², partite identiche. Restano per la parte 2 (M2.4): `LevelAttempt`, `InteriorZone`, uscita del livello.

### CR-056 · Mesh di navigazione cotta dal kit

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | S |

**Contesto** (rapporto M1.8 §7.1). Senza script di livello nessuno cuoce la mesh di navigazione: in `KitSmoke` la guardia va dritta al punto. **Proposta.** Un componente del kit (`NavigationBaker`) che cuoce la mesh dai collider statici all'avvio del livello. Da valutare insieme a `LevelAttempt` in M2.4.

### CR-057 · Controllo della forma dell'area raggiungibile

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | S |

**Contesto** (rapporto M1.8 §7.3). `prologue_reachability` confronta area e punti irraggiungibili, non la forma. **Proposta.** Confronto con una mappa di riferimento salvata, con tolleranza in celle. Utile da M2.3 (vestizione) in poi.

### CR-058 · Portata di `SceneSeparationTests`

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P3 | S |

**Contesto** (rapporto M1.8 §7.4). Il test non vede mesh create a runtime, `GridMap`, `SoftBody3D`, né le scene di `dev/` (`KitSmoke` mescola mesh e collider). **Proposta.** Estenderlo con la corsia Resa (M2.3 o M3), insieme alla separazione per gli attori (rilievo C-3 della verifica del 12 dicembre).

### CR-015 · IA delle guardie, seconda versione (epica)

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | L |

**Contenuto.** La parte più urgente è stata separata in CR-023 (percezione per parti del corpo), CR-024 (visione periferica e sguardi), CR-025 (allerta nel tempo) e CR-026 (ronda adattiva). Restano qui:
- Stati in più: *Ricerca* (dopo aver perso di vista il giocatore, controlla i nascondigli vicini), *Ritorno* alla ronda, *Allerta* (dopo un'indagine resta più attenta per un po').
- Comunicazione tra guardie: chi dà l'allarme lo propaga a quelle che lo sentono.
- Filtro dei rumori per tipo e sorgente: i passi di un'altra guardia non devono far indagare.
- Ronde con tempi d'attesa e direzioni dello sguardo per ogni tappa.
- Separare la logica in una macchina a stati esplicita (una classe per stato) testabile.

### CR-022 · Furtivo a interruttore

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | XS | Playtest del committente, 21 novembre 2026 |

**Richiesta.** Il furtivo non si mantiene tenendo premuto Ctrl o C: si attiva con una pressione e resta attivo finché il giocatore non preme di nuovo. La corsa resta *tenuta premuta*: è un'azione consapevolmente rischiosa.

**Specifica.**
- Azione `sneak` in modalità interruttore; lo stato è mostrato dall'HUD (già presente: *Furtivo* / *Al passo*).
- L'andatura imposta dal giocatore è separata dallo stato "bloccato in un'azione": chiude anche FIX-005.
- Tenendo Shift si corre; al rilascio si torna nel furtivo scelto (decisione D-04).
- Durante un'azione in prima persona la visibilità è neutra, ×1,0 (decisione D-03).

**Criteri di accettazione.** Una pressione di C attiva il furtivo, una seconda lo disattiva; rilasciare il tasto non cambia nulla; durante la serratura l'andatura memorizzata non viene persa.

**Esito** (iterazione 1, T-1.2, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). C e Ctrl alternano il furtivo; Shift tenuto corre e al rilascio torna l'andatura scelta (D-04); stato *Immobile* durante le azioni. Verifica: scenario `sneak_is_a_toggle`.

### CR-023 · Percezione per parti del corpo

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | M | Playtest del committente, 21 novembre 2026 |

**Problema.** La guardia controlla un solo punto (il petto) con un solo raggio, e usa una visibilità media del personaggio. Una spalla illuminata che sporge da un riparo non esiste per lei.

**Richiesta.** La guardia può cogliere un riflesso di luce su una spalla o su una gamba. Vedere il busto in luce produce un **allarme immediato**, non un sospetto graduale.

**Specifica.**
- Punti del corpo campionati: testa, busto, spalla sinistra e destra, anca, ginocchio sinistro e destro. In furtivo i punti si abbassano con la postura.
- Per ogni punto: linea di vista dagli occhi della guardia (raycast) e luce in quel punto (il `LightSensor` misura per punto invece che in media).
- **Busto** visibile e illuminato sopra soglia nel cono focale → **allarme istantaneo**: la guardia riconosce il volto, è game over (decisione D-05).
- **Spalla, braccio o gamba** visibili e illuminati → **forte sospetto, non certezza**. La guardia ha un tempo di reazione reale (non sa se ha visto un ladro o un bagliore), ma è in tensione: cambia lo schema della ronda e gira bruscamente la testa verso vicoli e nascondigli (CR-024, CR-026).
- Costume e abilità Ombra agiscono sulla soglia di ogni punto, come oggi sul totale.

**Criteri di accettazione.** Scenari automatici: busto in luce a 6 m davanti → allarme; solo spalla in luce dietro uno spigolo → sospetto e rotazione verso lo spigolo; tutto in ombra e accovacciato → nessuna reazione.

**Esito** (iterazione 2, T-2.2, 28 novembre 2026; stato *In verifica*). Sette punti del corpo che seguono la postura (`Rules/PerceptionRules.Body`); il sensore misura la luce per punto; la guardia giudica busto e arti separatamente: busto illuminato (salienza ≥ 0,30) entro 10 m nel cono focale → allarme immediato; arto illuminato → sospetto subito ad almeno 0,6, mai oltre 0,9, la guardia si ferma e fissa il punto; ombre scure → sospetto lento, proporzionale al distacco dal buio e doppio se in movimento. Verifica: test `PerceptionRulesTests`, scenari `lit_torso_in_cone_is_instant_alarm` (allarme in 0,05 s a 7 m) e `lit_shoulder_is_strong_suspicion` (solo la spalla: sospetto 0,85, nessun allarme).

### CR-024 · Visione periferica e sguardi della guardia

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | M | Playtest del committente, 21 novembre 2026 |

**Problema misurato.** Con le regole attuali un personaggio **fermo**, anche in piedi e illuminato dalla lanterna, è invisibile se sta di fianco o dietro la guardia oltre 1,3 m: fermo non fa rumore, e l'andatura conta solo dentro il cono di 76°. Avvicinandosi camminando, invece, la guardia lo sente a circa 4,5 m e lo scopre in mezzo secondo (prova del 21 novembre 2026).

**Specifica.**
- **Visione periferica:** un secondo cono, ampio (circa ±100°) e corto (circa 6 m), che non dà allarmi: coglie movimento e riflessi, e fa voltare la guardia.
- **Sguardi spontanei:** durante ronda e soste la guardia si gira a guardare indietro o di lato. La frequenza è casuale ma cresce con il tempo trascorso e con l'allerta (CR-025).
- **Preavviso:** prima di voltarsi la guardia si ferma per una frazione di secondo e alza la lanterna. È ciò che rende la difficoltà leggibile e quindi "non impossibile" (D-06).
- Stare in piedi e illuminati a pochi metri da una guardia non è mai sicuro; accovacciati nell'ombra lo è per poco.

**Criteri di accettazione.** Scenario: giocatore fermo e in piedi a 2 m dietro la guardia, nel cono della lanterna → scoperto entro un tempo massimo da definire (D-06); stesso scenario accovacciato nell'ombra → sopravvive almeno al primo sguardo, se si allontana nel preavviso.

**Esito** (iterazione 2, T-2.3, 28 novembre 2026; stato *In verifica*). Cono focale allungato a 20 m; periferia di ±90° (elmo con nasale) e 6 m, che fa voltare senza allarmare; **presenza** ravvicinata da ogni lato (2,5 m in piedi, 1,0 m in furtivo, non attraverso i muri); sguardi spontanei esponenziali, media 10 s (5 s se insospettita), limitati tra 2,5 e 25 s, metà verso i nascondigli; ogni sguardo e ogni reazione con preavviso di 0,6 s (si ferma, alza la lanterna, `?` ocra), poi scatto a 9 rad/s (D-06). Seme per tentativo (`Core/RunSeed`, D-10). I due casi dei playtest del 21 e 28 novembre ora finiscono con l'allarme (0,65 s e 0,95 s); accovacciati dietro le casse si resta nascosti. Verifica: scenari `standing_beside_guard_is_caught`, `standing_behind_crate_is_caught`, `crouched_behind_crate_survives`, `glances_are_warned_and_seeded`. La frequenza degli sguardi legata al sospetto è provvisoria: la governerà il livello di allerta di CR-025.

### CR-025 · Allerta che cresce con il tempo

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | M | Playtest del committente, 21 novembre 2026 |

**Richiesta.** Se il giocatore se la prende troppo comoda, il rischio che la guardia si volti e lo veda dev'essere reale e aumentare nel tempo.

**Specifica.** Un livello di **allerta** per guardia, distinto dal sospetto istantaneo:
- sale lentamente con il tempo passato nel livello (dopo un periodo di grazia), con ogni rumore sentito, con ogni riflesso colto; scende molto lentamente;
- governa frequenza degli sguardi, ampiezza dei coni, guadagno della vista e comportamento della ronda (CR-026);
- modello continuo o a gradini: decisione D-07.

**Criteri di accettazione.** Con un percorso fisso, la probabilità di essere scoperti misurata dal test automatico (CR-027) cresce con il ritardo con cui il percorso viene eseguito.

**Esito** (M1, task M1.6, 8 dicembre 2026; **Chiusa** dopo il playtest del committente). Quattro livelli d'allerta (D-07) che salgono con il tempo, dopo una grazia e fino a un tetto, e con indagini, scatti di testa e spaventi; governano sguardi, cono focale, guadagno della vista, soste e passo di ronda. Tutto parametrico su difficoltà e avanzamento (D-22): numeri in `watch_awareness.tres`, `watch_alert_*.tres` e nei profili di difficoltà. Indugio a *normale* nel prologo: 92 / 96 / 82 / 54 % a 0 / 90 / 180 / 270 s; a 180 s *principiante* 98 %, *normale* 82 %, *difficile* 0 %. Il contatto resta al guadagno base (~0,63 s a ogni grado). A *difficile* con avanzamento 1 il percorso dell'indugio finisce per tempo scaduto, non per cattura: accettato dal committente (8 dicembre 2026) perché fermarsi tre minuti porta alla caccia, come vuole D-22; un percorso che misuri la cattura in caccia è in CR-037.

### CR-026 · Ronda adattiva e ricerca nei vicoli

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | M | Playtest del committente, 21 novembre 2026 |

**Richiesta.** Una guardia insospettita allunga la ronda; con forti sospetti entra nei vicoli.

**Specifica.**
- Livelli di comportamento legati all'allerta: *calmo* (ronda normale), *inquieto* (soste più lunghe, sguardi frequenti), *sospettoso* (ronda estesa con tappe aggiuntive), *in caccia* (perlustra i nascondigli: vicolo, dietro il carro, angoli bui).
- Le tappe aggiuntive e i punti di perlustrazione sono dati del livello (marcatori nella scena) o calcolati: decisione D-08.
- Entrando in un vicolo la guardia lo illumina con la lanterna: il nascondiglio diventa una trappola se il giocatore ci resta.

**Criteri di accettazione.** Nel prologo, con allerta *in caccia*, la guardia percorre il vicolo fino al fondo; con allerta *calmo* non ci entra mai.

**Prima parte** (iterazione 2, 28 novembre 2026; *In verifica*): stato *Perlustrazione*. Se durante un'indagine il sospetto ha superato 0,5, la guardia visita fino a 3 nascondigli entro 12 m dall'indizio (marcatori `SearchPoints` disposti a mano, D-08: imbocco e fondo del vicolo, lati del carro, delle casse e dei barili, cancello e cortile), entrando nei vicoli e spazzando con la lanterna, poi torna alla ronda. Verifica: scenari `far_glimpse_lengthens_the_round` e `search_points_are_reachable`. **Resta** la ronda estesa per livello di allerta (con CR-025).

**Esito, seconda parte** (M1, task M1.6, 8 dicembre 2026; **Chiusa** dopo il playtest del committente). Da *sospettosa* la guardia fa tappe ai nascondigli vicini a ogni punto di ronda, a rotazione; *in caccia* lascia la ronda (stato `Hunt`) e visita tutti i nascondigli a ciclo, vicolo compreso fino in fondo, a ogni difficoltà; da *calma* non entra mai nel vicolo. Regole in `ReconRules`; scenari `calm_guard_never_enters_alley`, `hunting_guard_walks_alley_to_the_end`, `suspicious_round_has_extra_stops`.

### CR-027 · Test di giocabilità automatici

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P1 | M |

**Scopo.** Misurare la regola "difficile, non impossibile" invece di affidarsi alla sensazione. Un "giocatore automatico" esegue percorsi scritti nel livello, senza finestra, molte volte con semi casuali diversi:
- **percorso di riferimento**, eseguito con la tempistica giusta: deve riuscire in almeno una percentuale stabilita (D-09);
- **percorsi negligenti** (in piedi nella luce, troppo lento, dentro il cono): devono fallire quasi sempre.

Il risultato è un piccolo rapporto con percentuali di successo e tempo medio. Fa parte della verifica di ogni modifica all'IA. Si appoggia a CR-011 e riprende gli scenari già usati nelle analisi del 21 novembre 2026.

**Esito** (28 novembre 2026, *In verifica*). Banco attivo (`dev/PlayabilityBench.cs`, Guida §29.3). I tre percorsi negligenti falliscono 10 su 10. Il percorso di riferimento è la sequenza trovata dal committente nel playtest (cassa, cambio di lato, corsa finale): riesce nel **94 %** dei 50 tentativi, D-09 rispettata, nessun ritocco a guardia o livello (D-15). La prima strategia scritta da Claude (barili) si fermava al 58 %.

### CR-028 · Partite di riferimento seme per seme

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | S | Roadmap, guardrail G2 |

**Proposta.** Il banco di giocabilità salva per ogni percorso e seme l'esito e la storia del tentativo (`dev/golden/*.json`, versionati). Il `verify` confronta: in un rifacimento puro devono essere identici (D-21); un cambiamento voluto si accetta rigenerando i file, con il commit che lo dichiara.

**Criteri di accettazione.** Cambiare di proposito una soglia della percezione fa fallire il confronto e indica quali semi sono cambiati.

**Esito** (M1, task M1.1, 28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `dev/GoldenRuns.cs`; file in `dev/golden/<piattaforma>/`; confronto stretto sulla stessa piattaforma, statistico tra piattaforme diverse; `--update-golden` per registrarle. Collaudo: alzando apposta di 0,03 la soglia di luce, il `verify` segnala i semi cambiati (2 su 10 nel riferimento, 10 su 10 nei negligenti). Ha fatto emergere FIX-016.

### CR-029 · Test d'architettura sulle dipendenze

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | S | Roadmap, guardrail G5 |

**Proposta.** Test unitari che scandiscono sorgenti e scene: `Rules` non usa Godot; nulla sotto `shared/` usa namespace o percorsi `res://` di `levels/`; i componenti non conoscono `PlayerController` (dopo CR-010). Regole elencate in un solo file, leggibili.

**Esito** (M1, task M1.2, 28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `tests/ThePaleStitch.Tests/Tests/ArchitectureTests.cs`, sette regole (Architettura §3): ogni script in un modulo noto; namespace uguale alla cartella; `Rules` senza Godot; `shared/` senza `Frontend`, `Levels`, `Dev` né i loro percorsi; scene e risorse di `shared/` che puntano solo a `shared/`; livelli indipendenti dal front end, dagli strumenti e tra loro; front end senza strumenti di sviluppo. La regola sui componenti e `PlayerController` arriva con M1.5 (CR-010), quando esisterà `IPerceivable`.

### CR-030 · Attore a componenti e cervello a stati

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | L | Committente, 28 novembre 2026 |

**Richiesta.** Separare le logiche comportamentali condivise dalle scene e dai personaggi del prologo; varianti di guardie che ereditano i tratti di ricognizione e aggiungono altre azioni (template, composizione, polimorfismo); istanziare facilmente attori simili o identici.

**Proposta.** Architettura §13.3–13.4: `Actor` con componenti (percezione, consapevolezza, sguardo, movimento, lanterna, segno) e `Brain` con metodo modello e stati come classi (D-16). `Watchman` diventa `WatchBrain` più una composizione. Rifacimento puro: partite di riferimento identiche (CR-028).

**Esito** (M1, task M1.3, 28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `Actor` (componenti figli scanditi in ordine fisso, nessun callback proprio), `PerceptionComponent` (percetti), `AwarenessComponent`, `GazeComponent`, `LocomotionComponent`, `LightCarrierComponent`, `MarkComponent`; `Brain` con metodo modello `Perceive → Appraise → Decide → Idle → Act`; `WatchBrain` con gli stati `PatrolState`, `InvestigateState`, `SearchState`, `AlarmState`. `Watchman` resta come facciata con i dati dell'istanza. Nuova regola d'architettura: tra le parti dell'attore solo i sensi conoscono il giocatore. Verifica: partite di riferimento identiche seme per seme, banco a 50 semi 46/50 (92 %, come prima), `verify` verde (83 test, 81 controlli).

### CR-031 · Archetipi e profili dei sensi come risorse

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | M | Roadmap, guardrail G4 |

**Proposta.** `SenseProfile`, `AwarenessProfile`, `GazeProfile`, `ArchetypeDef` come risorse dell'editor (D-17). L'istanza in scena dice solo quale archetipo è e dove agisce. Una variante è una copia della risorsa.

**Esito** (M1, task M1.4, 28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). `shared/actors/archetypes/`: classi `SenseProfile`, `AwarenessProfile`, `GazeProfile`, `ArchetypeDef` senza valori predefiniti nel codice; file `watch_senses.tres`, `watch_awareness.tres`, `watch_gaze.tres`, `watchman.tres` con i valori di prima; `Actor.Archetype`; componenti e cervello leggono dal vivo dai profili. Validazione all'avvio (`ArchetypeDef.Validate`, errori nel pannello Output) e scenario `archetypes_are_valid`. Test: `ArchetypeTests` (tabella ufficiale dei valori) e una regola d'architettura che vieta numeri esportati nei componenti. Verifica: partite di riferimento identiche, banco a 50 semi 46/50 (92 %). La prima parte di CR-009 (catalogo del personaggio come risorse) non è stata toccata: segue lo stesso schema quando si farà.

### CR-032 · Separare il condiviso dalle scene

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P1 | M | Committente, 28 novembre 2026 |

**Proposta.** Struttura `shared/` e `levels/` dell'Architettura §13.9, verificata da CR-029 (D-18). Lo spostamento conserva i `.uid` e non cambia nessuna partita.

**Esito** (M1, task M1.2, 28 novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). 57 file spostati con `git mv` (con `.uid` e `.import`) in `shared/`, `frontend/`, `levels/prologue/`, `dev/`; namespace rinominati (`AI` → `Actors`, `Stealth` → `Senses`, `World` → `LevelKit` e `Levels.Prologue`, `Intro` e le schermate di `UI` → `Frontend`). I percorsi delle schermate passano da `SceneRouter` a `Frontend.Routes`; il condiviso esce con `SceneRouter.GoHome()` e `Restart()`. Verifica: `verify` verde (82 test, 81 controlli), **partite di riferimento identiche** seme per seme, nessun errore all'importazione.

### CR-033 · Punti percepibili agganciati allo scheletro

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P2 | M | Committente: «il raycast che batte su una spalla dovrebbe prevedere una spalla e un braccio» |

**Proposta.** Con i modelli veri (CR-019) i punti di `IPerceivable` si legano alle ossa dello scheletro (`BoneAttachment3D`): spalla e braccio, gomito, mano, anca, ginocchio, piede, testa, petto. Più punti dove serve, ognuno con classe *busto/arto*. Il resto della percezione non cambia (guardrail G7). Prima dei modelli, un graybox articolato (corpo con arti separati) fa già da contratto.

**Criteri di accettazione.** La spalla illuminata vista dalla guardia è la stessa che il giocatore vede illuminata a schermo; banco rimisurato entro D-09.

### CR-034 · Dinamiche di gruppo: allarme e inquietudine condivisi

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | M |

**Proposta.** Architettura §13.7: `AlertNetwork` per fazione; grida sul `NoiseBus`; una guardia che vede un'altra indagare alza la propria allerta; nascondigli non controllati due volte. Tutto passa dai sensi: nessuna telepatia. Prima parte nell'iterazione 3 (due guardie in una scena di prova); resto con il bestiario. Assorbe la parte "comunicazione tra guardie" di CR-015.

**Esito della parte 1** (M1, task M1.7, 12 dicembre 2026; *In verifica* fino al playtest di M1). `AlertNetwork` e `GroupRules`: grida sul `NoiseBus` all'ingresso in caccia e all'allarme, l'alleato va al punto del grido; contagio a vista di un gradino fino a *sospettoso*; passi dei compagni ignorati; nessuna conoscenza del giocatore (`GroupArchitectureTests`). Sentinella solo dati (`sentry.tres`, CR-036). Cortile di prova `GroupYard`: riferimento 49/50, negligenti 0/50 a 50 semi.

### CR-035 · Budget di prestazioni e scenario di carico

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | S |

**Proposta.** Scenario con 12 attori attivi e il giocatore in movimento; misura del tempo per passo fisico di percezione, sensore di luce e navigazione; budget scritti nella Guida e controllati dal `verify` con margine. Base per CR-017 e per le scene di gruppo.

**Esito** (M1, task M1.7, 12 dicembre 2026; *In verifica*). Scenario `load_twelve_actors` (nove guardie in ronda e tre sentinelle, 30 s): budget nel `verify` di 1,3 raggi medi per attore per passo e picco 72; misurati 0,850 e 48 su Linux. Millisecondi riportati e non controllati (0,41 ms medi per attori e sensi sulla macchina cloud); sul PC di riferimento nel rapporto del passo 5.

### FIX-018 · Crash del GC sui cambi di scena

| Tipo | Priorità | Stima |
|---|---|---|
| FIX | P1 | M |

**Problema** (verifica finale di M1.7, 12 dicembre 2026). Una scena ricaricata trovava una guardia senza archetipo, poi il motore si interrompeva (`FATAL gchandle.is_released()`): corsa tra il finalizzatore del GC e la cache delle risorse su risorse con script C#, latente almeno dalla base di M1.7. **Esito** (*In verifica*, si chiude con il playtest di M1: menu → prologo → cattura → menu più volte, su Windows). `SceneRouter.ChangeScene` svuota la coda dei finalizzatori prima di ogni cambio di scena; archetipi, profili e `DifficultyDef` residenti (`Core.ResidentResources`); scenario `scene_reload_survives_gc`, test `Scene_changes_go_through_the_router_only`; ADR-022, Architettura §13.11, Guida §29.6.

### FIX-019 · Divergenza non spiegata di `load_twelve_actors`

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| FIX | P4 | S | **Sorvegliata**: anomalia del motore, non difetto del progetto (committente, 13 dicembre 2026) |

**Problema** (passo `qualita-3c` di M1.7). Eseguito subito dopo `group_playability_reference`, lo scenario di carico divergeva nella prima delle due corse interne: una sola guardia, al passo 1026, lancia un raggio di percezione in più; il resto (27 passi su 3600) è cascata. Stato globale del gioco, seme, fase dei fotogrammi e percorso del giocatore identici. Un caricamento di rodaggio dello stesso cortile la elimina: il meccanismo è nello stato interno del motore (probabilmente il server di navigazione o un'altra cache), non nel codice del gioco.

**Valutazione.** Nessun effetto sul gameplay: il giocatore non può percepire un raggio in più, e la guardia non diventa più forte né più stupida. Il rischio riguarda solo gli strumenti che si reggono sul determinismo (D-10): falsi rossi nel `verify` e partite segnalate non ripetibili. Finora non è mai comparsa nelle partite di riferimento né nel banco, su Windows e su Linux.

**Sorveglianza.** Il rodaggio resta in `dev/LoadScenario.cs`; le note diagnostiche (stato globale, fase, prima differenza, guardia) restano nel log. **Si riapre solo se** la divergenza compare in una partita di riferimento, nel banco o nella riproduzione di una partita segnalata. Riproduzione: briefing `docs/tasks/M1.7/sub/qualita-3c.md`, §c.

### FIX-020 · Casa del mercante non percorribile dalle guardie

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| FIX | P1 | S | **In verifica** (M2.5, passo 0, 16 dicembre 2026) |

**Problema** (rapporto Bloccato B-1 di M2.5). La mesh di navigazione ha `agent_radius` 0,5 ed è cotta con le porte chiuse: nessun varco da 1 m della casa era percorribile e in cima alla rampa la guardia si incastrava. **Correzione** (arbitrato del PM, revisione 1): `NavigationLink3D` per varchi e porte, attivati da `DoorLeaf` all'apertura; ostacolo di sola navigazione in cima alla rampa; scenario `house_guard_reachability`. `agent_radius` e strada invariati.

### FIX-021 · `section_start_is_deterministic` instabile dopo `playability_reference`

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| FIX | P3 | S | Aperta |

**Problema** (rapporti M2.5 e M2.12, controllo del PM del 16 dicembre). Eseguito nello stesso processo dopo `playability_reference`, il primo caricamento a `Middle` del cortile ha le guardie spostate di circa un tick (`(-9.952, -2.489)` contro `(-9.950, -2.500)`) e lo scenario fallisce; da solo e nel verify completo è verde. Riproduzione: `--scenario=playability_reference,section_start_is_deterministic`. Probabile stato che resta tra scenari (navigazione o tempo fisico). **Criterio:** verde in qualunque ordine di esecuzione; trovato lo stato, una regola che lo azzeri al cambio di scenario.

### CR-060 · La trappola F come prova vera

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| CR | P2 | M | Aperta (iterazione del prologo, scelta del committente del 16 dicembre 2026) |

In M2.5 il momento F è una scena di tensione: la mossa giusta è forzare subito l'imposta (revisione 4). Perché diventi una prova servono comportamenti nuovi, analizzati nei blocchi B-2…B-4 del rapporto M2.5: prima meta della caccia indicata dalla scena, rumore della forzatura che chiama tutta la casa, ronda del primo piano a fine caccia, forzatura più lunga; riferimento prudente (`trap_cautious`) da riportare nel banco con D-09.

### CR-061 · Scenari indipendenti dalla lingua del sistema

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| CR | P3 | XS | Aperta |

Su un PC italiano i numeri dei rapporti escono con la virgola e uno scenario confrontava tracce testuali (corretto in M2.12, passo 1b). Proposta: `CultureInfo.DefaultThreadCurrentCulture = InvariantCulture` all'avvio del `ScenarioRunner`, o una prova del verify con cultura italiana su Linux.

### CR-062 · Suoni sintetizzati residenti

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| CR | P4 | S | Aperta |

`SoundBoard` (M2.10) risintetizza la banca a ogni caricamento di scena (22–32 ms) e all'uscita attende fino a 200 ms i suoni in corso. Con ADR-022 i suoni generati sono dati globali: sintesi una volta, residenti; verificare che la ripartenza dopo una cattura non abbia scatti.

### CR-059 · Gestione della memoria degli oggetti transitori

| Tipo | Priorità | Stima | Corsia |
|---|---|---|---|
| CR | P3 | M | Gameplay (sensi); Livelli e Resa per gli oggetti di scena |

**Contesto** (rapporto M1.7 §8; Architettura §13.11, regola 5). Nei sensi si creano ancora oggetti a ogni raggio: `NoiseBus.AudibleRadius` crea per ogni rumore e ogni guardia un array di esclusione, una richiesta di raggio per ogni muro e il dizionario del risultato; `LightSensor` chiama `GetNodesInGroup` a ogni misura. Sono oggetti C# con una controparte nativa: alimentano il GC e la coda dei finalizzatori. Oggi non pesano (12 attori: 0,85 raggi per attore, circa 0,4 ms per passo), ma crescono con il numero di attori e di rumori.

**Linea approvata dal committente (13 dicembre 2026): prudenza e analisi.** Nessuna tecnica di gestione della memoria entra nel codice senza un problema misurato e una certificazione. L'object pooling, proposto dal committente, è un'**ipotesi da valutare in sede tecnica** (ordine di lavoro con misure e verifica di `qualita`), alla pari delle alternative, con i criteri qui sotto.

**Che cosa costa davvero.** In .NET gli oggetti C# di vita brevissima costano poco: il GC li raccoglie nella generazione più giovane. Nel nostro motore il costo sta in due categorie: oggetti con una parte nativa di Godot e un finalizzatore (richieste di raggio, array e dizionari dei risultati), che caricano la coda dei finalizzatori (la stessa dell'incidente di M1.7); nodi di scena (proiettili, effetti), che costano anche inserimento nell'albero e registrazione nella fisica.

**Opzioni da confrontare.**

| Opzione | Quando conviene | Rischi e costi |
|---|---|---|
| Nessun intervento | Le misure dicono che il costo è trascurabile (oggi, con 12 guardie) | — |
| Riuso di una sola istanza per servizio o componente (richiesta di raggio, array di esclusione, risultato) | Sensi e raggi: è quasi certamente la risposta per `NoiseBus` e `LightSensor` | Minimi: non cambia il ciclo di vita di nulla |
| Tipi valore (`struct`) e buffer riusati | Dati che vivono un istante (eventi di rumore, risultati intermedi) | Minimi; attenzione alle copie involontarie |
| Pool di nodi di scena | Molti oggetti di scena con vita breve e frequenza alta (frecce, dardi, effetti) | Stato residuo dopo il riuso (difetti e perdita di determinismo); memoria sempre occupata; politica di esaurimento; perdite mascherate; ciclo di vita legato alla scena (ADR-022); un reset da mantenere per ogni tipo |
| Proiettili come dati (elenco di posizioni, raggi per le collisioni, un solo nodo grafico `MultiMesh`) | Molti proiettili identici | Più lontano dagli strumenti dell'editor; codice dedicato |
| Impostazioni del GC (latenza, raccolte nei cambi di scena) | Ultima risorsa | Effetti globali e difficili da prevedere |

**Criteri di applicabilità del pooling** (devono valere tutti): problema misurato sul PC di riferimento (pause del GC o picchi del tempo per fotogramma), non solo previsto; oggetti di vita breve e frequenza alta; costo dominato da creazione e distruzione, non dall'uso; reset semplice e verificabile; numero massimo di oggetti contemporanei noto.

**Certificazione di qualunque tecnica adottata.**
1. Misure prima e dopo sul PC di riferimento: byte creati per passo (`GC.GetAllocatedBytesForCurrentThread`), numero e durata delle raccolte (`GC.CollectionCount`), tempo per fotogramma medio e nei picchi.
2. Partite di riferimento identiche seme per seme.
3. Per un pool: test che confronta un oggetto preso dal pool con uno appena creato, campo per campo; scenario di stress che esaurisce il pool; prelievo in ordine deterministico (G8); pool che appartiene alla scena e muore con lei.
4. Nessun «leaked at exit» e nessun oggetto di scena trattenuto dopo il cambio di scena (ADR-022); nessun `Dispose` o `Free` su ciò che non si possiede; i dati globali restano residenti (`ResidentResources`).

**Prossimo passo proposto.** Solo misura e riuso nei sensi (prime due righe della tabella), che non hanno controindicazioni; il resto si valuta quando un oggetto di scena transitorio entra nel gioco e le misure lo richiedono.

### CR-036 · Il bestiario: nuovi archetipi sugli stessi componenti

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | XL |

**Proposta.** Milestone M4. Archetipi previsti, ciascuno con i suoi scenari negligenti e di riferimento (guardrail G3):

| Archetipo | Riusa | Aggiunge |
|---|---|---|
| Sentinella | Tutto della guardia | Non lascia il posto (`SentryBrain`, solo dati e `Decide`); prova già in M1 (M1.7) |
| Mercenario | Sensi e consapevolezza della guardia | Combattimento, inseguimento, nessuna lanterna, più tenace nella ricerca |
| Berserk | Sensi ridotti | Carica (`ChargeState`), poca furtività propria, molto rumoroso |
| Zombie | Locomozione, udito potenziato | Niente vista a distanza, presenza molto ampia, sciame (`SwarmState`) |
| Negromante | Tutti i sensi, potenziati | Evocazione (`SummonState`), comando sugli altri attori, comportamento a obiettivi (rivalutare D-16) |

### CR-037 · Partite automatiche su larga scala con controlli di integrità

| Tipo | Priorità | Stima | Origine |
|---|---|---|---|
| CR | P2 | M | Committente, 28 novembre 2026 (10.000 partite per bug, compenetrazioni, fallimenti di gameplay) |

**Proposta.** Solo Godot (guardrail G11, [Registro degli strumenti §4.1](tech/TOOLCHAIN.md)): il banco gira in più processi paralleli per intervalli di semi; a ogni passo controlli deterministici su attori incastrati, compenetrazioni (`IntersectShape`), uscita dalla mesh di navigazione o dal perimetro, cadute, stati dell'IA bloccati, errori nel log. Ogni partita sospetta si salva con il seme e diventa un caso riproducibile. Rapporto riassuntivo con frequenze per tipo di errore e per zona del livello.

**Criteri di accettazione.** 10.000 partite del prologo in un tempo ragionevole su un PC normale; un difetto introdotto apposta (una cassa che compenetra un muro, una guardia senza uscita dall'indagine) viene trovato e riprodotto dal seme.

**Nota (8 dicembre 2026, rapporto M1.6 §7.1).** Aggiungere un percorso dell'indugio adatto alla caccia, che a *difficile* con avanzamento 1 misuri la cattura e non il tempo scaduto del giocatore automatico; valutare anche di spostare i tre indugi da 180 s fuori dal `verify` (rapporto §7.2).

### CR-038 · Ronde multiple e ricognizione verso le zone di sospetto

| Tipo | Priorità | Stima | Origine | Agente |
|---|---|---|---|---|
| CR | P3 | L | Committente, 8 dicembre 2026, dopo l'analisi della ronda a confronto con lo «Smart Patrol» (pianificazione a due livelli con heatmap, A* e Dijkstra) | `gameplay-ia`; `kit-di-livello` per i marcatori delle ronde e delle scorciatoie nei livelli |

**Quando.** Livelli successivi al prologo (da M2 in poi), dove ci sono più ronde, muri tra i nascondigli e percorsi alternativi. Nel prologo l'effetto sarebbe marginale.

**Contesto (analisi dell'8 dicembre 2026, ronda di M1.6).** Il sistema è già a due livelli: il cervello sceglie dove andare (ronda fissa, tappe da *sospettoso*, perlustrazione, caccia a ciclo del vicino più prossimo), la navigazione di Godot calcola il tragitto (A* sulla mesh). Mancano: un valore per ogni zona (tutti i nascondigli pesano uguale), le distanze di cammino nelle scelte del cervello (oggi sono in linea d'aria) e un costo sul tragitto (la guardia fa sempre la strada più breve).

**Proposta.**
1. **Ronde multiple.** Un livello può avere più ronde, per guardia o per gruppo, e una guardia può passare dall'una all'altra.
2. **Mappa del sospetto granulare e parziale.** Non una heatmap completa del livello, che costerebbe troppo con molte guardie (CR-035): solo le aree che hanno **davvero** insospettito la guardia, con un valore che sale con gli stimoli e decade nel tempo. Si nutre **solo** di ciò che la guardia ha percepito (`IPerceivable`, eventi, rumori, riflessi), mai della posizione reale del giocatore: nessuna guardia che bara.
3. **Scorciatoie al crescere del sospetto.** Più sale il sospetto, più la guardia (o le guardie, con CR-034) può lasciare la ronda e prendere scorciatoie possibili per raggiungere prima quelle aree: percorsi alternativi segnati nel livello, oppure costi di regione sulla mesh di navigazione (costo d'ingresso e di percorrenza di Godot), sempre penalità e mai costi negativi.
4. **Distanze di cammino** al posto di quelle in linea d'aria per scegliere i punti (più vicino, entro il raggio, ordine della caccia), calcolate una volta per tentativo.
5. **Peso parametrico (D-22).** Quanto la mappa del sospetto e le scorciatoie pesano sulle scelte dipende da difficoltà e avanzamento: è la ricognizione «sempre più pericolosa».

**Principi di gameplay (committente).**
- Sta al giocatore non insospettire troppo le guardie e non restare troppi minuti a «camperare» in un nascondiglio sicuro.
- «Difficile ma non impossibile»: il giocatore deve avere il tempo di osservare il comportamento delle guardie, ma questo tempo **non è indefinito**: dopo pochi minuti, non ore, deve muoversi e attuare la sua strategia (inquietudine che cresce con il tempo, CR-025 e D-22).
- **Il prologo fa eccezione** (committente, 8 dicembre 2026): è il tutorial e il giocatore sta imparando i meccanismi, quindi non deve provare frustrazione. Lì il tetto del solo tempo di D-22 resta (a *normale* si ferma a *sospettoso*, a *principiante* a *inquieto*), anche se così un nascondiglio lontano dalla ronda, come il buio a ovest, resta sicuro senza limite di tempo. Dal capitolo 1 il tempo non è più indefinito e un po' di frustrazione è normale: è un gioco di furtività e di impegno.
- Contro la frustrazione arriveranno i punti di salvataggio (CR-006).
- Restano: schema delle ronde leggibile e imparabile dal giocatore (D-09), determinismo con pareggi fissi e casualità solo da `Actor.Random` (G8), numeri nei `.tres` (G4).

**Criteri di accettazione (da dettagliare con il task).** In una scena con più ronde e almeno una scorciatoia, una guardia insospettita in un'area la raggiunge prima di quanto farebbe seguendo la ronda, e solo se ha percepito qualcosa lì; una guardia calma non la prende mai. Il banco per difficoltà resta entro D-09 e la gradualità di D-22; lo scenario di carico (CR-035) resta nel budget.

### CR-016 · Mesh di navigazione calcolata nell'editor

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P4 | XS |

**Proposta.** Calcolare la mesh con il pulsante *Bake NavigationMesh* dell'editor e salvarla nella scena, togliendo il calcolo da `PrologueLevel._Ready`. Conveniente quando i livelli diventeranno grandi; finché si lavora in graybox il calcolo all'avvio è più comodo.

### CR-017 · Registro delle luci per il sensore

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P4 | S |

**Proposta.** Le luci si registrano in un elenco quando entrano nell'albero (`_EnterTree`) e si cancellano quando escono. Il sensore considera solo quelle il cui raggio contiene il personaggio (griglia spaziale), invece di scorrere tutto il gruppo `stealth_light` tre volte per misura.

### CR-018 · Doti dei mestieri e abilità Lama, Veleno, Nerbo

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | L |

**Contesto.** Le quattro doti e tre abilità su sei sono oggi solo testo.

**Proposta.** Implementare ciascuna dove nasce la meccanica: Lama con CR-005, Nerbo con arrampicata e trasporto, Veleno con un primo oggetto consumabile (sonnifero) e l'avvelenamento di cibi e bevande. Ogni dote diventa un modificatore dichiarato nel catalogo.

### CR-019 · Modelli, animazioni e ritratti definitivi

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | XL |

**Proposta.** Pipeline degli asset: modelli in formato glTF importati in Godot, scheletro comune per protagonista e guardie, animazioni di camminata, furtivo, corsa, interazione. Tinte dei costumi applicate da shader (maschere di colore) invece che con materiali separati. Ritratti illustrati che rispettino la "regola del volto" del documento di design. `Mannequin.Apply` resta il punto d'aggancio.

**Pianificazione** (8 dicembre 2026). Diventa un'epica, divisa in CR-041 (pipeline), CR-042 (kit modulare), CR-043 (graybox articolato), CR-044 (protagonista e guardia), CR-045 (animazione); direzione e regole nel [Design n. 2](design/02-resa-grafica-animazione-regia.md).

### CR-020 · Pannello di debug della furtività

| Tipo | Priorità | Stima |
|---|---|---|
| CR | P2 | S |

**Proposta.** Con F3 (solo nelle build di debug): valori numerici di esposizione per ciascun punto di campionamento, raggi di rumore, cono visivo e sospetto di ogni guardia disegnati nel mondo, raycast di luce e vista come linee colorate. Indispensabile per tarare luce e suono, e il modo più rapido per **vedere** gli algoritmi della Technical Guide al lavoro.

**Esito** (iterazione 1, T-1.4, novembre 2026; **Chiusa** il 28 novembre 2026, dopo il playtest del committente). Autoload `DebugOverlay`, F3. Coni, cerchio di contatto, linea di vista, raggi di luce; pannello numerico. Verifica: scenario `debug_overlay_toggles`; controllo visivo nel playtest.

### CR-021 · Chiudere i percorsi che aggirano la ronda del prologo

| Tipo | Priorità | Stima | Stato |
|---|---|---|---|
| CR | P1 | S | **Chiusa** il 21 novembre 2026 |

**Richiesta.** Nessuna scorciatoia: il giocatore non deve poter aggirare il cortile e la ronda per arrivare alla serratura. Si chiude con muri, e le aree escluse non si costruiscono (principi di level design, §5.1 del documento di design).

**Analisi.** Calcolando la mesh di navigazione per un agente delle dimensioni del giocatore e cercando i percorsi dal punto di partenza, risultavano raggiungibili 2.713 m²: quasi tutto il terreno. Varchi trovati:
1. estremità ovest della strada, tra il muro di testa e la prima casa;
2. fondo del vicolo, aperto verso il retro delle case;
3. fessura di 2 m tra la casa centrale e quella a est;
4. fianchi del cortile, chiusi solo da muretti corti di 1,6 m che lasciavano passare ai lati.

**Soluzione.** In `levels/prologue/thepalestitch_prologue.tscn`, sotto `World`: tre nuovi corpi (`WestOutbuilding`, `AlleyEnd`, `LeanTo`) e due muri del cortile ridisegnati alti 3,5 m (`YardWallWest` da 0,5 × 5 m a 2 × 8 m, `YardWallEast` da 0,5 × 5 m a 2 × 13 m, fino al muro di testa est).

**Verifica.**
- Area raggiungibile dopo la modifica: 382 m², solo strada, vicolo cieco e cortile, con il cortile raggiungibile solo dal cancello.
- Nel gioco: spingendo il personaggio verso il vecchio varco del cortile, scivola lungo la facciata e non passa.
- Serratura, ronda della guardia e tutorial invariati; compilazione senza errori né avvisi.

---

## CR — Fronte D: resa grafica, animazione e regia

Voci aggiunte l'8 dicembre 2026 dal piano del [Design n. 2](design/02-resa-grafica-animazione-regia.md), che contiene i contratti con il gameplay (regole R1–R8), le ipotesi di software e i subagenti indicati nella colonna «Agente». Nessuna parte prima che le decisioni indicate siano prese.

### CR-039 · Bibbia visiva e scena di lookdev

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | M | M3 (bozza della bibbia in pre-produzione) | PM con il committente; `resa-grafica` per la scena | D-23, D-28 |

**Proposta.** Documento `design/03-bibbia-visiva.md` (palette, tratteggio legato alla luce, pozze di luce, nebbia di zona, silhouette, regola del volto, R1–R8) e una **scena di lookdev** in `dev/`: un vicolo con torcia, lanterna, luna, nebbia, il personaggio in tre andature e in tre condizioni di luce, una guardia. Lì si collaudano shader e funzioni nuove della 4.7 prima di usarli nei livelli.

**Criteri di accettazione.** Il committente approva la scena; in ogni punto della scena la densità del tratteggio cresce quando il `LightSensor` misura meno luce.

### CR-040 · Luce visibile coerente con la luce di gioco

| Tipo | Priorità | Stima | Milestone | Agente |
|---|---|---|---|---|
| CR | P2 (diventa P1 alla prima luce non graybox) | M | M2 prima parte, M3 seconda parte | `resa-grafica`, `qualita` |

**Contesto.** ADR-004: la luce di gioco è calcolata con raycast e tarata a occhio. Con materiali, GI e luci veri lo scarto può diventare un inganno (regole R1, R2).

**Proposta.**
1. *Controllo statico* nel `verify`: ogni luce che supera una soglia d'intensità in un'area giocabile è nel gruppo `stealth_light`; luce indiretta e ambiente entro un tetto.
2. *Sonde visive* sul PC del committente: una griglia di punti nel livello confronta la luminanza resa a schermo con la luce misurata dal sensore; rapporto degli scarti oltre tolleranza.
3. Nel pannello F3, vista sovrapposta «luce del sensore» per tarare a occhio.

**Criteri di accettazione.** Nel prologo vestito nessuna sonda supera la tolleranza; una luce decorativa aggiunta apposta sopra soglia fa fallire il controllo statico.

### CR-041 · Pipeline degli asset 3D

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | M | M3 | `asset-3d`, `qualita` | D-19, D-20; scheda di Blender |

**Proposta.** Blender → glTF 2.0 → Godot con le convenzioni del Design n. 2 §5 (scala, assi, nomi, suffissi d'importazione `-colonly` e `-occ`, `BoneMap` sul profilo umanoide), script di Blender senza finestra per esportare in blocco, post-importazione in C#, **validatore nel `verify`** (budget di triangoli, scala, ossa, collider, materiali di palette). Sorgenti `.blend` in git normale, senza Git LFS. Fonti CC0 elencate in `art/CREDITS.md`.

**Criteri di accettazione.** Un modulo esportato da Blender arriva nel gioco senza passi manuali; un asset fuori budget o senza collider fa fallire il `verify`.

### CR-042 · Kit modulare di Harrowmere

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | L | M2 prima parte (blockout con misure definitive), M3 seconda parte (modelli veri) | `asset-3d`, `kit-di-livello` | D-24 |

**Proposta.** Moduli su griglia (muri, angoli, tetti, porte, finestre, scale, travi, recinti, pavimentazioni) con collider semplici propri (R6), portali per porte e finestre pronti per CR-002, parti tagliabili per CR-001. In M2 i moduli sono blockout con le **misure definitive**, così il prologo e il capitolo 1 si costruiscono già con il kit; in M3 si sostituisce solo la mesh visiva.

**Criteri di accettazione.** Il prologo ricostruito con il kit ha la stessa area raggiungibile (382 m²) e le stesse partite di riferimento; sostituire la mesh visiva di un modulo non cambia nessuna partita.

### CR-043 · Graybox articolato con scheletro umanoide

| Tipo | Priorità | Stima | Milestone | Agente |
|---|---|---|---|---|
| CR | P2 | M | M3 (primo task di corpi veri) | `asset-3d`, `animazione`, `gameplay-ia` |

**Proposta.** Prima dei modelli d'autore, un corpo a segmenti (testa, busto, braccia, avambracci, mani, cosce, gambe, piedi) generato con uno script di Blender e agganciato al profilo umanoide di Godot. Fa da contratto per CR-033 (punti percepibili alle ossa) e da base per CR-045. Le altezze delle ossa nelle andature corrispondono alla tabella `PerceptionRules.Body`.

**Criteri di accettazione.** Protagonista e guardia usano lo stesso scheletro; scenario che confronta le ossa con `PerceptionRules.Body` per ogni andatura; banco rimisurato entro D-09 e D-22.

### CR-044 · Protagonista e guardia: modelli, tinte e volti

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | XL (dipende dagli asset) | M3 | `asset-3d`, `resa-grafica`; committente o artista per i modelli d'autore | D-20, D-23 |

**Proposta.** Parte di CR-019. Modelli low-poly nei budget del Design n. 2 §3.2; quattro costumi con tinte da maschera di colore (shader `dye_mask`, `Mannequin.Apply` resta l'aggancio); sei volti con dettaglio in texture e decalcomanie (regola del volto); braccia per la prima persona; guardia con lanterna che coincide con la `SpotLight3D` di gioco. Ritratti illustrati (Krita) al posto di `PortraitCard`.

**Criteri di accettazione.** Nessun pezzo da scacchiera nelle scene di gioco (criterio di M3); tinte e volti scelti nella creazione del personaggio si vedono in gioco; banco entro D-09.

### CR-045 · Sistema di animazione

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | L | M3 | `animazione`, `gameplay-ia` | D-25 |

**Proposta.** `AnimationTree` con locomozione (*Immobile*, *Furtivo*, *Al passo*, *Di corsa*) fusa sulla velocità reale, strato superiore (lanterna, attrezzi), azioni singole (preavviso, scatto, scassinare, uccisione, trasporto), aggiunte (respiro, tensione) e correzioni dello scheletro (piedi, sguardo, mani). Animazioni guidate dagli **eventi** del cervello (R5), nessun *root motion*, tempo del passo fisico (R4). Tabella eventi → animazione nel Design n. 2 §6.2.

**Criteri di accettazione.** Partite di riferimento identiche prima e dopo l'animazione, a punti percepibili invariati; il gesto del preavviso sta dentro gli 0,6 s di D-06 (scenario sui tempi); retargeting della stessa animazione su protagonista e guardia.

### CR-046 · Transizioni, regia e filmati in-engine

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | L | M2 prima parte, M3–M5 filmati tra i capitoli | `regia`, `kit-di-livello` | D-27, D-11 |

**Proposta.**
1. **Libreria di transizioni** (shader: cucitura, inchiostro, sudario) scelta in `SceneRouter.GoTo`; il nero resta quello predefinito.
2. **Passaggio isometrica → prima persona** in tre tempi, con durata dichiarata (R7).
3. **Sequenze come dati** su `AnimationPlayer`: inquadrature, attori, sottotitoli, audio, eventi; `IntroShot` diventa un caso particolare.
4. Componente **`ScriptedBeat`** nel kit di livello per i momenti scritti (il cadavere che gira la testa, la trappola della ronda).
5. Filmati tra i capitoli in-engine (ADR-003).

**Criteri di accettazione.** Il video iniziale rifatto come sequenza dura e si vede come oggi; un momento del prologo D–G si regola nell'editor senza codice; il passaggio alla prima persona ha la durata dichiarata, misurata da uno scenario.

### CR-047 · Atmosfera ed effetti visivi

| Tipo | Priorità | Stima | Milestone | Agente |
|---|---|---|---|---|
| CR | P3 | M | M3 prima parte, M4 seconda parte | `resa-grafica` |

**Proposta.** Nebbia volumetrica per zona, polvere e braci, pioggia, decalcomanie (sporco, sangue sobrio), verde malato del soprannaturale, segni sopra la testa delle guardie nello stile della cucitura; in M4 evocazioni e demoni. Ogni effetto rispetta R2 (non illumina il buio) e ha un costo misurato (R8).

### CR-048 · Budget di rendering e livelli di qualità

| Tipo | Priorità | Stima | Milestone | Agente | Decisioni |
|---|---|---|---|---|---|
| CR | P2 | S | M3 (misure), M5 (menu) | `resa-grafica`, `qualita` | D-28 |

**Proposta.** Budget di millisecondi GPU e CPU, triangoli visibili, chiamate di disegno, luci con ombre per scena, misurati sullo scenario di carico (CR-035) con i corpi veri sul PC di riferimento; profili *Basso*, *Medio*, *Alto* che cambiano solo la resa, mai la luce di gioco; più tardi l'uscita HDR della 4.7 come opzione.

**Criteri di accettazione.** Il prologo vestito e lo scenario con 12 guardie stanno nel budget sul PC di riferimento; cambiare profilo non cambia nessuna partita.

### CR-049 · Regressione visiva con immagini di riferimento

| Tipo | Priorità | Stima | Milestone | Agente |
|---|---|---|---|---|
| CR | P3 | S | M2 | `qualita` |

**Proposta.** Come le partite di riferimento per il comportamento: inquadrature fisse (scena di lookdev, punti del prologo, transizioni a metà) salvate come immagini e confrontate con una tolleranza sul PC del committente; si rigenerano quando un cambio visivo è voluto. Nel container del PM non si eseguono (niente scheda video).

**Criteri di accettazione.** Uno shader cambiato apposta fa fallire il confronto e indica l'inquadratura.

---

## CR — Interni del prologo

### CR-050 · Salto, tegole, assi e discesa sui tetti

| Tipo | Priorità | Stima | Milestone | Agente | Origine |
|---|---|---|---|---|---|
| CR | P2 | M | M2 (fetta P2 del Design n. 4) | `kit-di-livello` per i punti nel kit, `gameplay-ia` per l'azione del giocatore | D-11, 8 dicembre 2026 ([Design n. 4](design/04-prologo-interni.md) §3, momento G) |

**Riscritta il 26 dicembre 2026 (D-47).** Salto fisico con tasto dedicato (Spazio), acceso solo dove il livello lo dichiara; tegole che scivolano ai bordi; assi solide, cedevoli e marce; caduta mortale con ripartenza rapida; discesa lenta dalla grondaia con il grasso. Progetto e numeri nel [Design n. 6](design/06-fuga-dai-tetti.md). I punti contestuali (`ClimbPoint`) e la dote del Topo di Tetto si riprendono nel capitolo 1.

**Criteri di accettazione.** Nessuna scorciatoia tra i tetti oltre ai varchi previsti; assi riconoscibili a vista; dalla morte al controllo meno di 2 s; strada identica seme per seme (M2.7). Grondaia e chiusino in M2.15.

### CR-063 · Salute e fatica

| Tipo | Priorità | Stima | Milestone | Origine |
|---|---|---|---|---|
| CR | P1 | M | M2 (fatica in M2.7, salute in M2.14) | D-48 |

**Criteri di accettazione.** Numeri in risorse, regole pure con test; indicatori visibili solo quando non sono pieni; strada identica seme per seme.

### CR-064 · Frecce, arcieri e inseguitori

| Tipo | Priorità | Stima | Milestone | Origine |
|---|---|---|---|---|
| CR | P1 | M | M2 (M2.14) | D-47, D-49, D-51 |

**Criteri di accettazione.** Tiro d'anticipo, di scarica e di sbarramento come nel Design n. 6 §4; insieme fisso di frecce certificato secondo CR-059 sul PC di riferimento; banco di G con D-09.

### CR-065 · Le fogne, momento H

| Tipo | Priorità | Stima | Milestone | Origine |
|---|---|---|---|---|
| CR | P2 | M | M2 (M2.16) | D-47 |

**Criteri di accettazione.** Da dettagliare con lo storyboard: tratto breve, «falsamente tranquillo», fino al titolo del capitolo 1.

### CR-066 · Il prologo definitivo

| Tipo | Priorità | Stima | Quando | Origine |
|---|---|---|---|---|
| CR | P1 | XL | Dopo la bozza completa del prologo, prima del capitolo 1 | Committente con il fratello designer, 26 dicembre 2026 (D-53) |

**Contenuto.** [Design n. 8](design/08-prologo-definitivo.md): scheletri e animazioni per tutti, arti che si adattano a muri e gradini, prima persona con mano e braccio, interni definiti, luce della lampada, video e testi. Raccoglie CR-019, CR-033, CR-041…CR-045, CR-047. Si comincia da una fetta verticale di un minuto.

**Criteri di accettazione.** Ogni dinamica accettata in grigio resta leggibile, pronta ai comandi e dentro D-09 dopo la veste; altrimenti si corregge la veste.

### CR-067 · Capacità che si rivelano, per mestiere

| Tipo | Priorità | Stima | Quando | Origine |
|---|---|---|---|---|
| CR | P2 | L | Capitolo 1; motivi e tabella prima | D-52, D-53 |

**Contenuto.** Ogni capacità ha una ragione nella storia per non essere usata prima, un momento in cui si rivela e un mestiere che la padroneggia ([Design n. 1 §1.1](design/01-prologo-video-schermate.md)). Assorbe le doti di CR-018.

**Primo caso** (D-54): la fuga dai tetti, dove ogni mestiere ha un suo momento ([Design n. 6 §3 bis](design/06-fuga-dai-tetti.md)). Regola da estendere: in ogni situazione un mestiere è un poco avvantaggiato, e nessuno è escluso.

**Criteri di accettazione.** Nessuna capacità assente senza un motivo che il giocatore possa capire; lo stesso momento si gioca in modo riconoscibilmente diverso con due mestieri diversi.

### CR-068 · Tetti che si leggono

| Tipo | Priorità | Impegno | Milestone | Origine |
|---|---|---|---|---|
| CR | P1 | S | M2 (M2.17) | Playtest del 26 dicembre 2026, D-57 |

Gli spioventi si distinguevano solo dal colore. Falde inclinate, gronde, comignoli e assi leggibili, senza toccare il terreno di gioco.

**Accettazione.** Criteri A1–A7 dell'[ordine M2.17](tasks/M2.17/ORDINE.md): partite identiche, falda riconoscibile anche in scala di grigi e nelle quattro rotazioni, piedi appoggiati.

### CR-069 · Suono della fuga: corde, frecce, grida, chiusino

| Tipo | Priorità | Impegno | Milestone | Origine |
|---|---|---|---|---|
| CR | P2 | S | M2, con le fogne (M2.16) | Rapporto M2.14, 26 dicembre 2026 |

Corda che si tende (il preavviso di 0,5 s si deve anche sentire), sibilo, impatto su pietra e legno, grida degli inseguitori, il chiusino che si richiude e il **silenzio di colpo**, che oggi è solo scritto. Sintesi nel `SoundBoard`, senza rumore di gioco nuovo.

**Accettazione.** Chi gioca a occhi sull'altro lato dello schermo capisce che un arciere sta tirando; partite identiche.

## CR — Capitolo 1 «Il debito»

Voci aperte il 12 dicembre 2026 con l'approvazione del [Design n. 5](design/05-capitolo-1.md) (D-31…D-34), per la milestone M4. Criteri di accettazione da dettagliare con gli ordini.

| Voce | Proposta | Dipende da |
|---|---|---|
| **CR-051 · Economia e debito** | Monete, prezzi, interessi per notte con un tetto (D-32), quattro livelli del quartiere (in regola, in ritardo, insolvente, braccato), cinque modi di pagare; tutto nei dati e nei salvataggi | CR-006 |
| **CR-052 · Dialoghi** | Conversazioni con 2–4 scelte, alcune pagate o rischiose, con conseguenze registrate; testi localizzati IT/EN | NTH-004 |
| **CR-053 · Notorietà e civili** | Civili e informatori che riconoscono il protagonista secondo debito e notorietà; pericolo nelle aree comuni; nessuna telepatia (tutto dai sensi) | CR-034 |
| **CR-054 · Cani e olfatto** | Traccia d'odore lungo il percorso del giocatore, acqua corrente che la cancella; cani che la seguono; inseguimento a ondate nelle fogne | CR-036, CR-002 |
| **CR-055 · Documenti e prove** | Documenti da esaminare in prima persona all'abbazia; tabellone delle prove che si riempie | CR-046 |

## NTH — Nice to have

| Id | Titolo | Descrizione | Priorità | Stima |
|---|---|---|---|---|
| NTH-001 | Menu opzioni | Volume per bus, risoluzione e modalità finestra, rimappatura dei tasti, lingua, sensibilità del mouse in prima persona | P3 | M |
| NTH-002 | Accessibilità | Dimensione e sfondo dei sottotitoli, HUD con colori distinguibili anche da daltonici, riduzione del tremolio delle luci, opzione per attivare con una pressione invece di tenere premuto (furtivo, scassinare) | P3 | M |
| NTH-003 | Livelli di difficoltà | Moltiplicatori su vista e udito delle guardie, velocità del sospetto, aiuti visivi (anelli di rumore) disattivabili | P4 | S |
| NTH-004 | Il volto cambia le reazioni | Ad esempio il Marchiato viene riconosciuto dalle guardie, l'Occhio di latte spaventa i popolani. **Decisione richiesta:** il volto deve restare solo estetico? | P3 | M |
| NTH-005 | Riepilogo della missione | A fine livello: volte in cui si è stati visti, rumore prodotto, tempo, oggetti rubati | P4 | S |
| NTH-006 | Telemetria per i playtest | Registrazione locale di posizioni, rilevamenti e morti; mappe di calore per capire dove i giocatori vengono scoperti | P4 | M |
| NTH-007 | Altre lingue | Francese, tedesco, spagnolo; il pulsante della lingua diventa una lista | P4 | S |
| NTH-008 | Modalità foto | Camera libera a gioco fermo, filtri in stile incisione | P4 | S |
| NTH-009 | Piattaforma di distribuzione | Obiettivi e salvataggi nel cloud, ad esempio con Steam | P4 | M |
| NTH-010 | Saltare il prologo | Il prologo è il tutorial per i principianti; un giocatore esperto potrebbe saltarlo per intero, partendo dal capitolo 1 con un personaggio già creato. **Decisione richiesta** più avanti, quando il prologo sarà completo | P4 | S |

---

## Decisioni aperte

Voci che non possono partire senza una scelta del committente.

| Voce | Domanda |
|---|---|
| CR-001 | Quale soluzione per gli edifici che coprono il personaggio: sagoma, muri trasparenti, tetti che si scoperchiano, o una combinazione? |
| NTH-004 | Il volto scelto resta solo estetico o cambia le reazioni dei personaggi? |
| CR-006 | Salvataggio libero o solo a punti di controllo? Indicazione del committente dell'8 dicembre 2026: punti di salvataggio anti-frustrazione; da formalizzare come D-12 |
| NTH-010 | Il giocatore esperto può saltare il prologo? (da decidere a prologo completo) |
| CR-019, CR-041…CR-045 | D-20: chi produce gli asset (raccomandazione: misto senza acquisti) |
| CR-039, CR-044 | D-23: linguaggio visivo dell'incisione |
| CR-042 | D-24: griglia del kit modulare |
| CR-045 | D-25: fonte delle animazioni |
| CR-040 | D-26: luce indiretta |
| CR-046 | D-27: regia e camera |
| CR-039, CR-048 | D-28: hardware e qualità di riferimento |
