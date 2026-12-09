-- Run in psql / pgAdmin query window A, against rc_browse_hello.
-- Execute through SELECT first, then leave this transaction open.
BEGIN;
SELECT id, compliance_status, version
FROM hello_rcbrowse.obligation
WHERE id IN (1, 2)
ORDER BY id
FOR UPDATE;

-- Once A has returned the locked rows, run session B or send the Bob HTTP request.
-- Finally execute ROLLBACK below to release locks without changing data.
-- Do not execute the whole file at once: that would immediately release the locks.
-- ROLLBACK;
