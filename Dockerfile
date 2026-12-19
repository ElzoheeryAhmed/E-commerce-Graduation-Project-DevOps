FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src
COPY GraduationProject/GraduationProject.csproj GraduationProject/
RUN dotnet restore GraduationProject/GraduationProject.csproj
COPY . .
RUN dotnet publish GraduationProject/GraduationProject.csproj -c Release -o /app

###################Deploy-Stage##########################

FROM mcr.microsoft.com/dotnet/aspnet:6.0
WORKDIR /app
COPY --from=build /app .


# defaults only; anything here can be overridden at run time
ENV ASPNETCORE_URLS=http://+:80 \
    ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "GraduationProject.dll"]
