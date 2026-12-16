-- Känd testdata. Körs av TestDatabase.ResetAsync() efter schema.sql.
-- Hasharna är medvetet ogiltiga: tester som loggar in registrerar egna användare via API:et.
INSERT INTO users (id, email, password_hash) VALUES
  (1, 'seller@example.test',   'seed-not-a-real-hash'),
  (2, 'buyer1@example.test',   'seed-not-a-real-hash'),
  (3, 'buyer2@example.test',   'seed-not-a-real-hash'),
  (4, 'inactive@example.test', 'seed-not-a-real-hash');

INSERT INTO auctions (id, name, end_time, seller_id) VALUES
  (1, 'Pågående utan bud', '2030-01-01 12:00:00', 1),
  (2, 'Pågående med bud',  '2030-01-01 12:00:00', 1),
  (3, 'Avslutad med bud',  '2020-01-01 12:00:00', 1),
  (4, 'Avslutad utan bud', '2020-01-01 12:00:00', 1);

INSERT INTO bids (amount, time, buyer_id, auction_id) VALUES
  (100.00, '2026-01-01 10:00:00', 2, 2),
  (150.00, '2026-01-01 11:00:00', 3, 2),
  (200.00, '2019-12-31 10:00:00', 2, 3);