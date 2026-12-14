-- Testdata för Postman-testerna. Körs efter auctions-new.sql.
-- Kan köras flera gånger, INSERT IGNORE hoppar över rader som redan finns.
SET NAMES utf8mb4;
USE simple_auctions;

INSERT IGNORE INTO categories (name) VALUES ('Elektronik'), ('Möbler'), ('Kläder'), ('Övrigt');

-- Admin för testerna. Det finns inget API för att bli admin, därför skapas den här.
-- E-post: admin@simpleauctions.test, lösenord: Adminlosen123! (samma som adminPassword i Postman)
-- Bara för testdatabasen, används inte i produktion.
INSERT IGNORE INTO users (email, password_hash, is_admin) VALUES (
    'admin@simpleauctions.test',
    'AQAAAAIAAYagAAAAEMB71wy5b06TfVeneovVC6PP6GFyQjaGEV3UI0Rlie9AIJGY4R3gEYMOPd/PFNe1vg==',
    1
);
