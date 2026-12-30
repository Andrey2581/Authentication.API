# Authentication.API
Authentication Api

Login, usuários, perfis e permissões do e-commerce. As outras APIs conferem os tokens emitidos aqui.

## Como rodar

Requisitos: .NET SDK 11 e o banco da [Products.API](https://github.com/Andrey2581/Products.API) no ar (`docker compose up -d` naquela pasta).

1. Configure a conexão, usando a senha `AUTH_DB_PASSWORD` do `.env` da Products.API:

   ```
   dotnet user-secrets set "ConnectionStrings:App" "Server=127.0.0.1,1433;Database=AuthDb;User Id=auth_app;Password=<senha>;TrustServerCertificate=True" --project src/Authentication.Api
   ```
2. Gere a chave privada que assina os tokens (no Git Bash):

   ```
   dotnet user-secrets set "Jwt:PrivateKey" "$(openssl genpkey -algorithm EC -pkeyopt ec_paramgen_curve:P-256 -outform DER | base64 -w0)" --project src/Authentication.Api
   ```
3. Crie as tabelas: `dotnet tool restore` e `dotnet ef database update --project src/Authentication.Persistence --startup-project src/Authentication.Api`
4. Crie o primeiro administrador: `dotnet run --project src/Authentication.Api -- create-admin`
5. Confie no certificado local (só na primeira vez): `dotnet dev-certs https --trust`
6. Rode a API: `dotnet run --project src/Authentication.Api --launch-profile https` e abra https://localhost:7060/swagger

Testes: `dotnet test` (o Docker precisa estar aberto; os testes usam um SQL Server descartável)
