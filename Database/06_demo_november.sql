-- Учебный набор для защиты. Реальные события журнала сохраняются отдельно.
USE career24_up04;
SET @november_lock = GET_LOCK('career24_up04.demo_november_2026', 20);

INSERT INTO audit_log (occurred_at, actor_login, action_name, object_name, details)
WITH RECURSIVE november_days AS (
    SELECT DATE('2026-11-01') AS day_start
    UNION ALL
    SELECT day_start + INTERVAL 1 DAY
    FROM november_days WHERE day_start < '2026-11-30'
)
SELECT day_start + INTERVAL 10 HOUR, 'demo_november', 'Учебное событие',
       'Демонстрация журнала', CONCAT('Учебная запись за ', DATE_FORMAT(day_start, '%d.%m.%Y'))
FROM november_days
WHERE @november_lock = 1
  AND NOT EXISTS (
      SELECT 1 FROM audit_log AS existing
      WHERE existing.actor_login = 'demo_november'
        AND existing.action_name = 'Учебное событие'
        AND existing.object_name = 'Демонстрация журнала'
        AND existing.occurred_at = day_start + INTERVAL 10 HOUR
  );

DO RELEASE_LOCK('career24_up04.demo_november_2026');
