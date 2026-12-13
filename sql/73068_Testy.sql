-- MySQL 8.4. Uruchom calosc w bazie z danymi poczatkowymi.
-- Procedura przechwytuje wylacznie oczekiwane odmowy.
DELIMITER //
CREATE PROCEDURE proba_endorfina(IN test_nr INT)
BEGIN
  DECLARE powod VARCHAR(100) DEFAULT '';
  BEGIN
    DECLARE CONTINUE HANDLER FOR SQLSTATE '45000'
      GET DIAGNOSTICS CONDITION 1 powod = MESSAGE_TEXT;
    IF test_nr = 3 THEN
      INSERT INTO zapisy VALUES (1,3,'2026-12-13 12:01');
    ELSE
      INSERT INTO wejscia(karnet_id,czas)
        VALUES (3,'2026-12-13 13:00');
    END IF;
  END;
  IF (test_nr=3 AND powod <> 'Brak miejsc') OR
     (test_nr=5 AND powod <> 'Karnet poza okresem waznosci') THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Nieoczekiwany wynik';
  END IF;
  SELECT powod AS odmowa;
END//
DELIMITER ;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
START TRANSACTION;
-- T1
SELECT c.nazwisko, t.limit_wejsc, COUNT(w.id) AS wizyty,
       t.limit_wejsc - COUNT(w.id) AS pozostalo
FROM klienci c JOIN karnety k ON k.klient_id=c.id
JOIN typy_karnetow t ON t.id=k.typ_id
LEFT JOIN wejscia w ON w.karnet_id=k.id
WHERE k.id=2 GROUP BY c.nazwisko,t.limit_wejsc;
-- T2
INSERT INTO zapisy(termin_id,klient_id,zapisano)
VALUES (1,2,'2026-12-13 12:00');
SELECT termin_id,klient_id,zapisano FROM zapisy
WHERE termin_id=1 ORDER BY klient_id;
-- T3
CALL proba_endorfina(3);
SELECT COUNT(*) AS zapisani FROM zapisy WHERE termin_id=1;
-- T4
UPDATE klienci SET telefon='000000009' WHERE id=2;
SELECT id,nazwisko,telefon FROM klienci WHERE id=2;
-- T5
CALL proba_endorfina(5);
SELECT COUNT(*) AS wizyty_po_odmowie FROM wejscia
WHERE karnet_id=3;
ROLLBACK;
DROP PROCEDURE proba_endorfina;
