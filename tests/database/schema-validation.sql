SELECT
  table_name,
  constraint_name,
  constraint_type
FROM information_schema.table_constraints
WHERE table_schema = 'public'
ORDER BY table_name, constraint_name;

EXPLAIN
SELECT *
FROM orders
WHERE customer_id = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'
ORDER BY created_at DESC
LIMIT 20;

EXPLAIN
SELECT *
FROM outbox_messages
WHERE status = 'Pending'
ORDER BY created_at
LIMIT 100;

