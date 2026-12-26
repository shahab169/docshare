# One image for the whole app: the API also serves the built front end, so sign-in and live updates share one address.

FROM node:22-alpine AS frontend
WORKDIR /src
COPY Frontend/package.json Frontend/package-lock.json ./
RUN npm ci
COPY Frontend/ ./
# No API address: the browser calls the address the page came from.
ENV VITE_API_BASE_URL="" VITE_SHOW_DEMO_ACCOUNTS=true
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS backend
WORKDIR /src
COPY Backend/ ./
RUN dotnet publish WebApi/DocShare.WebApi.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist ./wwwroot
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "DocShare.WebApi.dll"]
