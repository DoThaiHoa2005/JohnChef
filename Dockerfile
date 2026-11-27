# ---------- build ----------
# Build context = thư mục gốc của repo (có web/ và database/)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY web/JohnChef.Web.csproj web/
COPY database/ database/
RUN dotnet restore web/JohnChef.Web.csproj -r linux-x64 -p:PublishReadyToRun=true
COPY web/ web/
# ReadyToRun = biên dịch trước -> khởi động nhanh hơn nhiều (quan trọng với gói free hay "ngủ")
RUN dotnet publish web/JohnChef.Web.csproj -c Release -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /app --no-restore

# ---------- run ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0 DOTNET_gcConcurrent=0 DOTNET_TieredPGO=1 DOTNET_TC_QuickJitForLoops=1 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 DOTNET_EnableDiagnostics=0
EXPOSE 10000
ENTRYPOINT ["dotnet", "JohnChef.dll"]
