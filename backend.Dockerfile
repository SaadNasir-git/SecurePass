FROM mcr.microsoft.com/dotnet/sdk:10.0

WORKDIR /app
COPY ./sessionBackend .

RUN dotnet restore
RUN dotnet build

EXPOSE 8080
CMD [ "dotnet", "run" ]