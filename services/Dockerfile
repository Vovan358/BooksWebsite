ARG SDK=mcr.microsoft.com/dotnet/sdk:10.0
ARG RUNTIME=mcr.microsoft.com/dotnet/aspnet:10.0
FROM ${SDK} AS build
WORKDIR /src
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages dotnet restore Books.slnx && \
    for app in Identity Store Community Statistics; do dotnet publish "$app" -c Release --no-restore -o "/apps/$app" || exit 1; done
FROM ${RUNTIME}
WORKDIR /apps
COPY --from=build /apps .
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
