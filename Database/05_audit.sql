-- Выполнить владельцем базы после 04_access.sql. Повторный запуск сохраняет журнал.
USE career24_up04;

CREATE TABLE IF NOT EXISTS audit_log (
    id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    occurred_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    actor_login VARCHAR(32) NOT NULL,
    action_name VARCHAR(40) NOT NULL,
    object_name VARCHAR(50) NOT NULL,
    object_id INT UNSIGNED NULL,
    details VARCHAR(500) NULL,
    PRIMARY KEY (id),
    KEY ix_audit_date (occurred_at, id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

GRANT INSERT (actor_login, action_name, object_name, object_id, details)
    ON career24_up04.audit_log TO 'c5_r_identity', 'c5_r_manager', 'c5_r_admin';
GRANT SELECT ON career24_up04.audit_log TO 'c5_r_admin';
