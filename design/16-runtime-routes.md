# Маршруты работающего API

Обработчики извлечены из C# через Roslyn. Указаны коды из рабочих спецификаций, а не результаты отправки запросов. Полный внешний адрес начинается с `https://localhost:7443`. Внутренние методы доступны только в сети Docker по HTTP на порту 8080 соответствующего сервиса.

Public допускает гостя, Optional учитывает личность при наличии JWT. User требует действующую учётную запись, Admin требует администратора. Service обозначает внутренний ключ. Для запросов с JWT дополнительно проверяется активность аккаунта. Ограничения на доступ к чужим разделам описаны в контрактах.

| Сервис | Метод и путь | Обработчик C# | Доступ | Описанные ответы |
|---|---|---|---|---|
| Identity | `POST /api/v1/auth/register` | [UsersController.Register](../services/Identity/UsersController.cs) | Public | 201, 400, 401, 409, 413, 415, 500, 502, 503, 504 |
| Identity | `POST /api/v1/auth/login` | [UsersController.Login](../services/Identity/UsersController.cs) | Public | 200, 400, 401, 413, 415, 500, 502, 503, 504 |
| Identity | `GET /api/v1/profile` | [UsersController.Mine](../services/Identity/UsersController.cs) | User | 200, 400, 401, 500, 502, 503, 504 |
| Identity | `PUT /api/v1/profile` | [UsersController.Update](../services/Identity/UsersController.cs) | User | 200, 400, 401, 413, 415, 500, 502, 503, 504 |
| Identity | `GET /api/v1/users/{userId}/profile` | [UsersController.Public](../services/Identity/UsersController.cs) | Public | 200, 400, 401, 404, 500, 502, 503, 504 |
| Identity | `GET /api/v1/admin/users` | [UsersController.List](../services/Identity/UsersController.cs) | Admin | 200, 400, 401, 403, 500, 502, 503, 504 |
| Identity | `GET /internal/v1/users/{userId}/access` | [UsersController.Access](../services/Identity/UsersController.cs) | Service | 200, 400, 401, 403, 500, 503 |
| Identity | `GET /internal/v1/users` | [UsersController.Lookup](../services/Identity/UsersController.cs) | Service | 200, 400, 401, 403, 500, 503 |
| Identity | `GET /internal/v1/users/search` | [UsersController.Search](../services/Identity/UsersController.cs) | Service | 200, 400, 401, 403, 500, 503 |
| Identity | `DELETE /api/v1/admin/users/{userId}` | [UsersController.Delete](../services/Identity/UsersController.cs) | Admin | 204, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Identity | `DELETE /api/v1/profile` | [UsersController.DeleteSelf](../services/Identity/UsersController.cs) | User | 204, 401, 409, 500, 502, 503, 504 |
| Store | `GET /api/v1/books` | [StoreController.All](../services/Store/StoreController.cs) | Public | 200, 400, 401, 500, 502, 503, 504 |
| Store | `GET /api/v1/books/{id}` | [StoreController.Get](../services/Store/StoreController.cs) | Public | 200, 400, 401, 404, 500, 502, 503, 504 |
| Store | `POST /api/v1/orders` | [StoreController.Create](../services/Store/StoreController.cs) | User | 200, 201, 400, 401, 409, 413, 415, 500, 502, 503, 504 |
| Store | `GET /api/v1/orders/mine` | [StoreController.Mine](../services/Store/StoreController.cs) | User | 200, 400, 401, 500, 502, 503, 504 |
| Store | `GET /api/v1/users/{userId}/orders` | [StoreController.ForUser](../services/Store/StoreController.cs) | Optional | 200, 400, 401, 403, 404, 500, 502, 503, 504 |
| Store | `GET /api/v1/admin/books` | [StoreController.Books](../services/Store/StoreController.cs) | Admin | 200, 400, 401, 403, 500, 502, 503, 504 |
| Store | `POST /api/v1/admin/books` | [StoreController.CreateBook](../services/Store/StoreController.cs) | Admin | 201, 400, 401, 403, 413, 415, 500, 502, 503, 504 |
| Store | `PUT /api/v1/admin/books/{id}` | [StoreController.Update](../services/Store/StoreController.cs) | Admin | 200, 400, 401, 403, 404, 409, 413, 415, 500, 502, 503, 504 |
| Store | `PATCH /api/v1/admin/books/{id}/visibility` | [StoreController.SetHidden](../services/Store/StoreController.cs) | Admin | 204, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Store | `DELETE /api/v1/admin/books/{id}` | [StoreController.Delete](../services/Store/StoreController.cs) | Admin | 200, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Store | `GET /api/v1/admin/orders` | [StoreController.ListOrders](../services/Store/StoreController.cs) | Admin | 200, 400, 401, 403, 500, 502, 503, 504 |
| Store | `GET /internal/v1/books` | [StoreController.Lookup](../services/Store/StoreController.cs) | Service | 200, 400, 401, 403, 500, 503 |
| Community | `GET /api/v1/books/{bookId}/reviews` | [SocialController.Reviews](../services/Community/SocialController.cs) | Optional | 200, 400, 401, 404, 500, 502, 503, 504 |
| Community | `POST /api/v1/reviews` | [SocialController.Add](../services/Community/SocialController.cs) | User | 201, 400, 401, 404, 409, 413, 415, 500, 502, 503, 504 |
| Community | `POST /api/v1/reviews/{id}/vote` | [SocialController.Vote](../services/Community/SocialController.cs) | User | 200, 400, 401, 403, 404, 409, 413, 415, 500, 502, 503, 504 |
| Community | `POST /api/v1/reviews/{id}/report` | [SocialController.Report](../services/Community/SocialController.cs) | User | 200, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Community | `DELETE /api/v1/reviews/{id}` | [SocialController.Delete](../services/Community/SocialController.cs) | User | 200, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Community | `GET /api/v1/favorites` | [SocialController.Favorites](../services/Community/SocialController.cs) | User | 200, 400, 401, 500, 502, 503, 504 |
| Community | `GET /api/v1/users/{userId}/favorites` | [SocialController.Public](../services/Community/SocialController.cs) | Optional | 200, 400, 401, 403, 404, 500, 502, 503, 504 |
| Community | `PUT /api/v1/favorites/{bookId}` | [SocialController.Set](../services/Community/SocialController.cs) | User | 204, 400, 401, 404, 409, 500, 502, 503, 504 |
| Community | `DELETE /api/v1/favorites/{bookId}` | [SocialController.Set](../services/Community/SocialController.cs) | User | 204, 400, 401, 500, 502, 503, 504 |
| Community | `GET /api/v1/admin/reviews` | [SocialController.List](../services/Community/SocialController.cs) | Admin | 200, 400, 401, 403, 500, 502, 503, 504 |
| Community | `DELETE /api/v1/admin/reviews/{id}` | [SocialController.Moderate](../services/Community/SocialController.cs) | Admin | 200, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Community | `DELETE /api/v1/admin/books/{bookId}/reviews` | [SocialController.Clear](../services/Community/SocialController.cs) | Admin | 200, 400, 401, 403, 404, 409, 500, 502, 503, 504 |
| Community | `GET /internal/v1/books/social-summary` | [SocialController.Summary](../services/Community/SocialController.cs) | Service | 200, 400, 401, 403, 500, 503 |
| Statistics | `GET /api/v1/leaderboard` | [StatisticsController.Board](../services/Statistics/StatisticsController.cs) | Optional | 200, 400, 401, 500, 502, 503, 504 |
| Statistics | `GET /api/v1/statistics/mine` | [StatisticsController.Mine](../services/Statistics/StatisticsController.cs) | User | 200, 400, 401, 500, 502, 503, 504 |
| Statistics | `GET /api/v1/users/{userId}/statistics` | [StatisticsController.ForUser](../services/Statistics/StatisticsController.cs) | Optional | 200, 400, 401, 403, 404, 500, 502, 503, 504 |
| Statistics | `GET /api/v1/admin/statistics` | [StatisticsController.Dashboard](../services/Statistics/StatisticsController.cs) | Admin | 200, 400, 401, 403, 500, 502, 503, 504 |
| Statistics | `GET /api/v1/statistics/events/{eventId}` | [StatisticsController.Status](../services/Statistics/StatisticsController.cs) | User | 200, 400, 401, 500, 502, 503, 504 |
