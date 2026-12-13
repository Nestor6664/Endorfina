-- MySQL 8.4. Wybierz nowa, pusta baze danych przed wykonaniem.
-- Przyklad: CREATE DATABASE endorfina CHARACTER SET utf8mb4;
-- USE endorfina;
SET NAMES utf8mb4;
CREATE TABLE klienci (
  id INT AUTO_INCREMENT PRIMARY KEY,
  imie varchar(40) NOT NULL,
  nazwisko varchar(60) NOT NULL,
  telefon varchar(15) UNIQUE NOT NULL
    CHECK (telefon REGEXP '^[0-9]{7,15}$')
) ENGINE=InnoDB;
CREATE TABLE typy_karnetow (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nazwa varchar(50) UNIQUE NOT NULL,
  limit_wejsc INT CHECK (limit_wejsc > 0),
  cena numeric(8,2) NOT NULL CHECK (cena >= 0)
) ENGINE=InnoDB;
CREATE TABLE karnety (
  id INT AUTO_INCREMENT PRIMARY KEY,
  klient_id INT NOT NULL,
  typ_id INT NOT NULL,
  od date NOT NULL,
  do_dnia date NOT NULL,
  CHECK (do_dnia >= od),
  FOREIGN KEY (klient_id) REFERENCES klienci(id),
  FOREIGN KEY (typ_id) REFERENCES typy_karnetow(id)
) ENGINE=InnoDB;
CREATE TABLE platnosci (
  id INT AUTO_INCREMENT PRIMARY KEY,
  karnet_id INT NOT NULL,
  kwota numeric(8,2) NOT NULL CHECK (kwota > 0),
  data_wplaty date NOT NULL DEFAULT (CURRENT_DATE),
  FOREIGN KEY (karnet_id) REFERENCES karnety(id)
) ENGINE=InnoDB;
CREATE TABLE wejscia (
  id INT AUTO_INCREMENT PRIMARY KEY,
  karnet_id INT NOT NULL,
  czas DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
  UNIQUE (karnet_id, czas),
  FOREIGN KEY (karnet_id) REFERENCES karnety(id)
) ENGINE=InnoDB;
CREATE TABLE instruktorzy (
  id INT AUTO_INCREMENT PRIMARY KEY,
  imie varchar(40) NOT NULL,
  nazwisko varchar(60) NOT NULL
) ENGINE=InnoDB;
CREATE TABLE sale (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nazwa varchar(30) UNIQUE NOT NULL,
  pojemnosc INT NOT NULL CHECK (pojemnosc > 0)
) ENGINE=InnoDB;
CREATE TABLE zajecia (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nazwa varchar(60) UNIQUE NOT NULL,
  minuty INT NOT NULL CHECK (minuty BETWEEN 1 AND 240)
) ENGINE=InnoDB;
CREATE TABLE terminy (
  id INT AUTO_INCREMENT PRIMARY KEY,
  zajecia_id INT NOT NULL,
  instruktor_id INT NOT NULL,
  sala_id INT NOT NULL,
  start_at DATETIME NOT NULL,
  miejsca INT NOT NULL CHECK (miejsca > 0),
  UNIQUE (sala_id, start_at),
  UNIQUE (instruktor_id, start_at),
  FOREIGN KEY (zajecia_id) REFERENCES zajecia(id),
  FOREIGN KEY (instruktor_id) REFERENCES instruktorzy(id),
  FOREIGN KEY (sala_id) REFERENCES sale(id)
) ENGINE=InnoDB;
CREATE TABLE zapisy (
  termin_id INT,
  klient_id INT,
  zapisano DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
  PRIMARY KEY (termin_id, klient_id),
  FOREIGN KEY (termin_id) REFERENCES terminy(id),
  FOREIGN KEY (klient_id) REFERENCES klienci(id)
) ENGINE=InnoDB;

DELIMITER //
CREATE TRIGGER kontrola_wejscia BEFORE INSERT ON wejscia
FOR EACH ROW
BEGIN
  DECLARE poczatek, koniec DATE;
  DECLARE prog, wykorzystane INT;
  SELECT k.od, k.do_dnia, t.limit_wejsc
    INTO poczatek, koniec, prog
    FROM karnety k JOIN typy_karnetow t ON t.id=k.typ_id
    WHERE k.id=NEW.karnet_id FOR UPDATE;
  IF DATE(NEW.czas) NOT BETWEEN poczatek AND koniec THEN
    SIGNAL SQLSTATE '45000'
      SET MESSAGE_TEXT='Karnet poza okresem waznosci';
  END IF;
  SELECT COUNT(*) INTO wykorzystane FROM wejscia
    WHERE karnet_id=NEW.karnet_id;
  IF prog IS NOT NULL AND wykorzystane >= prog THEN
    SIGNAL SQLSTATE '45000'
      SET MESSAGE_TEXT='Limit wejsc wyczerpany';
  END IF;
END//
CREATE TRIGGER kontrola_zapisu BEFORE INSERT ON zapisy
FOR EACH ROW
BEGIN
  DECLARE prog, liczba INT;
  DECLARE poczatek DATETIME;
  SELECT LEAST(t.miejsca,s.pojemnosc), t.start_at
    INTO prog, poczatek
    FROM terminy t JOIN sale s ON s.id=t.sala_id
    WHERE t.id=NEW.termin_id FOR UPDATE;
  IF NEW.zapisano >= poczatek THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Zapis po rozpoczeciu';
  END IF;
  SELECT COUNT(*) INTO liczba FROM zapisy
    WHERE termin_id=NEW.termin_id;
  IF liczba >= prog THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Brak miejsc';
  END IF;
END//
DELIMITER ;

START TRANSACTION;
INSERT INTO klienci(imie,nazwisko,telefon) VALUES
 ('Daria','Szeliga','518372946'),('Kamil','Róg','731428695'),
 ('Iga','Bury','663195827');
INSERT INTO typy_karnetow(nazwa,limit_wejsc,cena) VALUES
 ('Miesięczny',NULL,149),('Pakiet 8',8,119);
INSERT INTO karnety(klient_id,typ_id,od,do_dnia) VALUES
 (1,1,'2026-12-01','2026-12-31'),
 (2,2,'2026-12-01','2026-12-31'),
 (3,1,'2026-11-01','2026-11-30');
INSERT INTO platnosci(karnet_id,kwota,data_wplaty) VALUES
 (1,149,'2026-12-01'),(2,119,'2026-12-01'),(3,149,'2026-11-01');
INSERT INTO wejscia(karnet_id,czas) VALUES
 (2,'2026-12-02 12:00'),(2,'2026-12-04 10:00'),
 (1,'2026-12-05 13:15');
INSERT INTO instruktorzy(imie,nazwisko) VALUES
 ('Jagoda','Sowa'),('Patryk','Kuźma');
INSERT INTO sale(nazwa,pojemnosc) VALUES ('Studio A',2),('Sala B',12);
INSERT INTO zajecia(nazwa,minuty) VALUES ('Pilates',45),('Joga',60);
INSERT INTO terminy(zajecia_id,instruktor_id,sala_id,start_at,miejsca)
 VALUES (1,1,1,'2026-12-18 17:00',2),(2,2,2,'2026-12-18 18:00',10);
INSERT INTO zapisy(termin_id,klient_id,zapisano)
 VALUES (1,1,'2026-12-10 14:00'),(2,2,'2026-12-10 15:00');
COMMIT;
