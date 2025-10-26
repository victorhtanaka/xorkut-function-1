using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace FunctionApp1
{
    public class Function1
    {
        private readonly ILogger _logger;
        private readonly string _connectionString;

        public Function1(ILoggerFactory loggerFactory, IConfiguration configuration)
        {
            _logger = loggerFactory.CreateLogger<Function1>();
            _connectionString = configuration["SqlConnectionString"];
        }

        [Function("Function1")]
        public HttpResponseData Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
        {
            _logger.LogInformation("C# HTTP trigger function processed a request.");

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "text/plain; charset=utf-8");

            response.WriteString("Welcome to Azure Functions!");

            return response;
        }

        [Function("CreateTable")]
        public async Task<HttpResponseData> CreateTable(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = "createtable")] HttpRequestData req)
        {
            _logger.LogInformation("CreateTable endpoint called.");

            var response = req.CreateResponse();

            var createTableSql = @"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='SampleTable' AND xtype='U')
                    CREATE TABLE SampleTable (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Name NVARCHAR(100) NOT NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                ";

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new SqlCommand(createTableSql, conn)) 
                    {
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                response.StatusCode = HttpStatusCode.OK;
                await response.WriteStringAsync("Tabela 'SampleTable' criada com sucesso (ou já existe).");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar a tabela.");
                response.StatusCode = HttpStatusCode.InternalServerError;
                await response.WriteStringAsync($"Erro ao criar a tabela: {ex.Message}");
            }

            return response;
        }
    }
}
