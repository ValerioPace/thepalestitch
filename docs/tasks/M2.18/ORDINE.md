# Ordine di lavoro M2.18 · Il Topo di Tetto è di casa sui tetti

| | |
|---|---|
| Stato | **Approvato**, 27 dicembre 2026: il committente chiede che il Topo di Tetto non sia svantaggiato nel suo mestiere |
| Milestone | M2 · Il prologo completo |
| Voci | CR-067 (primo caso), CR-050, CR-063 |
| Decisioni | D-54, D-56, D-59 |
| Branch | `task/m2.18-topo-di-tetto` |
| Corsia | Gameplay · Team Leader A, in parallelo con M2.15 |
| Tipo | Cambio di gameplay solo sui tetti; strada, casa, trappola e cortile identici |
| Stima | ½ giornata |

## 1. Perché

Nel banco di M2.14 il Topo di Tetto riesce il 96 %, gli altri il 98 %. Cause, lette nel codice:

1. **Il suo pregio diventa un difetto.** `Fugitive.Rest` e `Breathe` aspettano una *quota* del fiato massimo: chi ne ha 105 sta fermo più di chi ne ha 95, e viene preso.
2. **I suoi vantaggi non pesano.** Il riferimento non tocca le tegole e nessuno ascolta l'atterraggio.
3. **Il banco non può mostrare un vantaggio:** a 98 % sono tutti al soffitto.

## 2. Che cosa cambia nel gioco

| Tratto del Topo di Tetto | Oggi | Nuovo |
|---|---|---|
| Fiato speso per saltare | 8, come tutti | **4** |
| Recupero da fermo e in furtivo, **solo sui tetti** | 14/s, come tutti | **18/s** |
| Scivolamento sulle tegole | × 0,75 | **× 0,6** |
| Atterraggio | × 0,6 | invariato |

Tabelle nuove in `trade_traits.tres`, con 1,0 per gli altri tre mestieri. «Sui tetti» è dove il livello accende il salto: strada, casa e trappola non cambiano. Lunghezza e altezza del salto, velocità, assi, frecce e inseguitori restano uguali per tutti.

> **Correzione del PM, 27 dicembre 2026, dopo le misure.** Tegole di nuovo **× 0,75**: a × 0,6 il Topo riesce il 99 % anche quando sbaglia, e il committente lo vuole avvantaggiato, non al sicuro. Recupero 18/s; **salto 5**, non 4: con 4 la corsa dritta del Topo riusciva nel 14 % dei casi (200 semi), con 5 mai. In A3 il tetto passa **da 10 a 20 punti**, solo per il giocatore impreciso: con le tegole a × 0,75 il vantaggio era già di circa 15 punti, invisibile nel banco di M2.14. Il tetto di 10 punti di D-54 resta per il riferimento.

## 3. Che cosa cambia nel banco

- **Riposo in punti, non in quota:** ogni riposo aspetta gli stessi punti di fiato per tutti (la quota di oggi calcolata su 95).
- **Seconda misura, il giocatore impreciso:** stessa partita, ma con ritardo ed errore più grandi e con qualche passo sulle tegole vicino ai punti di stacco. Ritardo ed errore si scelgono **una volta sola**, guardando la media dei quattro mestieri, che deve stare tra 60 e 85 %; poi non si toccano più. È qui che i mestieri si distinguono.

## 4. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; strada, casa, trappola, cortile identici |
| A2 | Riferimento, 50 semi: ogni mestiere ≥ 80 %, Topo di Tetto non sotto gli altri |
| A3 | Giocatore impreciso, almeno 100 semi per mestiere: Topo di Tetto **primo**, da 3 a 10 punti sopra la media degli altri tre |
| A4 | Negligenti ≤ 10 %, **anche** per il Topo di Tetto: avvantaggiato, non al sicuro |
| A5 | `roofs_trades` aggiornato ai tratti nuovi, senza indebolirlo |

Se A3 o A4 non riescono con i numeri del §2, non inventarne altri: mandare al PM la tabella con una variazione alla volta (salto 4 o 5; recupero 16, 18 o 20; tegole 0,5, 0,6 o 0,7).

## 5. Convivenza con M2.15

Sono di M2.18: `trade_traits.tres`, `TradeTraitsDef.cs`, `PlayerController.cs`, `StaminaRules.cs`, `RoofFlightBench.cs`. M2.15 aspetta **S-13** prima di toccarli.

## 6. Consegna

Al PM (D-55), con la tabella prima e dopo per i quattro mestieri.
