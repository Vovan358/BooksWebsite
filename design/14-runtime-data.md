# Данные работающего магазина

Состав и типы колонок получены из INFORMATION_SCHEMA.COLUMNS запущенного стенда. Это описание реализации. Проектный словарь [07](07-data-dictionary.md) и исходный SQL относятся к более раннему варианту. Базы создаёт EF Core через EnsureCreated. При изменении модели существующая таблица сама не обновится.

Каждая SQL-база содержит свою таблицу OutboxMessages. До подтверждения отправки в RabbitMQ поле PublishedAt пустое. В CommunityDb таблица ProcessedMessages защищает от повторной очистки по событию удаления книги. Ссылки между сервисами логические. Время хранится в UTC, тип timestamp для RowVersion означает двоичную версию строки.

## IdentityDb

### OutboxMessages

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| EventId | uniqueidentifier | Нет |
| EventType | nvarchar(max) | Нет |
| Body | nvarchar(max) | Нет |
| OccurredAt | datetime2 | Нет |
| PublishedAt | datetime2 | Да |

### UserProfiles

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| UserId | int | Нет |
| AvatarUrl | nvarchar(max) | Нет |
| Description | nvarchar(60) | Нет |
| Email | nvarchar(254) | Нет |
| Country | nvarchar(100) | Нет |
| City | nvarchar(100) | Нет |
| Street | nvarchar(200) | Нет |
| House | nvarchar(32) | Нет |
| Apartment | nvarchar(32) | Нет |
| PickupPoint | nvarchar(300) | Нет |
| ShowFavorites | bit | Нет |
| ShowOrderHistory | bit | Нет |
| ShowStats | bit | Нет |

### Users

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| Id | int | Нет |
| Username | nvarchar(64) | Нет |
| NormalizedUsername | nvarchar(64) | Нет |
| PasswordHash | nvarchar(max) | Нет |
| Role | nvarchar(10) | Нет |
| CreatedAt | datetime2 | Нет |
| DeletedAt | datetime2 | Да |

## StoreDb

### Books

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| Id | int | Нет |
| Title | nvarchar(300) | Нет |
| Author | nvarchar(200) | Нет |
| Price | bigint | Нет |
| Stock | int | Нет |
| Description | nvarchar(1000) | Нет |
| ImageUrl | nvarchar(max) | Нет |
| CreatedAt | datetime2 | Нет |
| DeletedAt | datetime2 | Да |
| IsHidden | bit | Нет |
| RowVersion | timestamp | Нет |

### OrderItems

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| OrderId | int | Нет |
| BookId | int | Нет |
| Quantity | int | Нет |
| PriceAtMoment | bigint | Нет |

### Orders

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| Id | int | Нет |
| UserId | int | Нет |
| IdempotencyKey | uniqueidentifier | Нет |
| Fingerprint | varbinary(32) | Нет |
| StatisticsEventId | uniqueidentifier | Нет |
| Date | datetime2 | Нет |
| DeliveryAddress | nvarchar(1000) | Нет |
| TotalPrice | bigint | Нет |

### OutboxMessages

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| EventId | uniqueidentifier | Нет |
| EventType | nvarchar(max) | Нет |
| Body | nvarchar(max) | Нет |
| OccurredAt | datetime2 | Нет |
| PublishedAt | datetime2 | Да |

## CommunityDb

### BookStates

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| BookId | int | Нет |
| Deleted | bit | Нет |

### CommentReports

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| ReviewId | int | Нет |
| UserId | int | Нет |

### Comments

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| Id | int | Нет |
| UserId | int | Нет |
| BookId | int | Нет |
| Author | nvarchar(64) | Нет |
| Text | nvarchar(1000) | Нет |
| CreatedAt | datetime2 | Нет |
| Rating | tinyint | Нет |

### CommentVotes

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| ReviewId | int | Нет |
| UserId | int | Нет |
| Value | smallint | Нет |

### FavoriteBooks

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| BookId | int | Нет |
| UserId | int | Нет |
| AddedAt | datetime2 | Нет |

### OutboxMessages

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| EventId | uniqueidentifier | Нет |
| EventType | nvarchar(max) | Нет |
| Body | nvarchar(max) | Нет |
| OccurredAt | datetime2 | Нет |
| PublishedAt | datetime2 | Да |

### ProcessedMessages

| Поле | Тип SQL | Допускает NULL |
|---|---|---|
| EventId | uniqueidentifier | Нет |

## Statistics и InfluxDB

В организации books, в bucket books_stats, каждая точка имеет время события с точностью до миллисекунд, тег event_id и целочисленное поле user_id. Для известного инициатора добавляется actor_user_id. Метка времени и идентификатор при повторной отправке сохраняются.

| Измерение | Дополнительные поля | Правило |
|---|---|---|
| user_registered | — | Регистрация участника |
| user_deleted | — | Участник исключается из рейтинга, покупки сохраняются |
| order_created | order_id, total_price, books_count | Одна покупка учитывается один раз по order_id |
| review_changed | comment_id, book_id, rating, version, is_deleted | Учитывается последняя версия по comment_id. При равной версии удаление имеет приоритет |

Поля числовые, кроме логического is_deleted. В InfluxDB нет адресов доставки и текстов отзывов. Сервис читает точки через Flux, агрегирует их в C# и запрашивает доступность профиля через Identity.

## Redis

Ключ store:catalog:base:v1 хранит массив BookResponse с данными книг, доступностью и числом проданных экземпляров до 30 секунд. Social заполняется после чтения из кэша. Store сбрасывает его после изменения каталога и покупки. Остатки при оформлении проверяются в SQL.
