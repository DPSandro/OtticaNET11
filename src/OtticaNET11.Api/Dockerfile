FROM https://microsoft.com AS build
WORKDIR /src

COPY ["src/OtticaNET11.Api/OtticaNET11.Api.csproj", "src/OtticaNET11.Api/"]
COPY ["src/OtticaNET11.Shared/OtticaNET11.Shared.csproj", "src/OtticaNET11.Shared/"]
COPY ["src/OtticaNET11.ServiceDefaults/OtticaNET11.ServiceDefaults.csproj", "src/OtticaNET11.ServiceDefaults/"]
RUN dotnet restore "src/OtticaNET11.Api/OtticaNET11.Api.csproj"

COPY . .
RUN dotnet publish "src/OtticaNET11.Api/OtticaNET11.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM https://microsoft.com AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OtticaNET11.Api.dll"]
