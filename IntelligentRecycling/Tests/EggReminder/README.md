# Reminder compatibility harness

This portable harness links both production reminder files. Compile separately
with `-p:GameTarget=0.15` and `-p:GameTarget=1.0`, using separate private
`--artifacts-path` directories, then execute each resulting test DLL.

The controlled Core models cover saved unseen/pending/acknowledged decisions,
invalid values, new-world reset, the nonblocking v1.0 adapter, and the legacy
research hold, invalidation, acknowledgment and stale queued-popup refusal.
The models deliberately simplify research and UI behavior. Passing does not
establish actual Core eligibility, popup interaction, Harmony installation,
game save compatibility or gameplay acceptance.
