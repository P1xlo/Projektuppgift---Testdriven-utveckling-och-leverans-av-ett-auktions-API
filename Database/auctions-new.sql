CREATE DATABASE IF NOT EXISTS simple_auctions CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE simple_auctions;

create table if not exists categories
(
    id   int auto_increment
        primary key,
    name varchar(100) not null,
    constraint name
        unique (name)
);

create table if not exists users
(
    id            int auto_increment
        primary key,
    email         varchar(254)         not null,
    password_hash varchar(512)         not null,
    is_admin      tinyint(1) default 0 not null,
    constraint email
        unique (email)
);

create table if not exists auctions
(
    id           int auto_increment
        primary key,
    name         varchar(200)                not null,
    description  varchar(2000)               null,
    start_price  decimal(12, 2) default 0.00 not null,
    start_time   datetime(6)                 not null comment 'UTC',
    end_time     datetime(6)                 not null comment 'UTC',
    seller_id    int                         not null,
    category_id  int                         null,
    cancelled_at datetime(6)                 null comment 'UTC',
    cancelled_by int                         null,
    constraint auctions_ibfk_1
        foreign key (seller_id) references users (id),
    constraint fk_auctions_cancelled_by
        foreign key (cancelled_by) references users (id),
    constraint fk_auctions_category
        foreign key (category_id) references categories (id),
    constraint chk_start_before_end
        check (`start_time` < `end_time`),
    constraint chk_start_price
        check (`start_price` >= 0)
);

create index idx_auctions_category
    on auctions (category_id);

create index idx_auctions_end_time
    on auctions (end_time);

create index seller_id
    on auctions (seller_id);

create table if not exists bids
(
    id         int auto_increment
        primary key,
    amount     decimal(12, 2) not null,
    time       datetime(6)    not null comment 'UTC',
    buyer_id   int            not null,
    auction_id int            not null,
    constraint bids_ibfk_1
        foreign key (buyer_id) references users (id),
    constraint bids_ibfk_2
        foreign key (auction_id) references auctions (id)
);

create index auction_amount
    on bids (auction_id, amount);

create index buyer_id
    on bids (buyer_id);


