# BooksWebsite

Курсовой Проект для дисциплины "BackEnd-разработка".
Казадаев Владимир, 241-337.

Книжный магазин с четырьмя сервисами ASP.NET Core 10, клиентом React и шлюзом Nginx. Для запуска в Windows откройте Docker Desktop в режиме Linux containers, затем [infra/Start.cmd](infra/Start.cmd). Требования к окружению и порядок проверки приведены в [инструкции](infra/README.md).

- [Магазин](https://localhost:7443/) и [диагностика](https://localhost:7443/status.html)
- Swagger UI для [Identity](https://localhost:7444/identity/swagger/index.html), [Store](https://localhost:7444/store/swagger/index.html), [Community](https://localhost:7444/community/swagger/index.html) и [Statistics](https://localhost:7444/statistics/swagger/index.html)
- [Grafana](http://localhost:3300/d/books-overview)
- [Архитектура и схемы](design/README.md), [проверка по TASK](design/15-task-audit.md)

Данные сохраняются в томах Docker. Не передавайте содержимое infra/.env и infra/.local. Для проверки используйте infra/Check.cmd, для остановки — infra/Stop.cmd.
