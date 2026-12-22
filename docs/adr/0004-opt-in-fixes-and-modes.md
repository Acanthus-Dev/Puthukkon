# ADR-0004: Behaviour-preserving fixes, modes, and opt-in bulk fixing

- Status: Proposed
- Date: 2026-12-21

## Context

Some rewrites can subtly change behaviour (lost exception messages, value equality for records, serializer differences, async propagation). Bulk-applying them silently would destroy trust.

## Decision

- Three modes: `conservative` (hints only for any behaviour-note rule), `standard` (default; safe fixes), `aggressive` (behaviour-note fixes enabled).
- Every rule with possible semantic change is flagged `BehaviourNote` in `RuleMetadata` and documents the difference on its rule page.
- CLI `fix` requires explicit `--rules`, refuses a dirty git tree by default, and verifies the build with rollback.
- New rules ship at `suggestion` severity or lower in minor releases.

## Consequences

- ✅ Safe to adopt incrementally and in CI.
- ⚠️ Some value is held back by default; teams opt in.
