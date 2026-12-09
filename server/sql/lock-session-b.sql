-- Run in a second psql / pgAdmin connection while session A holds the locks.
-- Execute each experiment separately.

-- Experiment 1: ordinary SELECT still succeeds (MVCC).
SELECT id, compliance_status, version FROM hello_rcbrowse.obligation WHERE id = 1;

-- Experiment 2: NOWAIT fails immediately with SQLSTATE 55P03.
BEGIN;
SELECT id FROM hello_rcbrowse.obligation WHERE id = 1 FOR UPDATE NOWAIT;
-- After the expected error, run this alone to clear the failed transaction:
ROLLBACK;

-- Experiment 3: wait up to 3 seconds. Release A sooner -> succeeds; otherwise 55P03.
BEGIN;
SET LOCAL lock_timeout = '3s';
SELECT id FROM hello_rcbrowse.obligation WHERE id = 1 FOR UPDATE;
-- Run ROLLBACK separately after success or error:
ROLLBACK;

-- Optional: inspect active sessions while a third window is waiting.
SELECT pid, state, wait_event_type, wait_event, pg_blocking_pids(pid) AS blockers, query
FROM pg_stat_activity
WHERE datname = current_database() AND pid <> pg_backend_pid();
