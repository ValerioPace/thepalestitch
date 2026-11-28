# The Pale Stitch — Briefing di fine sessione

| | |
|---|---|
| Data | 28 novembre 2026 |
| Stato | M0 accettata · M1 «Fondamenta modulari»: M1.1–M1.5 chiusi, M1.6–M1.8 da fare |
| Branch | `milestone/m1-fondamenta-modulari`; ultimo task `task/m1.5-percezione-per-contratto` (`164dbb0`), accettato |
| Verifica | VERIFY GREEN: 127 test unitari, 89 controlli negli scenari, partite di riferimento identiche; banco di riferimento 46/50 (92 %), negligenti 0/10 |
| Documenti collegati | [Piano](PLAN.md) · [Roadmap](ROADMAP.md) · [Backlog](BACKLOG.md) · [Nota di ripresa](HANDOFF.md) · [Architettura](tech/ARCHITECTURE.md) · [Guida](tech/TECHNICAL_GUIDE.md) |

Fotografia del progetto alla pausa prima di M1.6: che cosa c'è, che cosa funziona bene, che cosa no, e dove conviene investire.

---

## 1. Dove siamo

**Il gioco.** Un prologo in graybox: strada notturna, una guardia con lanterna, campana dell'abbazia, serratura in prima persona. Il ciclo completo funziona: avvio, video, menu, creazione del personaggio, livello, cattura e ripartenza, fine.

**Il software.** Nell'ultima giornata è passato da «una guardia in una classe da 570 righe» a una piattaforma:
- moduli separati (`shared/`, `frontend/`, `levels/`, `dev/`), verificati da 18 regole d'architettura;
- attori a componenti con un cervello a stati (metodo modello) e archetipi come dati (`watchman.tres`);
- percezione per contratto (`IPerceivable`) ed eventi di gioco (`GameEvents`); nessun ciclo tra namespace;
- ogni rifacimento è provato innocuo dalle partite di riferimento seme per seme.

| Milestone | Stato |
|---|---|
| M0 · Furtività credibile | Accettata (iterazioni 1 e 2) |
| M1 · Fondamenta modulari | 5 di 8 task chiusi, circa 9½ giornate su 17 |
| M2 · Prologo completo | Da dettagliare a fine M1; servono D-01, D-11 |
| M3 · Corpi veri | Da dettagliare; serve D-20 (aperta) |
| M4 · Bestiario, M5 · Prodotto | In coda |

---

## 2. Pregi

1. **La furtività è credibile e misurata.** La guardia vede per parti del corpo, ha periferia, presenza e sguardi imprevedibili, sempre con un preavviso leggibile, e perlustra i nascondigli. Il committente l'ha accettata nei playtest («più volte sono stato beccato con atteggiamenti stupidi»).
2. **L'andatura è una risorsa.** Furtivo lento, corsa rumorosa: il giocatore deve prendere rischi calcolati. È emerso dal design ed è stato riconosciuto come punto di forza.
3. **La difficoltà è un numero, non un'impressione.** Il banco di giocabilità misura «difficile, non impossibile» (D-09) a ogni modifica: riferimento 92 %, negligenti 0 %.
4. **Determinismo totale.** Stesso seme, stessa partita: ogni caso segnalato si riproduce, e ogni rifacimento si verifica seme per seme (G2, G8).
5. **Architettura pronta al riuso.** Un nuovo tipo di guardia richiede una copia di un `.tres` e, al massimo, un cervello che cambia `Decide`. L'HUD non cresce con il numero di attori.
6. **Processo maturo.** Guardrail G1–G11, verifica unica, documentazione allineata a ogni task, milestone e task tracciati, branch per task con merge del committente dopo il playtest.

---

## 3. Difetti e limiti

### Gameplay e contenuti
| Limite | Effetto | Voce |
|---|---|---|
| Una sola guardia, un solo livello breve | Non si vedono ancora dinamiche di gruppo né varietà | M1.7, M2 |
| Allerta non a livelli: il rischio non cresce con il tempo | Chi indugia non viene punito abbastanza | CR-025 (M1.6) |
| Ronda fissa: insospettita, la guardia perlustra ma non allunga il giro | Meno pressione dopo un errore | CR-026 (M1.6) |
| Suono in linea retta, nessuna porta | Vicoli e angoli si comportano in modo poco realistico | CR-002 |
| Edifici che coprono il personaggio | Vista isometrica a volte cieca | CR-001, D-01 |
| Nessun audio, modelli, salvataggio | Il gioco non si «sente» ancora | CR-007, CR-019, CR-006 |
| Il 92 % del banco è il tetto di un esperto | Il giocatore automatico conosce sempre lo stato della guardia; la difficoltà per un principiante non è misurata | da proporre (§4) |

### Tecnica
| Limite | Rischio | Voce |
|---|---|---|
| `PrologueLevel` è ancora un orchestratore specifico | Ogni livello nuovo richiederebbe una classe simile | CR-014 (M1.8) |
| Logica della serratura e rumori fuori dal passo fisico | Dipendenza dagli FPS, fisica non multithread | FIX-007 (M1.8) |
| Prestazioni non misurate con molti attori | Scatti nelle scene di gruppo | CR-035 (M1.7) |
| Luce di gioco calcolata a parte dal rendering | Ciò che si vede può non coincidere con ciò che conta | ADR-004 |
| Percezione di un solo bersaglio | Cadaveri e porte aperte non ancora percepibili | CR-005 |
| Partite di riferimento solo per Linux | Su Windows il confronto è solo statistico | `--update-golden` sul PC |
| Test con un runner minimo, niente CI | Nessun controllo automatico su GitHub | CR-011 parte 2 |
| Codice di sviluppo compilato nel gioco | Da escludere dalle esportazioni | CR-011 parte 2 |

### Processo e ambiente
- Il push dall'ambiente del PC è bloccato: commit e push si fanno dal clone di Claude. La cancellazione di branch remoti è bloccata anche lì: `feature/iterazione-3` va cancellato dal committente.
- Godot va chiuso prima di cambiare branch, oppure va ricompilato subito dopo (martello), altrimenti gli autoload risultano «non compilanti».
- L'editor di script di Godot rientrava con tabulazioni: risolto con le impostazioni dell'editor, `.editorconfig` e un test.

---

## 4. Possibilità di miglioramento (in ordine di valore per il gameplay)

1. **M1.6 · Allerta a livelli e ronda estesa** (CR-025, resto di CR-026, D-07): il tempo diventa un avversario. Primo cambio di gameplay di M1: partite rigenerate, banco a 50 semi, playtest. Nello stesso task, la soglia di 0,5 m di FIX-013.
2. **M1.7 · Due guardie e allarme condiviso** (CR-034 parte 1, CR-035): la prova vera del riuso. `SentryBrain` e `sentry.tres` come variante solo-dati; scenario di carico con 12 guardie e budget.
3. **M1.8 · Kit di livello** (CR-014 parte 1, FIX-007): `PatrolRoute`, `SearchPointSet`, `AmbientNoiseSource`, `TutorialTrigger`, `LockInteraction`. È il ponte verso M2.
4. **Banco «da principiante»** (proposta nuova): un giocatore automatico con tempi di reazione umani e senza conoscere lo stato della guardia, per misurare la difficoltà reale del tutorial accanto al tetto dell'esperto.
5. **Partite di riferimento anche per Windows**, generate sul PC del committente: confronto stretto anche lì.
6. **Agenti specializzati e subagenti paralleli** (Roadmap §6), dopo la chiusura di M1: Architettura, Gameplay e IA, Qualità per primi. M1.8 è il primo task naturalmente parallelizzabile.
7. **Decisioni da preparare per M2 e M3:** D-01 (edifici che coprono), D-11 (sceneggiatura degli interni), D-20 (chi produce gli asset).
8. **CI su GitHub Actions** (CR-011 parte 2): verifica automatica su ogni push, quando il committente lo ritiene utile.

---

## 5. Come si riparte

1. Leggere la [Nota di ripresa](HANDOFF.md).
2. Il committente unisce `task/m1.5-percezione-per-contratto` a `milestone/m1-fondamenta-modulari` (se non già fatto) e cancella `feature/iterazione-3` dal remoto.
3. Claude crea `task/m1.6-allerta-e-ronda-estesa` dalla punta della milestone e dichiara obiettivi, aspettative e misure prima di cambiare il gameplay.
