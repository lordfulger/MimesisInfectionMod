# Infection Core Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build and test the host's rules and the network messages for Infection, with no dependency on game files.

**Architecture:** `RoundEngine` is a plain state machine run by the host. It takes facts and a clock and returns events. `WireMessage` turns messages into text and back. The later game plugin only feeds the engine and applies its events.

**Tech Stack:** C#, netstandard2.1 library, xUnit on net8.0.

**Spec:** `docs/superpowers/specs/2026-12-29-infection-design.md`

## Global Constraints
- Defaults: pick 30 s, disguise 45 s, disguise cooldown 30 s, voice cooldown 4 s, 3 players, survivor damage on.
- Only one mimic per round. Victims never turn.
- No Unity, MelonLoader or game references in the core.
- Game files are never committed.

## Review Focus
- The copied player disconnects mid-disguise: the disguise ends (Task 1).
- A picked-round player count drops below 3 before the pick: the round is skipped (Task 1).
- Damage arrives at 1 or 0 health: never negative damage, never a kill (Task 2).
- A client sends a message only the host may send: refused (Task 3).
- Malformed or oversized messages: refused without an exception (Task 3).

### Task 1: Round engine
**Files:** `src/Infection.Core/{InfectionSettings,RoundEvents,RoundEngine}.cs`, `tests/Infection.Core.Tests/RoundEngineTests.cs`

**Produces:** `RoundEngine(InfectionSettings, Func<int,int> pickIndex)` with `StartRound(now, players)`, `Tick(now)`, `RequestDisguise(now, sender, target)`, `RequestUndisguise(now, sender)`, `RequestVoice(now, sender, hasClips)`, `PlayerDied`, `PlayerRevived`, `PlayerLeft`, `TramDeparted(now, aboard)`. Each returns `IReadOnlyList<RoundEvent>`.

- [x] Write tests for picking, disguise, voice, every outcome and the two focus cases
- [x] Run `dotnet test`, expect failure
- [x] Implement, run again, expect pass, commit

### Task 2: Monster and player damage rules
**Files:** `src/Infection.Core/RoundEngine.cs`, `tests/Infection.Core.Tests/CombatRulesTests.cs`

**Produces:** `bool MonstersIgnore(ulong player)`, `long LimitMonsterDamage(ulong victim, long health, long damage)`, `bool AllowsPlayerDamage(ulong attacker, ulong victim)`. An instant-kill grab passes `long.MaxValue`.

- [x] Write tests, expect failure, implement, expect pass, commit

### Task 3: Messages
**Files:** `src/Infection.Core/WireMessage.cs`, `tests/Infection.Core.Tests/WireMessageTests.cs`

**Produces:** `WireMessage.Encode()`, `static bool TryDecode(string, out WireMessage)`, `bool IsAllowedFrom(bool senderIsHost)`. Format `\u0001INFECT1|type|round|a|b`, at most 256 characters.

- [x] Write tests, expect failure, implement, expect pass, commit

## Next plan, blocked on MIMESIS_Data/Managed
Look and name swap, voice playback, mic mute, monster targeting, damage and
grab hooks, round events, Steam transport, menu, settings, packaging. The five
checks in the spec come first.
