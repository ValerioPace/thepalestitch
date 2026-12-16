# Briefing M2.5 · passo 8 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.5/kit-di-livello-8` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `e036a56` (passi 5, 6, 7 uniti) |
| Passo dell'ordine | Revisione 3, passo 8 · Guardie vicine (solo dati di scena) |
| Verifica | nel rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (strumento Agent non disponibile).

## Che cosa ho fatto

Solo dati di scena:
- le guardie della trappola nascono **al piede della scala**, nel fondaco: `TrapGuardA` (23,6; 0,05; −10,6) e `TrapGuardB` (25,75; 0,05; −9,4), entrambe sulla mesh di navigazione e fuori dalle casse;
- ho tolto il nascondiglio `StairFoot` (25,5; 0; −9,8): era il più vicino in pianta e teneva la prima meta al piano terra. Con lui fuori, la prima meta della caccia di tutte e due è lo **studio** (23,6; 3; −10), al primo piano.

Il tempo d'ingresso scritto (20 s × `ScriptedGraceScale`) non cambia.

| File | Modifica |
|---|---|
| `levels/prologue/trap_guards.tscn` | posizioni delle due guardie, descrizione |
| `levels/prologue/thepalestitch_prologue.tscn` | tolto `Trap/HuntPoints/StairFoot` |
| Guida §23 | testo e tabella dei nascondigli |

## Numeri

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `trap_guards.tscn` | posizioni | (23,6; 0; −10,6), (25,75; 0; −9,4) | revisione 3 («piede della scala»), posizioni mie sulla mesh |
| `Trap/HuntPoints` | nascondigli | 7 (tolto `StairFoot`) | revisione 3 («prima meta al primo piano») |

## Test e scenari

- `trap_guards_hunt_without_knowing`: prima meta di tutte e due lo studio (23,6; 3; −10).
- `trap_lanterns_climb_the_stairs`: una lanterna sopra 2,5 m a 28,5 s, cioè **8,5 s dopo l'ingresso** (prima 18 s). Le guardie vanno prima l'una al punto del grido dell'altra (CR-034), poi salgono.
- `trap_guards_arrive_on_time`, `trap_guards_shout_to_each_other`: verdi.

## Righe proposte per il Changelog

### Modificato
- Nella trappola le guardie entrano dal piede della scala e cercano prima al primo piano (M2.5, revisione 3).

## Dubbi, scelte lasciate aperte, rischi

1. Il sottotitolo resta «All'assassino! Il mercante!» alla porta, ma le guardie compaiono dentro, al piede della scala: per il playtest.
