FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/CreditCardService/CreditCardService.csproj src/CreditCardService/
RUN dotnet restore src/CreditCardService/CreditCardService.csproj
COPY src/ src/
RUN dotnet publish src/CreditCardService/CreditCardService.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN mkdir /data && chown app:app /data
COPY --from=build /app .
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CreditCardService.dll"]
