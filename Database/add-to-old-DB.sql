USE simple_auctions;

-- Kategorier (2)
CREATE TABLE IF NOT EXISTS categories (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;

INSERT IGNORE INTO categories (name) VALUES ('Elektronik'), ('Möbler'), ('Kläder'), ('Övrigt');

-- Admin (7)
ALTER TABLE users
    ADD COLUMN is_admin BOOLEAN NOT NULL DEFAULT FALSE;

-- Startpris, beskrivning, starttid, kategori och avbrytning (1, 2, 6, 7)
ALTER TABLE auctions
    ADD COLUMN description VARCHAR(2000) NULL AFTER name,
    ADD COLUMN start_price DECIMAL(12,2) NOT NULL DEFAULT 0.00 AFTER description,
    ADD COLUMN start_time DATETIME(6) NULL COMMENT 'UTC' AFTER start_price,
    ADD COLUMN category_id INT NULL,
    ADD COLUMN cancelled_at DATETIME(6) NULL COMMENT 'UTC',
    ADD COLUMN cancelled_by INT NULL,
    ADD CONSTRAINT fk_auctions_category FOREIGN KEY (category_id) REFERENCES categories(id),
    ADD CONSTRAINT fk_auctions_cancelled_by FOREIGN KEY (cancelled_by) REFERENCES users(id),
    ADD CONSTRAINT chk_start_price CHECK (start_price >= 0),
    ADD INDEX idx_auctions_end_time (end_time),
    ADD INDEX idx_auctions_category (category_id);

-- Befintliga auktioner räknas som redan påbörjade
UPDATE auctions SET start_time = '2000-01-01 00:00:00' WHERE start_time IS NULL;

ALTER TABLE auctions
    MODIFY start_time DATETIME(6) NOT NULL COMMENT 'UTC',
    ADD CONSTRAINT chk_start_before_end CHECK (start_time < end_time);

-- Gör en testanvändare till admin (byt id)
-- UPDATE users SET is_admin = TRUE WHERE id = 1;