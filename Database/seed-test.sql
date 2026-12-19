-- Känd testdata. Körs av TestDatabase.ResetAsync() efter schema.sql.
-- Hasharna är medvetet ogiltiga: tester som loggar in registrerar egna användare via API:et.
INSERT INTO users (id, email, password_hash, is_admin) VALUES
  (1, 'seller@example.test',   'seed-not-a-real-hash', 0),
  (2, 'buyer1@example.test',   'seed-not-a-real-hash', 0),
  (3, 'buyer2@example.test',   'seed-not-a-real-hash', 0),
  (4, 'inactive@example.test', 'seed-not-a-real-hash', 0),
  (5, 'admin@example.test',    'seed-not-a-real-hash', 1);

INSERT INTO auctions (id, name, description, start_price, end_time, seller_id) VALUES
  (1, 'Pågående utan bud', 'Testauktion som pågår och saknar bud',        50.00, '2030-01-01 12:00:00', 1),
  (2, 'Pågående med bud',  'Testauktion som pågår och har två bud',        50.00, '2030-01-01 12:00:00', 1),
  (3, 'Avslutad med bud',  'Testauktion som är avslutad och har ett bud', 100.00, '2020-01-01 12:00:00', 1),
  (4, 'Avslutad utan bud', 'Testauktion som är avslutad och saknar bud',  100.00, '2020-01-01 12:00:00', 1);

INSERT INTO bids (amount, time, buyer_id, auction_id) VALUES
  (100.00, '2026-01-01 10:00:00', 2, 2),
  (150.00, '2026-01-01 11:00:00', 3, 2),
  (200.00, '2019-12-31 10:00:00', 2, 3);