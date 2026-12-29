# Infection Plugin Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Connect the tested Infection core to MIMESIS 0.4.3 as one MelonLoader DLL.

**Architecture:** `HostSession` watches the host's dungeon, feeds `RoundEngine` and sends messages. `ClientSession` applies messages, plays voices and draws the menu. Harmony patches only ask the host session questions.

**Tech Stack:** netstandard2.1, MelonLoader 0.7.3, Harmony, Steam lobby messages.

**Spec:** `docs/superpowers/specs/2026-12-29-infection-design.md`

## Global Constraints
- One DLL. Game and loader DLLs are referenced, never copied or committed.
- Every private game member is looked up in `GameAccess` and covered by the contract check.
- A failure in the mod must never break the game's own code path.

## Review Focus
- A player reconnects mid-round: they count again (Task 1).
- A player lacks the mod: the round is skipped and the name is shown (Task 1, 2).
- The dungeon ends on the same frame as a death: the death counts first (Task 2).
- The scene changes while muted: the mic returns (Task 3).
- A game update renames something: the contract check fails (Task 4).

### Task 1: Core additions
- [x] `PlayerJoined(now, player)`, `Cancel()`, `IsPickDue(now)` with tests

### Task 2: Host session and patches
- [x] `HostSession`, `Patches`, `GameAccess`, `Preferences`

### Task 3: Client session
- [x] Messages, voice playback, mic mute, spectator name, menu
- [x] Main menu Normal/Infection button

### Task 4: Contract check and packaging
- [x] `tools/ContractCheck` applies every patch to the real game DLL
- [x] `build.sh` makes a zip with the DLL and README
