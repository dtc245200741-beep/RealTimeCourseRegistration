
# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Sao chép mã nguồn
COPY . .

# Sử dụng NuGet cache đã sao chép từ Windows
ENV NUGET_PACKAGES=/root/.nuget/packages

COPY .nuget/ /root/.nuget/packages/

# Restore bằng cache cục bộ
RUN dotnet restore CourseCapacity.API.csproj --ignore-failed-sources

# Publish, không restore lại
RUN dotnet publish CourseCapacity.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Giai đoạn 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
EXPOSE 8081

ENTRYPOINT ["dotnet", "CourseCapacity.API.dll"]
